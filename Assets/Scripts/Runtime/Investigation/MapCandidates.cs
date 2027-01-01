using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>사진마다 있을 만한 범위를 관할도에 흩어 칠한 뒤 앞 사진과 겹치지 않는 곳을 지워 좁히고, 끝까지 남은 곳에 꽂은 후보 가운데 하나를 고르게 한다.</summary>
    public sealed class MapCandidates : MonoBehaviour, IScrollHandler
    {
        internal const float PLAN_STRIP = 30f;
        private const int NONE = -1;
        // 지우는 시간 가운데 조각 하나의 색이 바뀌어 있는 비율
        private const float ERASE_FLASH = 0.2f;

        /// <summary>후보 하나를 보여 주는 시설 기록 줄</summary>
        [Serializable]
        private sealed class Entry
        {
            private static readonly char[] _shiftSeparators = { ',', '、' };
            private static readonly char[] _workSeparators = { '/', '／' };

            [SerializeField] private Button _row;
            [SerializeField] private GameObject _rowMark;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private TMP_Text _record;
            [SerializeField] private TMP_Text _state;

            internal RectTransform Row => (RectTransform)_row.transform;
            internal Button Button => _row;

            /// <summary>줄을 감춘다.</summary>
            internal void Hide() => _row.gameObject.SetActive(false);

            /// <summary>후보 number의 이름과 기록을 표시한다. 이미 수색한 시설은 흐리게, 직접 제외한 시설은 취소선으로 표시한다.</summary>
            internal void Show(int number, LocalizedString key, LocalizedString record, LocalizedString searchedLabel, bool chosen, bool searched, bool usable, bool excluded)
            {
                _row.gameObject.SetActive(true);
                string name = key.GetLocalizedString();
                if (excluded) name = "<s>" + name + "</s>";
                _name.text = $"{number:00}<pos=42><b>{name}</b>";
                ShowRecord(record.GetLocalizedString(), searched ? searchedLabel.GetLocalizedString() : "");
                Color ink = searched || excluded ? new Color32(104, 113, 119, 255) : new Color32(32, 46, 66, 255);
                _name.color = _record.color = _state.color = chosen ? Color.white : ink;
                _rowMark.SetActive(chosen);
                _row.interactable = usable && !searched;
            }

            /// <summary>시설 기록을 작업 내용, 근무, 인원으로 나누고 이미 수색한 행 끝에만 확인 문구를 붙인다.</summary>
            private void ShowRecord(string record, string state)
            {
                int shiftEnd = record.IndexOfAny(_shiftSeparators);
                int workStart = record.IndexOfAny(_workSeparators);
                if (shiftEnd < 0 || workStart <= shiftEnd)
                {
                    _record.text = record;
                    _state.text = state;
                    return;
                }

                string shift = record.Substring(0, shiftEnd).Trim();
                string staff = record.Substring(shiftEnd + 1, workStart - shiftEnd - 1).Trim();
                _record.text = record.Substring(workStart + 1).Trim();
                _state.text = state.Length == 0 ? $"{shift}\n{staff}" : $"{shift}\n{staff}\n{state}";
            }

            /// <summary>주어진 width에 맞게 시설 정보를 배치하고 minimum 이상의 행 높이를 반환한다.</summary>
            internal float Arrange(float width, float minimum, bool floorPlan) =>
                CandidateWindowLayout.ArrangeRow(Row, _name, _record, _state, width, minimum, floorPlan);
        }

        /// <summary>한 구역을 가리키는 큰 지도와 작은 지도의 핀</summary>
        [Serializable]
        private sealed class Pin
        {
            [Tooltip("관할도 구역. 예: B7")]
            [SerializeField] private string _block;
            [SerializeField] private MapPin _large;
            [SerializeField] private MapPin _small;

            internal string Block => _block;
            internal MapPin Large => _large;
            internal RectTransform Target => (RectTransform)_large.transform;
            internal Rect Bounds
            {
                get
                {
                    RectTransform pin = Target;
                    Rect rect = pin.rect;
                    return new Rect(pin.anchoredPosition + Vector2.Scale(rect.min, pin.localScale),
                        Vector2.Scale(rect.size, pin.localScale));
                }
            }

            /// <summary>평면도에서의 방 중심 center를 미리보기 지도의 로컬 좌표로 환산해 핀을 옮긴다.</summary>
            internal void PlacePreview(Vector2 center)
            {
                RectTransform small = (RectTransform)_small.transform;
                Rect area = ((RectTransform)small.parent).rect;
                small.anchorMin = small.anchorMax = new Vector2(0f, 1f);
                small.anchoredPosition = new Vector2(area.width * center.x / FacilityOverlay.WIDTH, -area.height * center.y / FacilityOverlay.HEIGHT);
            }

            /// <summary>핀을 상태 state와 번호 number로 바꾼다. room이면 방 전체에, 아니면 핀에 usable에 따른 선택을 적용한다.</summary>
            internal void Show(MapPin.State state, string number, bool usable, bool room)
            {
                if (room) _large.ShowRoom(state, number, usable);
                else _large.Show(state, number, usable);
                _small.Show(state, number, false);
            }
        }

        /// <summary>지도 하나의 범위와 검색 진행, 고르거나 수색한 후보</summary>
        private sealed class Board
        {
            // 사진마다 점 하나가 범위의 테두리에서 들어온 깊이와 칠하는 차례, 지우는 차례.
            internal float[][] Depths { get; set; }
            internal float[][] Orders { get; set; }
            internal float[][] Erases { get; set; }
            /// <summary>대조한 사진의 번호를 겹친 순서대로 둔 것. 검색 중이면 지금 겹치는 사진도 든다</summary>
            internal int[] Photos { get; set; } = new int[0];
            /// <summary>현재 열람 중인 사진의 지도 번호</summary>
            internal int Selected { get; set; } = NONE;
            internal float SearchStart { get; set; }
            internal bool Finished { get; set; }
            internal float Elapsed { get; set; }
            internal bool Searching { get; set; }
            /// <summary>첫 검색에서 핀을 꽂은 후보</summary>
            internal int[] Listed { get; set; } = new int[0];
            /// <summary>시설 대조 또는 지리 검색에서 찾은 후보. 이 순서가 화면의 번호다</summary>
            internal int[] Remaining { get; set; } = new int[0];
            internal string Pick { get; set; }
            internal HashSet<IdentityCase.Facility> Excluded { get; } = new();
            internal HashSet<IdentityCase.Facility> Searched { get; } = new();
        }

        [Header("후보")]
        [SerializeField] private LocalizedString _searchedLabel;
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private GameObject _panel;
        [Tooltip("사건의 후보와 같은 순서. 후보가 가장 많은 날만큼 둔다")]
        [SerializeField] private Entry[] _entries;
        [Tooltip("문구에 맞춰 늘릴 후보 행의 최소 높이. 0이면 고정 높이를 쓴다")]
        [SerializeField, Min(0f)] private float _minimumRowHeight;
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("다른 눈의 사진까지 대조하기 전에 목록 대신 보이는 안내")]
        [SerializeField] private GameObject _crowded;
        [SerializeField] private RectTransform _legend;
        [SerializeField] private RectTransform _nameplate;
        [SerializeField] private TMP_Text _facilityName;
        [Tooltip("후보가 있는 구역마다 하나씩")]
        [SerializeField] private Pin[] _pins;

        [Header("지도 표시")]
        [SerializeField] private FacilityAtlas _atlas;
        [SerializeField] private RawImage _overlay;
        [SerializeField] private RawImage _preview;
        [Tooltip("관할도의 열과 행 수")]
        [SerializeField] private Vector2Int _blocks = new Vector2Int(12, 9);
        [Tooltip("시신을 찾은 구역의 색")]
        [SerializeField] private Color32 _siteColor = new Color32(232, 32, 32, 200);

        [Tooltip("범위를 그리는 구역 한 칸의 점 수")]
        [SerializeField, Range(4, 36)] private int _dotsPerBlock = 24;
        [Tooltip("두 사진의 범위가 겹쳐 남는 곳의 색")]
        [SerializeField] private Color32 _overlapColor = new Color32(0, 150, 255, 180);
        [Tooltip("한 사진의 범위에만 든 곳의 색")]
        [SerializeField] private Color32 _outsideColor = new Color32(0, 150, 255, 75);
        [Tooltip("겹치지 않아 지워지는 순간의 색")]
        [SerializeField] private Color32 _eraseColor = new Color32(90, 90, 105, 170);
        [Tooltip("범위의 테두리 색")]
        [SerializeField] private Color32 _edgeColor = new Color32(0, 90, 220, 255);
        [Tooltip("테두리의 두께. 구역 한 칸이 1이다")]
        [SerializeField, Min(0f)] private float _edgeWidth = 0.08f;

        [Header("검색 연출")]
        [Tooltip("큰 지도에서 검색하는 동안 보이는 진행 막대")]
        [SerializeField] private GameObject _progressBar;
        [SerializeField] private Image _progressFill;
        [Tooltip("사진 한 장의 범위를 모두 칠하는 시간")]
        [SerializeField, Min(0.1f)] private float _sweepSeconds = 1.4f;
        [Tooltip("앞 사진과 겹치지 않는 범위를 모두 지우는 시간. 첫 사진에는 지울 것이 없다")]
        [SerializeField, Min(0.1f)] private float _eraseSeconds = 1f;
        [Tooltip("범위를 다 칠한 뒤와 다 지운 뒤에 멈추는 시간")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.4f;
        [Tooltip("핀을 하나 꽂고 다음 핀을 꽂기까지의 시간")]
        [SerializeField, Min(0.01f)] private float _pinSeconds = 0.25f;
        // 지도 순서에 따라 청록, 주황, 보라, 분홍을 사용한다.
        private static readonly Color32[] PhotoColors =
        {
            new Color32(0, 126, 154, 255), new Color32(218, 99, 0, 255),
            new Color32(111, 68, 202, 255), new Color32(195, 38, 101, 255)
        };

        /// <summary>사진 번호 photo에 맞는 지도 범위의 색을 반환한다.</summary>
        private static Color32 PhotoColor(int photo) => PhotoColors[photo % PhotoColors.Length];

        private Texture2D _texture;
        private FacilityOverlay _floor;
        private Rect _visibleMap;
        private Color32[] _dots;
        private Button _hoverTarget;
        private MapPin _hoverPin;
        private Button _hoverRow;
        private string _hoverBlock;
        private string _site;
        private bool _revealSelection;
        private readonly CaseStates<Board> _boards = new CaseStates<Board>();

        internal event Action Changed;
        internal event Action ViewChanged;
        internal event Action RowsChanged;

        private readonly LocalizedString _planHint = new("Investigation", "foundation.plan.hint");
        private readonly LocalizedString _roomHint = new("Investigation", "foundation.plan.roomHint");
        internal bool IsFloorPlan => _floor != null;
        private IdentityCase Case => _calendar.MapCaseOf(_calendar.Current).Identity;
        private bool StairMap => Case.IsFacility && Case.SearchesStairs && _atlas.IsOverview;
        internal bool Overview => Case.IsFacility && _atlas.IsOverview && !Case.SearchesStairs;
        internal string AtlasTitle => _atlas.Title;
        internal string PhotoHint => IsFloorPlan ? _atlas.Hint : null;
        private IdentityCase VisiblePlan => IsFloorPlan && !_atlas.IsOverview ? _atlas.Focus : Case;
        private IdentityCase.Candidate[] Locations => StairMap ? Case.Stairs : VisiblePlan.Rooms;
        private Board Now => _boards.Of(_calendar.MapCaseOf(_calendar.Current));
        private int PickIndex => CandidateAt(Now.Pick);
        internal bool Picked => !Overview && Now.Pick != null && Now.Remaining.Contains(PickIndex);
        internal string Block => Now.Pick;

        /// <summary>현재 도면에서 방 코드 block에 해당하는 파견 장소를 반환한다.</summary>
        internal IdentityCase.Facility FacilityIn(string block) =>
            (IsFloorPlan && !Case.SearchesStairs ? _atlas.PlanFor(block) : Case).RoomIn(block);

        /// <summary>현재 사진 selected에 맞는 도면을 목록 배치 전에 준비하고 구역이 바뀌면 목록을 처음으로 돌린다.</summary>
        internal void FocusPhoto(int selected)
        {
            if (_texture == null) Initialize();
            IdentityCase previous = _atlas.Focus;
            _atlas.FocusPhoto(Case, selected);
            if (previous != _atlas.Focus || Now.Selected != selected)
                _scroll.verticalNormalizedPosition = 1f;
        }

        internal bool Searching => Now.Searching;
        /// <summary>검색을 한 번이라도 마쳐 지도에 핀이 있는지</summary>
        internal bool HasResult => Now.Finished;
        // 지도에 필요한 사진을 모두 대조해 후보의 이름을 보여 줄 수 있는지. 한 번에 모두 검색하면 핀을 꽂을 때부터 번호를 붙인다.
        private bool Narrowed => IsFloorPlan || Compared >= Case.SpatialPhotoCount;
        /// <summary>대조했거나 대조하는 중인 사진 수</summary>
        private int Compared => Now.Photos.Length;
        /// <summary>대조를 마친 사진으로 남은 후보 수</summary>
        internal int Count => Now.Remaining.Length;
        internal float Progress => Searching
            ? Mathf.InverseLerp(Now.SearchStart, RangesEnd + Mathf.Max(1, Now.Listed.Length) * _pinSeconds, Now.Elapsed)
            : 0f;
        /// <summary>지금 범위를 칠하거나 지우는 사진의 번호. 검색 중이 아니거나 범위를 모두 좁혔으면 음수다.</summary>
        internal int Photo => Searching && Step < Compared ? Now.Photos[Step] : NONE;
        // 지금 겹치는 사진이 겹친 순서로 몇 번째인지. 범위를 모두 좁혀 핀을 꽂는 중이면 대조한 사진 수와 같다.
        private int Step
        {
            get
            {
                int step = 0;
                while (step < Compared && Now.Elapsed >= StartOf(step + 1)) step++;
                return step;
            }
        }
        private float RangesEnd => StartOf(Compared);

        /// <summary>수신 순서 step의 사진이 지도에 나타나기 시작하는 누적 연출 시간을 반환한다. 지도에 처음 칠하는 사진은 지우는 시간이 없다.</summary>
        private float StartOf(int step)
        {
            if (Case.IsFacility) return 0f;
            return step * (_sweepSeconds + _holdSeconds) + Mathf.Max(0, step - 1) * (_eraseSeconds + _holdSeconds);
        }

        /// <summary>지도에 새로 도착한 사진 번호만 끝에 추가해 먼저 받은 범위와 연출 시간을 보존한다.</summary>
        private void ReceiveRanges(List<int> received)
        {
            if (Case.IsFacility)
            {
                if (Compared < Case.SpatialPhotoCount && received.Count > Compared)
                    Now.Photos = received.Where(photo => !Case.MemoryOnly(photo)).ToArray();
                return;
            }
            if (received.Count > Compared) Now.Photos = Now.Photos.Union(received).ToArray();
        }

        /// <summary>사진이 드러날 때부터 seconds만큼 새 범위를 펼치고 이전 범위 밖의 점을 지운다.</summary>
        internal void AdvancePreview(float seconds)
        {
            if (Case.IsFacility) return;
            Board board = Now;
            if (board.Finished || board.Elapsed >= RangesEnd) return;
            board.Elapsed = Mathf.Min(board.Elapsed + seconds, RangesEnd);
            Paint(null);
        }

        /// <summary>두 지도에 함께 쓰는 텍스처를 준비한다. 지도 화면이 꺼져 있어도 처음 쓸 때 한 번 실행된다.</summary>
        private void Initialize()
        {
            Vector2Int size = _blocks * _dotsPerBlock;
            if (Case.IsFacility)
            {
                _floor = new FacilityOverlay();
                _atlas.Prepare();
                _atlas.ViewChanged += ChangeWing;
                size = new Vector2Int(FacilityOverlay.WIDTH, FacilityOverlay.HEIGHT);
            }
            else _dots = new Color32[size.x * size.y];
            _texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _overlay.texture = _preview.texture = _texture;
        }

        /// <summary>현재 보는 구역만 바꾸고 해당 구역의 후보 행과 확대 상태를 다시 표시한다.</summary>
        private void ChangeWing()
        {
            ClearHover();
            _scroll.verticalNormalizedPosition = 1f;
            _revealSelection = Picked;
            ViewChanged?.Invoke();
        }

        public void OnScroll(PointerEventData data)
        {
            if (IsFloorPlan) _atlas.Scroll(data.scrollDelta.y);
        }

        /// <summary>관할도의 점마다 지금 쓰는 지도의 사진별 범위의 깊이와 차례를 재어 board에 둔다.</summary>
        private void Measure(Board board)
        {
            board.Depths = new float[Case.RangeCount][];
            board.Orders = new float[Case.RangeCount][];
            board.Erases = new float[Case.RangeCount][];
            for (int photo = 0; photo < Case.RangeCount; photo++)
            {
                float[] depths = board.Depths[photo] = new float[_dots.Length];
                float[] orders = board.Orders[photo] = new float[_dots.Length];
                float[] erases = board.Erases[photo] = new float[_dots.Length];
                for (int dot = 0; dot < _dots.Length; dot++)
                    depths[dot] = Case.RangeDepth(photo, PointOf(dot), out orders[dot], out erases[dot]);
            }
        }

        void OnDestroy()
        {
            if (_atlas != null) _atlas.ViewChanged -= ChangeWing;
            if (_texture != null) Destroy(_texture);
        }

        void OnDisable() => ClearHover();

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            Button target = null;
            if (mouse != null && Application.isFocused && !OptionsWindow.BlocksInput && _panel.activeInHierarchy &&
                EventSystem.current?.currentInputModule is InputSystemUIInputModule input)
            {
                GameObject hit = input.GetLastRaycastResult(mouse.deviceId).gameObject;
                if (hit != null) target = hit.GetComponentInParent<Button>();
            }
            if (target != null && target.IsInteractable() && IsFloorPlan && mouse.rightButton.wasPressedThisFrame)
                MarkRoom(target);
            if (target == _hoverTarget) return;
            ClearHover();
            if (target == null || !target.IsInteractable()) return;
            _hoverTarget = target;
            foreach (int index in Now.Remaining)
            {
                Button row = _entries[index].Button;
                if (!row.IsInteractable()) continue;
                string block = Locations[index].Block;
                foreach (Pin pin in _pins)
                {
                    if (pin.Block != block || (target != row && target.transform != pin.Target)) continue;
                    if (target == row)
                    {
                        _hoverPin = pin.Large;
                        _hoverPin.Hover(true);
                    }
                    else
                    {
                        _hoverRow = row;
                        row.targetGraphic.CrossFadeColor(row.colors.highlightedColor, 0f, true, true);
                    }
                    _hoverBlock = block;
                    DrawFloor();
                    RefreshNameplate();
                    return;
                }
            }
        }

        /// <summary>우클릭한 단추 target의 방을 제외하거나 복원한다. 실제 파견이나 재수색 답장에는 영향을 주지 않는다.</summary>
        private void MarkRoom(Button target)
        {
            foreach (int index in Now.Remaining)
            {
                if (_entries[index].Button != target && !Array.Exists(_pins,
                    pin => pin.Block == Locations[index].Block && pin.Target == target.transform)) continue;
                string block = Locations[index].Block;
                IdentityCase.Facility room = Locations[index];
                if (Now.Searched.Contains(room)) return;
                if (!Now.Excluded.Add(room)) Now.Excluded.Remove(room);
                if (Now.Pick == block)
                {
                    Now.Pick = null;
                    Changed?.Invoke();
                }
                else
                {
                    ShowEntries(true);
                    DrawFloor();
                }
                return;
            }
        }

        /// <summary>직전에 가리켰던 핀과 행의 강조를 풀고 선택한 장소의 이름표를 복원한다.</summary>
        private void ClearHover()
        {
            _hoverTarget = null;
            if (_hoverPin == null && _hoverRow == null) return;
            if (_hoverPin != null) _hoverPin.Hover(false);
            if (_hoverRow != null) _hoverRow.targetGraphic.CrossFadeColor(_hoverRow.colors.normalColor, 0f, true, true);
            _hoverPin = null;
            _hoverRow = null;
            _hoverBlock = null;
            DrawFloor();
            if (isActiveAndEnabled) RefreshNameplate();
        }

        /// <summary>현재 사건에서 구역 block에 해당하는 후보 번호를 찾고 후보가 아니면 음수를 반환한다.</summary>
        private int CandidateAt(string block)
        {
            if (block == null) return NONE;
            IdentityCase.Candidate[] locations = Locations;
            for (int i = 0; i < locations.Length; i++)
                if (locations[i].Block == block) return i;
            return NONE;
        }

        /// <summary>지도 핀의 구역 block을 이번 사건의 후보 번호로 바꿔 선택하고 해당 행을 보여 준다.</summary>
        public void ChooseBlock(string block) => Choose(CandidateAt(block));

        /// <summary>index번째 후보를 고른다. 이미 고른 후보이면 해제한다.</summary>
        public void Choose(int index)
        {
            if (Overview || (Case.SearchesStairs && !StairMap) || !Now.Remaining.Contains(index)) return;
            string block = Locations[index].Block;
            IdentityCase.Facility room = Locations[index];
            if (Now.Searched.Contains(room)) return;
            Now.Excluded.Remove(room);
            Now.Pick = Now.Pick == block ? null : block;
            _revealSelection = Picked;
            Changed?.Invoke();
        }

        /// <summary>선택 직후 바뀐 행과 목록 높이를 반영해 가려진 시설이 보이도록 스크롤한다.</summary>
        internal void RevealSelection()
        {
            if (!_revealSelection || !_scroll.isActiveAndEnabled) return;
            _revealSelection = false;
            if (!Picked) return;
            RectTransform row = _entries[PickIndex].Row;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            _scroll.StopMovement();
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_scroll.viewport, row);
            Rect view = _scroll.viewport.rect;
            float shift = bounds.max.y > view.yMax ? view.yMax - bounds.max.y : Mathf.Max(0f, view.yMin - bounds.min.y);
            _scroll.content.anchoredPosition += Vector2.up * shift;
        }

        /// <summary>실제로 파견한 시설 room을 수색한 곳으로 남기고 선택을 푼다.</summary>
        internal void MarkSearched(IdentityCase.Facility room)
        {
            Now.Searched.Add(room);
            Now.Pick = null;
        }

        /// <summary>고른 후보를 해제한다. restart가 참이면 수색한 기록도 지운다.</summary>
        internal void Clear(bool restart)
        {
            Now.Pick = null;
            if (restart)
            {
                Now.Searched.Clear();
                Now.Excluded.Clear();
            }
        }

        /// <summary>수신한 사진 received의 범위 연출을 이어서 마친 뒤 공통 구역에 후보 핀을 꽂는다.</summary>
        internal void Search(List<int> received)
        {
            ReceiveRanges(received);
            Now.Listed = Now.Remaining = Matches();
            Now.SearchStart = Now.Elapsed;
            Now.Searching = true;
        }

        /// <summary>현재 평면도의 모든 방을 반환한다. 지리 지도에서만 사진 범위의 교집합을 반환한다.</summary>
        private int[] Matches() => Enumerable.Range(0, Locations.Length)
            .Where(candidate => IsFloorPlan || Now.Photos.All(photo => Case.InRange(photo, candidate))).ToArray();

        /// <summary>검색 시간을 seconds만큼 진행하고 마지막 핀까지 꽂으면 완료 상태로 바꾸고 참을 반환한다.</summary>
        internal bool Advance(float seconds)
        {
            Now.Elapsed += seconds;
            if (Progress < 1f) return false;
            Now.Searching = false;
            Now.Finished = true;
            _scroll.verticalNormalizedPosition = 1f;
            return true;
        }

        /// <summary>지금까지 칠한 범위와 꽂은 핀을 두 지도에 그리고 진행 막대를 채운다. 시설 기록을 보일지는 listed, 고를 수 있는지는 usable로 정한다. site가 있으면 시신을 찾은 곳만 칠한다.</summary>
        internal void Show(bool listed, bool usable, string site, List<int> received, int selected)
        {
            _site = site;
            if (!listed) _revealSelection = false;
            ClearHover();
            if (_texture == null) Initialize();
            ReceiveRanges(received);
            Now.Selected = selected;
            if (IsFloorPlan)
            {
                _atlas.Refresh(Case, site == null && Now.Photos.Contains(selected) ? selected : NONE, Now.Pick);
                Now.Listed = Now.Remaining = Matches();
                Now.Finished = true;
            }
            else if (Now.Depths == null) Measure(Now);
            if (Case.SearchesStairs && !StairMap) usable = false;
            _panel.SetActive(listed);
            _scroll.gameObject.SetActive(Narrowed);
            _crowded.SetActive(!Narrowed);
            _progressBar.SetActive(Searching);
            _progressFill.fillAmount = Progress;
            ShowEntries(usable);
            RowsChanged?.Invoke();
            foreach (Pin pin in _pins) ShowPin(pin, usable && Narrowed && !Searching, site);
            RefreshNameplate();
            Paint(site);
        }

        /// <summary>남은 후보의 시설 기록만 보이고, usable이 참일 때만 고를 수 있게 한다.</summary>
        private void ShowEntries(bool usable)
        {
            for (int i = 0; i < _entries.Length; i++)
                if (!Now.Remaining.Contains(i)) _entries[i].Hide();
            foreach (int i in Now.Remaining)
            {
                IdentityCase.Facility room = Locations[i];
                _entries[i].Show(NumberOf(i), room.Key, room.Note, _searchedLabel,
                    Now.Pick == Locations[i].Block, Now.Searched.Contains(room), usable, Now.Excluded.Contains(room));
            }
        }

        /// <summary>각 행을 width에 맞춰 줄바꿈하고 기본 창에서 먼저 보일 visibleRows개 높이와 간격을 합해 반환한다.</summary>
        internal float ArrangeRows(float width, int visibleRows)
        {
            float height = 0f;
            int count = 0;
            foreach (Entry entry in _entries)
            {
                if (!entry.Row.gameObject.activeSelf) continue;
                float row = entry.Arrange(width, _minimumRowHeight, IsFloorPlan);
                if (count >= visibleRows) continue;
                if (count > 0) height += 1f;
                height += row;
                count++;
            }
            return height;
        }

        /// <summary>후보 candidate의 표시 번호를 반환한다. 평면도는 전체와 후보 목록에서 같은 방 번호를 사용한다.</summary>
        private int NumberOf(int candidate) => IsFloorPlan ? candidate + 1 : Array.IndexOf(Now.Remaining, candidate) + 1;

        /// <summary>후보 번호 candidate가 앞선 검색에서 나왔다가 새 사진의 범위를 벗어나 빠졌으면 참을 반환한다.</summary>
        private bool Dropped(int candidate) => HasResult && !Now.Remaining.Contains(candidate);

        /// <summary>핀 pin의 구역이 이미 꽂은 후보인지, 빠졌거나 골랐거나 수색했는지에 맞춰 핀을 바꾼다. site가 있으면 그 구역의 핀만 또렷하게 남긴다.</summary>
        private void ShowPin(Pin pin, bool usable, string site)
        {
            int candidate = CandidateAt(pin.Block);
            // 핀은 범위를 모두 칠한 순간부터 후보 번호 순서로 하나씩 꽂힌다.
            int order = Array.IndexOf(Now.Listed, candidate);
            bool placed = !Overview && order >= 0 && (HasResult || (Searching && Now.Elapsed >= RangesEnd + order * _pinSeconds));
            MapPin.State state = MapPin.State.Found;
            if (!placed) state = MapPin.State.Hidden;
            else if (site != null) state = pin.Block == site ? MapPin.State.Found : MapPin.State.Faded;
            else if (Dropped(candidate)) state = MapPin.State.Faded;
            else if (Now.Pick == pin.Block) state = MapPin.State.Picked;
            else if (Now.Searched.Contains(Locations[candidate])) state = MapPin.State.Searched;
            // 목록에 이름이 나오는 후보에만 번호를 붙인다.
            if (Case.SearchesStairs && !StairMap && Case.Stairs.Any(stair => stair.Block == pin.Block))
                pin.Large.ClearStair();
            pin.Show(state, placed && Narrowed && !Dropped(candidate) ? NumberOf(candidate).ToString("00") : "", usable, Case.IsFacility && candidate >= 0);
        }

        /// <summary>뷰포트의 width와 height에 맞춰 전체 지도와 수색 범위, 핀을 같은 좌표로 배치한다.</summary>
        internal void FitMap(float width, float height)
        {
            // 시신을 발견한 뒤에만 범례 자리를 남긴다.
            float legend = _legend.gameObject.activeSelf && !Overview ? 40f : 0f;
            float top = legend + (IsFloorPlan ? FacilityAtlas.NAV_HEIGHT : 0f);
            if (IsFloorPlan) _atlas.Fit(width, height);
            if (StairMap)
            {
                _nameplate.parent.SetAsLastSibling();
                legend = 0f;
                top = FacilityAtlas.NAV_HEIGHT;
            }
            height = Mathf.Max(1f, height - top);
            float viewport = height;
            if (StairMap || IsFloorPlan && _panel.activeSelf) height = Mathf.Max(1f, height - PLAN_STRIP);
            float step = width / _blocks.x;
            _visibleMap = new Rect(0f, -height, width, height);
            ResponsiveWindowLayout.SetRect((RectTransform)transform, 0f, 0f, width, top + viewport);
            ResponsiveWindowLayout.SetRect(_overlay.rectTransform, 0f, top, width, height);
            ResponsiveWindowLayout.SetRect((RectTransform)_nameplate.parent, 0f, top, width, viewport);
            if (legend > 0f) ResponsiveWindowLayout.SetRect(_legend, width - 196f, top - legend + 5f, 192f, 30f);
            foreach (Pin pin in _pins)
            {
                if (Case.IsFacility)
                {
                    int index = CandidateAt(pin.Block);
                    if (index >= 0)
                    {
                        if (StairMap)
                        {
                            RectInt bounds = Locations[index].Room;
                            pin.Large.FitStair(bounds, width, height);
                            pin.PlacePreview(new Vector2(bounds.center.x * FacilityOverlay.WIDTH / FacilityCampusPlan.WIDTH,
                                bounds.center.y * FacilityOverlay.HEIGHT / FacilityCampusPlan.HEIGHT));
                            continue;
                        }
                        PlanSpace room = VisiblePlan.SpaceAt(index);
                        float sx = width / FacilityOverlay.WIDTH;
                        float sy = height / FacilityOverlay.HEIGHT;
                        FacilityEquipment signage = Locations[index].Equipment & (FacilityEquipment.ExitSign | FacilityEquipment.LeftExit);
                        pin.Large.FitRoom(room, new Vector2(sx, sy), signage == FacilityEquipment.ExitSign);
                        pin.PlacePreview(room.Bounds.center);
                    }
                    continue;
                }
                float x = (pin.Block[0] - 'A' + .5f) * step;
                float y = (pin.Block[1] - '1' + .5f) * height / _blocks.y;
                pin.Target.anchoredPosition = new Vector2(x, -y);
                pin.Large.FitHitArea(step, height / _blocks.y);
            }
            RefreshNameplate();
        }

        /// <summary>현재 핀 배치에 맞춰 발견 지점, 가리키는 시설 또는 선택한 시설 옆에 이름을 붙이고 대상이 없으면 숨긴다.</summary>
        internal void RefreshNameplate()
        {
            if (_texture == null) return;
            string block = _hoverBlock ?? _site ?? (Picked ? Block : null);
            if (Overview || CandidateAt(block) < 0) block = null;
            Pin selected = block == null ? null : Array.Find(_pins, item => item.Block == block);
            if (IsFloorPlan && _panel.activeSelf)
            {
                _nameplate.gameObject.SetActive(true);
                _facilityName.text = Case.SearchesStairs && !StairMap ? FoundationExit.Text("stairsReturn")
                    : StairMap && selected != null ? FacilityIn(block).Key.GetLocalizedString()
                    : selected == null || (_hoverBlock == null && _atlas.Hint != null)
                    ? _atlas.Hint ?? _planHint.GetLocalizedString() :
                    string.Format(_roomHint.GetLocalizedString(), VisiblePlan.RoomIn(block).Key.GetLocalizedString());
                float stripWidth = _visibleMap.width;
                ResponsiveWindowLayout.SetRect(_nameplate, 0f, _visibleMap.height, stripWidth, PLAN_STRIP);
                ResponsiveWindowLayout.SetRect(_facilityName.rectTransform, 8f, 0f, stripWidth - 16f, PLAN_STRIP);
                return;
            }
            _nameplate.gameObject.SetActive(selected != null);
            if (selected == null) return;

            _facilityName.text = VisiblePlan.RoomIn(block).Key.GetLocalizedString();

            // 핀과 이름표는 같은 지도 안에서 왼쪽 위를 기준으로 배치한다.
            Rect area = _visibleMap;
            if (area.width <= 0f) return;
            if (Case.IsFacility)
            {
                float labelWidth = Mathf.Min(area.width, Mathf.Ceil(_facilityName.preferredWidth) + 20f);
                float labelHeight = Mathf.Ceil(_facilityName.preferredHeight) + 8f;
                float left = Mathf.Clamp(selected.Bounds.center.x - labelWidth * .5f, 0f, area.width - labelWidth);
                ResponsiveWindowLayout.SetRect(_nameplate, left, (area.height - labelHeight) * .5f, labelWidth, labelHeight);
                ResponsiveWindowLayout.SetRect(_facilityName.rectTransform, 8f, 0f, labelWidth - 16f, labelHeight);
                return;
            }
            Rect pin = selected.Bounds;
            Vector2 center = pin.center;
            float gap = pin.width * .5f + 4f;
            float side = Mathf.Max(center.x - area.xMin, area.xMax - center.x) - gap;
            float width = Mathf.Min(side, Mathf.Ceil(_facilityName.preferredWidth) + 20f);
            float height = Mathf.Ceil(_facilityName.GetPreferredValues(_facilityName.text, width - 16f, Mathf.Infinity).y) + 10f;
            bool right = center.x < area.center.x;
            float x = right ? center.x + gap : center.x - gap - width;
            float y = Mathf.Clamp(-center.y - height * .5f, 0f, Mathf.Max(0f, area.height - height));
            // 비교 배치에서 핀 간격이 좁아지면 옆 핀의 번호를 가리지 않는 자리까지 이름표를 옮긴다.
            Rect label = new Rect(x, -y - height, width, height);
            foreach (Pin other in _pins)
            {
                if (other == selected || !other.Large.Visible) continue;
                Rect bounds = other.Bounds;
                if (!label.Overlaps(bounds)) continue;
                float next = right ? bounds.xMax + 4f : bounds.xMin - width - 4f;
                if (next >= area.xMin && next + width <= area.xMax) label.x = next;
            }
            ResponsiveWindowLayout.SetRect(_nameplate, label.x, y, width, height);
            ResponsiveWindowLayout.SetRect(_facilityName.rectTransform, 8f, 0f, width - 16f, height);
        }

        /// <summary>텍스처의 점 번호 dot을 관할도의 왼쪽 위가 0이고 구역 한 칸이 1인 자리로 바꿔 반환한다.</summary>
        private Vector2 PointOf(int dot)
        {
            int width = _blocks.x * _dotsPerBlock;
            // 텍스처는 아래 줄부터 저장하므로 위아래를 뒤집는다.
            return new Vector2((dot % width + 0.5f) / _dotsPerBlock, _blocks.y - (dot / width + 0.5f) / _dotsPerBlock);
        }

        /// <summary>재단 도면에서 선택한 방, 가리킨 방과 회수 지점만 그린다.</summary>
        private void DrawFloor()
        {
            if (!IsFloorPlan || Overview) return;
            if (StairMap)
            {
                int mask = Case.MatchRooms(Locations, _site == null ? Now.Selected : NONE);
                foreach (Pin pin in _pins)
                {
                    int index = CandidateAt(pin.Block);
                    if (index < 0) continue;
                    pin.Large.MarkStair((mask & (1 << index)) != 0, Now.Excluded.Contains(Locations[index]),
                        pin.Block == _hoverBlock, pin.Block == _site);
                }
                return;
            }
            int excluded = 0;
            for (int i = 0; i < Locations.Length; i++)
                if (Now.Excluded.Contains(Locations[i])) excluded |= 1 << i;
            _floor.Draw(_texture, VisiblePlan, Picked ? PickIndex : NONE, CandidateAt(_hoverBlock),
                CandidateAt(_site), excluded, _atlas.Hints);
        }

        /// <summary>점마다 범위가 겹친 정도에 맞는 색을 두 지도에 칠한다. 구역 이름 site가 있으면 그 구역만 칠하고 나머지는 비운다.</summary>
        private void Paint(string site)
        {
            if (Case.IsFacility)
            {
                DrawFloor();
                return;
            }
            int count = Step;
            float time = Now.Elapsed - StartOf(count);
            float sweep = time / _sweepSeconds;
            float erase = count == 0 ? 0f : (time - _sweepSeconds - _holdSeconds) / _eraseSeconds;
            Board board = Now;
            Vector2 center = site == null ? Vector2.zero : new Vector2(site[0] - 'A' + .5f, site[1] - '1' + .5f);
            for (int dot = 0; dot < _dots.Length; dot++)
            {
                if (site == null) _dots[dot] = RangeColor(board, dot, count, sweep, erase);
                else
                {
                    bool inside = (PointOf(dot) - center).sqrMagnitude <= .25f;
                    _dots[dot] = inside ? _siteColor : (Color32)Color.clear;
                }
            }
            _texture.SetPixels32(_dots);
            _texture.Apply(false);
        }

        /// <summary>공통 영역의 점 dot에 가장 가까운 사진 경계의 색을 쓰고 선택된 경계는 굵게 표시한다.</summary>
        private Color32 KeptColor(Board board, int dot, int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                int photo = board.Photos[i];
                float width = photo == board.Selected ? _edgeWidth * 1.7f : _edgeWidth;
                if (board.Depths[photo][dot] < width) return PhotoColor(photo);
            }
            if (count > 1) return _overlapColor;
            Color32 tint = PhotoColor(board.Photos[0]);
            tint.a = _outsideColor.a;
            return tint;
        }

        /// <summary>범위 board에서 점 dot의 색을 반환한다. 겹친 순서로 앞 사진 count장을 거쳐 남은 곳에, sweep만큼 칠하고 erase만큼 지운 다음 사진의 범위를 겹친다. 진행률은 0에서 1까지이고, 양쪽에 다 든 곳만 지워지지 않는다.</summary>
        private Color32 RangeColor(Board board, int dot, int count, float sweep, float erase)
        {
            if (board.Photos.Length == 0) return Color.clear;
            float kept = float.MaxValue;
            for (int i = 0; i < count; i++) kept = Mathf.Min(kept, board.Depths[board.Photos[i]][dot]);
            bool before = count > 0 && kept >= 0f;
            if (count == board.Photos.Length)
            {
                if (!before) return Color.clear;
                if (board.Finished || board.Searching) return kept < _edgeWidth ? _edgeColor : _overlapColor;
                return KeptColor(board, dot, count);
            }
            int next = board.Photos[count];
            float depth = board.Depths[next][dot];
            bool now = depth >= 0f && board.Orders[next][dot] <= sweep;
            if (!before && !now) return Color.clear;
            if (before && now) return KeptColor(board, dot, count + 1);
            if (before && erase <= 0f) return KeptColor(board, dot, count);
            if (erase > 0f)
            {
                // 조각마다 차례가 오면 잠깐 색이 바뀌었다가 사라진다.
                float left = board.Erases[now ? next : board.Photos[0]][dot] * (1f - ERASE_FLASH) + ERASE_FLASH - erase;
                if (left <= 0f) return Color.clear;
                if (left <= ERASE_FLASH) return _eraseColor;
            }
            Color32 tint = PhotoColor(now ? next : board.Photos[count - 1]);
            if ((now ? depth : kept) >= _edgeWidth) tint.a = _outsideColor.a;
            return tint;
        }
    }
}
