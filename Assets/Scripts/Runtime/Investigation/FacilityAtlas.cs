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
            internal string Title => Text(_key);
            internal string Info => Text(_key + "Info");
            internal Color Color => _color;
            internal (int Common, int Current) Hints { get; set; }

            /// <summary>구역 선택 focused, 방 선택 marked, 후보 목록 전환 문구 toggle을 탭과 전체도 이름표에 반영한다.</summary>
            internal void Refresh(bool focused, bool marked, string toggle)
            {
                string title = Title;
                _tabName.text = toggle ?? title;
                _label.text = (marked ? "• " : "") + title;
                _tab.image.color = focused ? _color : Hints.Common != 0 ? new Color32(142, 206, 252, 255) : Color.white;
                _tabName.color = focused ? Color.white : Color.black;
                _caption.color = Hints.Common != 0 ? new Color32(16, 69, 163, 255) : _color;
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
        private readonly FacilityOverlay _renderer = new();
        private bool _oldPlan;
        private bool _showAll;
        private string _hint;
        private int _total;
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
        internal (int Common, int Current) Hints => IsOverview ? default : _wings[_current].Hints;
        internal bool Filtered => !_showAll && Hints.Common != 0;
        internal string Hint => _hint;
        internal string Title => _oldPlan ? string.Format(Text("oldTitle"), IsOverview ? Text("overview") : _wings[_current].Title)
            : IsOverview ? Text("title") : Focus.PlanTitle;
        internal event Action ViewChanged;

        /// <summary>전체도 문구 key에 해당하는 현재 언어의 문자열을 반환한다.</summary>
        private static string Text(string key) => new LocalizedString("Investigation", "foundation.campus." + key).GetLocalizedString();

        /// <summary>도면 원본과 연결 회랑을 조합하고 구역별 확대 동작을 등록한다.</summary>
        internal void Prepare()
        {
            for (int i = 0; i < _wings.Length; i++)
            {
                int slot = i;
                Wing wing = _wings[i];
                wing.Tab.onClick.AddListener(() => Navigate(slot));
                wing.Area.onClick.AddListener(() => Navigate(slot));
            }
            _overview.onClick.AddListener(() => Navigate(OVERVIEW));
            _texture = DrawCampus();
            _sheet.texture = _texture;
            gameObject.SetActive(true);
        }

        /// <summary>등록된 구역 위치에 맞춰 회랑과 부속실을 그린 뒤 도면을 덧그릴 전체도 텍스처를 반환한다.</summary>
        private Texture2D DrawCampus(CaseDay[] records = null)
        {
            var campus = new FacilityCampusPlan();
            Color32[] pixels = campus.Draw(Array.ConvertAll(_wings, wing => wing.Bounds));
            var texture = new Texture2D(FacilityCampusPlan.WIDTH, FacilityCampusPlan.HEIGHT, TextureFormat.RGBA32, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            foreach (Wing wing in _wings)
                _renderer.Stamp(texture, wing.Plan, wing.Bounds, records?.Length == 4 && wing.Plan.HasOldPlan, default);
            if (records != null)
            {
                for (int index = 0; index < records.Length; index++)
                {
                    IdentityCase plan = records[index].Identity;
                    Wing wing = Array.Find(_wings, item => item.Plan == plan);
                    int room = plan.IndexOfRoom(plan.Site);
                    Vector2 point = wing.Bounds.position + plan.SpaceAt(room).Bounds.center;
                    GuideMarker(texture, point, index);
                }
            }
            texture.Apply(true, records != null);
            return texture;
        }

        /// <summary>확인한 기록 records만 실제 발견 위치에 표시해 복도에서 펼칠 도감 지도를 반환한다.</summary>
        internal Texture2D GuideMap(CaseDay[] records) => DrawCampus(records);

        /// <summary>도감 texture의 방 중심 point에 index 순서로 적색 번호를 그리고 폐쇄 계단은 검은 빗금으로 구별한다.</summary>
        private static void GuideMarker(Texture2D texture, Vector2 point, int index)
        {
            const int SIZE = 128;
            string glyph = index switch
            {
                0 => "010110010010111",
                1 => "111001111100111",
                2 => "111001111001111",
                _ => "101101010101101"
            };
            Color32 ink = index < 3 ? new Color32(165, 31, 23, 255) : new Color32(48, 53, 66, 255);
            Color32[] pixels = new Color32[SIZE * SIZE];
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    bool border = x < 7 || y < 7 || x >= SIZE - 7 || y >= SIZE - 7;
                    bool mark = x >= 34 && x < 94 && y >= 14 && y < 114 &&
                        glyph[(y - 14) / 20 * 3 + (x - 34) / 20] == '1';
                    pixels[(SIZE - 1 - y) * SIZE + x] = border || mark ? (Color32)Color.white : ink;
                }
            }
            texture.SetPixels32((int)point.x - SIZE / 2, FacilityCampusPlan.HEIGHT - (int)point.y - SIZE / 2, SIZE, SIZE, pixels);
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

        /// <summary>사건 source의 수신 사진 photos와 현재 사진 selected를 oldPlan에 대조하고, 선택한 방 choice와 후보가 바뀐 구역을 갱신한다.</summary>
        internal void Refresh(IdentityCase source, int[] photos, int selected, string choice, bool oldPlan)
        {
            if (_oldPlan != oldPlan || _total != photos.Length) _showAll = false;
            _total = photos.Length;
            _choice = choice;
            _overviewText.text = Text("overview");
            _overview.image.color = IsOverview ? new Color32(16, 57, 126, 255) : Color.white;
            _overviewText.color = IsOverview ? Color.white : Color.black;
            bool redraw = false;
            int count = 0;
            for (int i = 0; i < _wings.Length; i++)
            {
                Wing wing = _wings[i];
                var hints = source.MatchRooms(wing.Plan, oldPlan, photos, selected);
                if (wing.Hints != hints || (_oldPlan != oldPlan && wing.Plan.HasOldPlan))
                {
                    wing.Hints = hints;
                    _renderer.Stamp(_texture, wing.Plan, wing.Bounds, oldPlan, hints);
                    redraw = true;
                }
                for (int bits = hints.Common; bits != 0; bits &= bits - 1) count++;
                string toggle = i == _current && hints.Common != 0 ? Text(_showAll ? "onlyMatches" : "allRooms") : null;
                wing.Refresh(i == _current, choice != null && wing.Plan.IndexOfRoom(choice) >= 0, toggle);
            }
            if (redraw) _texture.Apply();
            _oldPlan = oldPlan;
            _hint = selected < 0 ? null : string.Format(Text("clue"), selected + 1, source.PlanHint(selected), count);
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
            if (OptionsWindow.BlocksInput) return;
            if (_current == index)
            {
                if (Hints.Common != 0)
                {
                    _showAll = !_showAll;
                    ViewChanged?.Invoke();
                }
                return;
            }
            _showAll = false;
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
                _heading.text = _choice == null ? _hint ?? Text("overviewHelp") :
                    string.Format(Text("selected"), PlanFor(_choice).RoomIn(_choice, _oldPlan).Key.GetLocalizedString());
                _body.text = _total == 0 ? Text("browse") : Text("legend");
                return;
            }
            Wing item = _wings[_hot];
            _stripe.color = item.Color;
            IdentityCase.Facility room = _pointedRoom < 0 ? null : item.Plan.RoomAt(_pointedRoom, _oldPlan);
            _heading.text = item.Title + "   /   " + (room == null ? Text("rooms") : room.Key.GetLocalizedString());
            _body.text = room == null ? item.Info : room.Note.GetLocalizedString();
        }
    }
}
