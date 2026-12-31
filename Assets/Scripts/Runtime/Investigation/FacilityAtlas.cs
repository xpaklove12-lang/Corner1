using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>지하동의 공용 배치도와 구역 탭을 표시하고 같은 좌표에서 상세 평면도로 확대한다.</summary>
    [AddComponentMenu("EyeMaze/Facility Atlas")]
    public sealed class FacilityAtlas : MonoBehaviour
    {
        internal const int NAV_HEIGHT = 38;
        internal const int INFO_HEIGHT = 66;
        private const int OVERVIEW = -1;
        private static readonly Rect _whole = new Rect(0f, 0f, 1f, 1f);

        [Serializable]
        private sealed class Wing
        {
            [SerializeField] private IdentityCase _plan;
            [SerializeField] private Vector2Int _origin;
            [SerializeField] private string _key;
            [SerializeField] private Button _tab;
            [SerializeField] private TMP_Text _tabName;
            [SerializeField] private Button _area;
            [SerializeField] private Image _caption;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private Color _color;

            internal IdentityCase Plan => _plan;
            internal Button Area => _area;
            internal Button Tab => _tab;
            internal RectInt Bounds => new RectInt(_origin.x, _origin.y, FacilityOverlay.WIDTH, FacilityOverlay.HEIGHT);
            internal string Title => _tabName.text;
            internal string Info => Text(_key + "Info");
            internal Color Color => _color;

            /// <summary>구역의 선택 여부 focused와 방 선택표시 marked를 탭과 전체도 이름표에 반영한다.</summary>
            internal void Refresh(bool focused, bool marked)
            {
                _tabName.text = Text(_key);
                _label.text = (marked ? "• " : "") + Title;
                _tab.image.color = focused ? _color : Color.white;
                _tabName.color = focused ? Color.white : Color.black;
                _caption.color = _color;
            }
        }

        [Header("지하동 전체도")]
        [SerializeField] private RawImage _sheet;
        [SerializeField] private GameObject _labels;
        [SerializeField] private Wing[] _wings;
        [SerializeField] private TMP_Text[] _landmarks;
        [SerializeField] private Button _overview;
        [SerializeField] private TMP_Text _overviewText;
        [SerializeField] private RectTransform _description;
        [SerializeField] private Image _stripe;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _body;
        [SerializeField, Min(0f)] private float _zoomSeconds = .25f;
        private Texture2D _texture;
        private int _current = OVERVIEW;
        private int _hot = OVERVIEW;
        private int _pointedRoom = OVERVIEW;
        private string _choice;
        private float _started;
        private Rect _from;
        private Rect _to;
        private bool _zooming;

        internal bool IsOverview => _current == OVERVIEW;
        internal IdentityCase Focus => IsOverview ? null : _wings[_current].Plan;
        internal string Title => IsOverview ? Text("title") : Focus.PlanTitle;
        internal event Action ViewChanged;

        /// <summary>전체도 문구 key에 해당하는 현재 언어의 문자열을 반환한다.</summary>
        private static string Text(string key) => new LocalizedString("Investigation", "foundation.campus." + key).GetLocalizedString();

        /// <summary>도면 원본과 연결 회랑을 조합하고 구역별 확대 동작을 등록한다.</summary>
        internal void Prepare()
        {
            var campus = new FacilityCampusPlan();
            Color32[] pixels = campus.Draw(Array.ConvertAll(_wings, wing => wing.Bounds));
            var renderer = new FacilityOverlay();
            for (int i = 0; i < _wings.Length; i++)
            {
                int slot = i;
                Wing wing = _wings[i];
                renderer.Stamp(pixels, wing.Plan, wing.Bounds);
                wing.Tab.onClick.AddListener(() => Navigate(slot));
                wing.Area.onClick.AddListener(() => Navigate(slot));
            }
            _overview.onClick.AddListener(() => Navigate(OVERVIEW));
            _texture = new Texture2D(FacilityCampusPlan.WIDTH, FacilityCampusPlan.HEIGHT, TextureFormat.RGBA32, true);
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.filterMode = FilterMode.Trilinear;
            _texture.SetPixels32(pixels);
            _texture.Apply(true, true);
            _sheet.texture = _texture;
            gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        void OnDisable()
        {
            if (_zooming) FinishZoom();
        }

        /// <summary>고유 방 코드 block으로 이 건물의 어느 구역에서든 방의 소속 도면을 찾는다.</summary>
        internal IdentityCase PlanFor(string block)
        {
            foreach (Wing wing in _wings)
                if (wing.Plan.IndexOfRoom(block) >= 0) return wing.Plan;
            throw new ArgumentException("등록되지 않은 지하동 방 " + block, nameof(block));
        }

        /// <summary>활성 구역, 언어와 선택한 방 choice를 반영하고 현재 위치와 부속 시설명을 갱신한다.</summary>
        internal void Refresh(string choice)
        {
            _choice = choice;
            _overviewText.text = Text("overview");
            _overview.image.color = IsOverview ? new Color32(16, 57, 126, 255) : Color.white;
            _overviewText.color = IsOverview ? Color.white : Color.black;
            for (int i = 0; i < _wings.Length; i++)
                _wings[i].Refresh(i == _current, choice != null && _wings[i].Plan.IndexOfRoom(choice) >= 0);
            _landmarks[0].text = Text("home");
            _landmarks[1].text = Text("here");
            _landmarks[2].text = Text("transit");
            _landmarks[3].text = Text("cooling");
            _landmarks[4].text = Text("loading");
            _landmarks[5].text = Text("plant");
            _description.gameObject.SetActive(IsOverview);
            if (!_zooming) FinishZoom();
            Describe();
        }

        /// <summary>창 안쪽의 width와 height에 맞춰 탐색 탭과 전체도, 현재 가리킨 장소의 설명을 놓는다.</summary>
        internal void Fit(float width, float height)
        {
            ResponsiveWindowLayout.SetRect((RectTransform)transform, 0f, 0f, width, height);
            float main = Mathf.Min(98f, width * .15f);
            float cell = (width - main) / _wings.Length;
            ResponsiveWindowLayout.SetRect((RectTransform)_overview.transform, 0f, 0f, main - 2f, NAV_HEIGHT - 3f);
            for (int i = 0; i < _wings.Length; i++)
                ResponsiveWindowLayout.SetRect((RectTransform)_wings[i].Tab.transform, main + i * cell, 0f, cell - 1f, NAV_HEIGHT - 3f);
            float mapHeight = Mathf.Max(1f, height - NAV_HEIGHT - (IsOverview ? INFO_HEIGHT : MapCandidates.PLAN_STRIP));
            ResponsiveWindowLayout.SetRect(_sheet.rectTransform, 0f, NAV_HEIGHT, width, mapHeight);
            ResponsiveWindowLayout.SetRect(_description, 0f, NAV_HEIGHT + mapHeight, width, INFO_HEIGHT);
        }

        /// <summary>구역 순번 index를 도면 텍스처의 아래쪽 원점 비율 좌표로 변환한다.</summary>
        private Rect Region(int index)
        {
            if (index == OVERVIEW) return _whole;
            RectInt area = _wings[index].Bounds;
            return new Rect(area.x / (float)_texture.width, 1f - area.yMax / (float)_texture.height,
                area.width / (float)_texture.width, area.height / (float)_texture.height);
        }

        /// <summary>가리킨 구역을 확대하거나 축소 입력으로 전체 배치도에 돌아온다.</summary>
        internal void Scroll(float delta)
        {
            if (_zooming || OptionsWindow.BlocksInput) return;
            if (delta > 0 && _hot >= 0) Navigate(_hot);
            else if (delta < 0) Navigate(OVERVIEW);
        }

        /// <summary>목적지 index로 시점을 전환하고 방을 선택하거나 수색을 시작하지 않고 지도만 갱신한다.</summary>
        private void Navigate(int index)
        {
            if (_current == index || OptionsWindow.BlocksInput) return;
            _from = _zooming ? _sheet.uvRect : Region(_current);
            _current = index;
            _hot = _pointedRoom = OVERVIEW;
            _to = Region(index);
            _started = Time.unscaledTime;
            _zooming = _zoomSeconds > 0f;
            _sheet.gameObject.SetActive(true);
            _labels.SetActive(false);
            _sheet.uvRect = _from;
            ViewChanged?.Invoke();
        }

        void Update()
        {
            if (!_zooming) return;
            float t = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - _started) / _zoomSeconds);
            _sheet.uvRect = new Rect(Vector2.Lerp(_from.position, _to.position, t), Vector2.Lerp(_from.size, _to.size, t));
            if (t >= 1f) FinishZoom();
        }

        /// <summary>확대를 마치고 상세 도면의 방 또는 전체의 구역 단추가 입력을 받게 한다.</summary>
        private void FinishZoom()
        {
            _zooming = false;
            _sheet.gameObject.SetActive(IsOverview);
            _labels.SetActive(IsOverview);
            if (IsOverview) _sheet.uvRect = _whole;
        }

        void LateUpdate()
        {
            if (!IsOverview || _zooming) return;
            int next = OVERVIEW;
            int room = OVERVIEW;
            if (Application.isFocused && !OptionsWindow.BlocksInput && Mouse.current != null &&
                EventSystem.current.currentInputModule is InputSystemUIInputModule input)
            {
                RaycastResult hit = input.GetLastRaycastResult(Mouse.current.deviceId);
                Button target = hit.gameObject ? hit.gameObject.GetComponentInParent<Button>() : null;
                for (int i = 0; i < _wings.Length && target != null; i++)
                {
                    Wing wing = _wings[i];
                    if (target != wing.Area && target != wing.Tab) continue;
                    next = i;
                    if (target == wing.Area) room = RoomUnderPointer(wing, hit.worldPosition);
                    break;
                }
            }
            if (_hot == next && _pointedRoom == room) return;
            _hot = next;
            _pointedRoom = room;
            Describe();
        }

        /// <summary>CRT에서 인식한 world 위치를 구역 wing의 원본 도면에 대입해 가리킨 방 순번을 반환한다.</summary>
        private int RoomUnderPointer(Wing wing, Vector3 world)
        {
            RectTransform sheet = _sheet.rectTransform;
            Vector2 point = Rect.PointToNormalized(sheet.rect, sheet.InverseTransformPoint(world));
            Vector2Int local = new Vector2Int((int)(point.x * _texture.width), (int)((1f - point.y) * _texture.height)) - wing.Bounds.position;
            for (int i = 0; i < wing.Plan.CandidateCount; i++)
                if (wing.Plan.SpaceAt(i).Bounds.Contains(local)) return i;
            return OVERVIEW;
        }

        /// <summary>가리킨 구역이나 방의 용도를 표시하고, 커서가 벗어나면 선택한 방과 전체도 안내를 복원한다.</summary>
        private void Describe()
        {
            if (!IsOverview) return;
            if (_hot < 0)
            {
                _stripe.color = new Color32(16, 57, 126, 255);
                _heading.text = _choice == null ? Text("overviewHelp") :
                    string.Format(Text("selected"), PlanFor(_choice).FacilityAt(_choice).GetLocalizedString());
                _body.text = Text("browse");
                return;
            }
            Wing item = _wings[_hot];
            _stripe.color = item.Color;
            _heading.text = item.Title + "   /   " + (_pointedRoom < 0 ? Text("rooms") : item.Plan.CandidateKey(_pointedRoom).GetLocalizedString());
            _body.text = _pointedRoom < 0 ? item.Info : item.Plan.CandidateRecord(_pointedRoom).GetLocalizedString();
        }
    }
}
