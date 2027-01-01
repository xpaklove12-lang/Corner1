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
    /// <summary>재단의 층별 배치도와 구역 탭을 표시하고 같은 좌표에서 상세 평면도로 확대한다.</summary>
    [AddComponentMenu("EyeMaze/Facility Atlas")]
    public sealed class FacilityAtlas : MonoBehaviour
    {
        internal const int NAV_HEIGHT = 38;
        internal const int INFO_HEIGHT = 66;
        private const int OVERVIEW = -1;
        private static readonly Rect _whole = new Rect(0f, 0f, 1f, 1f);
        private static readonly int[] _floorOrder = { 1, 3, 0, 2 };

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
            internal int Hints { get; set; }

            /// <summary>구역 선택 focused와 방 선택 marked를 탭과 전체도 이름표에 반영한다.</summary>
            internal void Refresh(bool focused, bool marked)
            {
                string title = Title;
                _tabName.text = title;
                _label.text = (marked ? "• " : "") + title;
                _tab.image.color = focused ? _color : Color.white;
                _tabName.color = focused ? Color.white : Color.black;
                _caption.color = _color;
            }
        }

        [Header("층별 배치도")]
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
        private string _hint;
        private int _current = OVERVIEW;
        private int _hot = OVERVIEW;
        private int _pointedRoom = OVERVIEW;
        private string _choice;
        private float _started;
        private Rect _from;
        private Rect _to;
        private bool _zooming;
        private int _focusedPhoto = OVERVIEW;

        private bool _stairSearch;
        private bool ShowDescription => IsOverview && !_stairSearch;
        internal bool IsOverview => _current == OVERVIEW;
        internal IdentityCase Focus => IsOverview ? null : _wings[_current].Plan;
        internal int Hints => IsOverview ? 0 : _wings[_current].Hints;
        internal string Hint => _hint;
        internal string Title => IsOverview ? Text("title") : Focus.PlanTitle;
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

        /// <summary>activeFloor를 강조하고 구역과 회랑에 기록 records의 지점을 표시한 전체도를 반환한다.</summary>
        private Texture2D DrawCampus(CaseDay[] records = null, int activeFloor = 0)
        {
            var campus = new FacilityCampusPlan();
            Color32[] pixels = campus.Draw(Array.ConvertAll(_wings, wing => wing.Bounds), activeFloor);
            var texture = new Texture2D(FacilityCampusPlan.WIDTH, FacilityCampusPlan.HEIGHT, TextureFormat.RGBA32, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            foreach (Wing wing in _wings)
                _renderer.Stamp(texture, wing.Plan, wing.Bounds, default);
            if (records != null)
            {
                for (int index = 0; index < records.Length; index++)
                {
                    IdentityCase plan = records[index].Identity;
                    Vector2 point;
                    if (plan.SearchesStairs)
                        point = Array.Find(plan.Stairs, stair => stair.Block == plan.Site).Room.center;
                    else
                    {
                        Wing wing = Array.Find(_wings, item => item.Plan == plan);
                        point = wing.Bounds.position + plan.SpaceAt(plan.IndexOfRoom(plan.Site)).Bounds.center;
                    }
                    GuideMarker(texture, point, index);
                }
            }
            texture.Apply(true, records != null || activeFloor != 0);
            return texture;
        }

        /// <summary>감지 중인 floor의 번호를 강조한 대피 지도를 반환한다.</summary>
        internal Texture2D RouteMap(int floor) => DrawCampus(activeFloor: floor);

        /// <summary>확인한 기록 records만 실제 발견 위치에 표시해 복도에서 펼칠 도감 지도를 반환한다.</summary>
        internal Texture2D GuideMap(CaseDay[] records) => DrawCampus(records);

        /// <summary>도감 texture의 방 중심 point에 index 순서로 적색 번호를 그리고 비상계단은 검은 빗금으로 구별한다.</summary>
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
            throw new ArgumentException("등록되지 않은 재단 시설 " + block, nameof(block));
        }

        /// <summary>사건 source의 현재 사진 selected만 도면에 대조하고 선택한 방 choice와 사진의 표시 영역을 갱신한다.</summary>
        internal void Refresh(IdentityCase source, int selected, string choice)
        {
            _stairSearch = source.SearchesStairs;
            _choice = choice;
            _overviewText.text = _stairSearch ? FoundationExit.Text("stairsTab") : Text("overview");
            _overview.image.color = IsOverview ? new Color32(16, 57, 126, 255) : Color.white;
            _overviewText.color = IsOverview ? Color.white : Color.black;
            bool redraw = false;
            for (int i = 0; i < _wings.Length; i++)
            {
                Wing wing = _wings[i];
                int hints = _stairSearch ? 0 : source.MatchRooms(wing.Plan.Rooms, selected);
                if (wing.Hints != hints)
                {
                    wing.Hints = hints;
                    _renderer.Stamp(_texture, wing.Plan, wing.Bounds, hints);
                    redraw = true;
                }
                wing.Refresh(i == _current, choice != null && wing.Plan.IndexOfRoom(choice) >= 0);
            }
            if (redraw) _texture.Apply();
            _hint = selected < 0 ? null : string.Format(Text("clue"), selected + 1, source.PlanHint(selected));
            _landmarks[0].text = Text("home");
            _landmarks[1].text = Text("here");
            _landmarks[2].text = Text("transit");
            _landmarks[3].text = Text("cooling");
            _landmarks[4].text = Text("loading");
            _landmarks[5].text = Text("plant");
            _description.gameObject.SetActive(ShowDescription);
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
                ResponsiveWindowLayout.SetRect((RectTransform)_wings[_floorOrder[i]].Tab.transform, main + i * cell, 0f, cell - 1f, NAV_HEIGHT - 3f);
            float mapHeight = Mathf.Max(1f, height - NAV_HEIGHT - (ShowDescription ? INFO_HEIGHT : MapCandidates.PLAN_STRIP));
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

        /// <summary>새로 본 공간 사진 photo의 구역 source로 이동한다. 같은 사진의 창 갱신이나 수동 확대는 그대로 둔다.</summary>
        internal void FocusPhoto(IdentityCase source, int photo)
        {
            if (photo == _focusedPhoto) return;
            _focusedPhoto = photo;
            if (photo < 0 || source.MemoryOnly(photo)) return;
            if (source.SearchesStairs)
            {
                if (!IsOverview) MoveTo(OVERVIEW);
                return;
            }
            int target = Array.FindIndex(_wings, wing => wing.Plan == source);
            if (target == OVERVIEW) return;
            MoveTo(target);
        }

        /// <summary>목적지 index로 시점을 전환하고 방을 선택하거나 수색을 시작하지 않고 지도만 갱신한다.</summary>
        private void Navigate(int index)
        {
            if (OptionsWindow.BlocksInput) return;
            if (_current == index) return;
            MoveTo(index);
            ViewChanged?.Invoke();
        }

        /// <summary>목적지 index의 도면으로 확대한다. 같은 구역의 다음 사진은 주변 회랑에서 해당 도면까지 당겨 보여 준다.</summary>
        private void MoveTo(int index)
        {
            _from = _zooming ? _sheet.uvRect : Region(_current);
            if (!_zooming && _current == index)
            {
                Vector2 span = _from.size * 1.25f;
                Vector2 origin = Vector2.Max(Vector2.zero, Vector2.Min(_from.center - span * .5f, Vector2.one - span));
                _from = new Rect(origin, span);
            }
            _current = index;
            _hot = _pointedRoom = OVERVIEW;
            _to = Region(index);
            _started = Time.unscaledTime;
            _zooming = !_stairSearch && _zoomSeconds > 0f;
            _sheet.gameObject.SetActive(true);
            _labels.SetActive(false);
            _sheet.uvRect = _from;
            if (!_zooming) FinishZoom();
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
            if (!ShowDescription) return;
            if (_hot < 0)
            {
                _stripe.color = new Color32(16, 57, 126, 255);
                _heading.text = _choice == null ? _hint ?? Text("overviewHelp") :
                    string.Format(Text("selected"), PlanFor(_choice).RoomIn(_choice).Key.GetLocalizedString());
                _body.text = _hint == null ? Text("browse") : Text("legend");
                return;
            }
            Wing item = _wings[_hot];
            _stripe.color = item.Color;
            IdentityCase.Facility room = _pointedRoom < 0 ? null : item.Plan.RoomAt(_pointedRoom);
            _heading.text = item.Title + "   /   " + (room == null ? Text("rooms") : room.Key.GetLocalizedString());
            _body.text = room == null ? item.Info : room.Note.GetLocalizedString();
        }
    }
}
