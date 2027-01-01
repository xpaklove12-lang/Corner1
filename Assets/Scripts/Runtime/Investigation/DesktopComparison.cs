using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>수사 단말에서 보이는 창을 나란히 놓고 비교를 마치면 원래 자리나 사용자가 바꾼 크기로 돌린다.</summary>
    public sealed class DesktopComparison : MonoBehaviour
    {
        [Header("작업 표시줄")]
        [SerializeField] private DesktopWorkspace _workspace;
        [SerializeField] private RectTransform _taskbar;
        [SerializeField] private Button _button;
        [SerializeField] private TaskbarHint _hint;
        [SerializeField] private LocalizedString _compareLabel;
        [SerializeField] private LocalizedString _restoreLabel;

        [Header("비교 영역")]
        [SerializeField, Min(0f)] private float _iconWidth = 100f;
        [SerializeField, Min(0f)] private float _gap = 10f;
        [Tooltip("창 세 개를 놓을 때 왼쪽 위아래 두 창이 차지하는 너비의 비율")]
        [SerializeField, Range(0.3f, 0.7f)] private float _leftShare = 0.545f;
        [Tooltip("함께 보이는 창의 수. 넘으면 가장 오래 앞에 오지 않은 창이 작업 표시줄로 내려간다")]
        [SerializeField, Min(2)] private int _mostWindows = 4;
        [Tooltip("처음 열 때 사진 창 너비의 몇 배까지 지도를 넓힐지 정한다. 0이면 저장된 너비를 쓴다.")]
        [SerializeField, Min(0f)] private float _initialMapWidthRatio;

        [Header("신원 확인 자료의 첫 배치")]
        [Tooltip("검안서를 처음 대조할 때의 왼쪽 아래 좌표와 크기. 폭이나 높이가 0이면 배치하지 않는다.")]
        [SerializeField] private Rect _autopsyFrame;
        [Tooltip("소지품을 처음 대조할 때의 왼쪽 아래 좌표와 크기. 폭이나 높이가 0이면 배치하지 않는다.")]
        [SerializeField] private Rect _belongingsFrame;

        [Header("소지품을 낼 때의 배치")]
        [Tooltip("낼 소지품을 고르는 창의 왼쪽 아래 좌표와 크기")]
        [SerializeField] private Rect _proofFrame;
        [Tooltip("소지품을 받을 메신저의 왼쪽 아래 좌표와 크기")]
        [SerializeField] private Rect _proofChatFrame;
        private readonly HashSet<DesktopWindow> _placedReferences = new();
        private readonly List<(DesktopWindow window, DesktopResizer resizer)> _windows = new();
        private (DesktopResizer photo, DesktopResizer map) _evidence;
        private DesktopResizer[] _compared = System.Array.Empty<DesktopResizer>();

        internal Button Button => _button;
        internal int MostWindows => _mostWindows;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshLabel;
            _workspace.Resized += FollowDesktop;
            RefreshLabel();
            FollowDesktop();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshLabel;
            _workspace.Resized -= FollowDesktop;
        }

        /// <summary>바탕 화면의 크기가 바뀌면 사용자가 크기를 바꾼 창을 작업 영역 안에 다시 놓는다. 비교하느라 배치한 창은 그대로 둔다. 입력값은 없다.</summary>
        private void FollowDesktop()
        {
            foreach (var entry in _windows)
                if (entry.resizer.Maximized || entry.resizer.Kept) entry.resizer.RestoreFrame();
        }

        /// <summary>새로 보이는 창 window의 저장된 배치를 복원하고 처음 여는 지도만 사진 옆 공간에 맞춰 넓힌다.</summary>
        internal void PlaceKept(DesktopWindow window)
        {
            foreach (var entry in _windows)
            {
                if (entry.window != window) continue;
                if (entry.resizer.Maximized || entry.resizer.Kept) entry.resizer.RestoreFrame();
                if (entry.resizer == _evidence.map && _placedReferences.Add(window)) PlaceInitialMap();
                return;
            }
        }

        /// <summary>사진의 복원 위치와 초기 너비 비율을 기준으로 지도에 옆 공간을 배정한다. 사진과 이미 넓은 지도는 그대로 둔다.</summary>
        private void PlaceInitialMap()
        {
            if (_initialMapWidthRatio <= 0f) return;
            // 사진보다 지도를 먼저 열어도 사진이 복원될 자리는 비워 둔다.
            Rect photo = _evidence.photo.OpeningFrame;
            Rect area = _workspace.Area;
            area.xMin += _iconWidth;
            area.xMax -= _gap;
            Rect space = BesidePhoto(area, photo);
            float width = Mathf.Min(space.width, photo.width * _initialMapWidthRatio);
            if (space.Overlaps(photo) || width <= _evidence.map.DesktopFrame.width) return;

            float left = space.xMin >= photo.xMax ? space.xMin : space.xMax - width;
            _evidence.map.PlaceInitialFrame(new Rect(left, photo.yMax - _evidence.map.OriginalHeight,
                width, _evidence.map.OriginalHeight));
        }

        /// <summary>현재 비교 상태에 따라 작업 표시줄 단추의 눌림과 현재 언어의 동작 안내를 갱신한다.</summary>
        private void RefreshLabel()
        {
            bool restore = _compared.Length > 0;
            _hint.SetAction((restore ? _restoreLabel : _compareLabel).GetLocalizedString(), restore);
        }

        /// <summary>단말의 창 windows에서 크기 조절기를 찾고 사진 창 photo와 지도 창 map의 위치를 비교할 수 있도록 연결하고, 사용자가 바꿔 둔 크기와 자리를 불러온다.</summary>
        internal void Bind(IEnumerable<DesktopWindow> windows, DesktopWindow photo, DesktopWindow map)
        {
            foreach (DesktopWindow window in windows)
            {
                DesktopResizer resizer = window.GetComponentInChildren<DesktopResizer>(true);
                // 끌어서 크기를 바꿀 때 쓰는 처음 배율도 여기에서 기억한다.
                resizer.LoadFrame();
                _windows.Add((window, resizer));
                if (window == photo) _evidence.photo = resizer;
                else if (window == map)
                {
                    // 저장된 높이에는 후보 목록도 포함될 수 있어 지도는 폭과 위치만 복원한다.
                    _evidence.map = resizer;
                    resizer.FollowContentHeight();
                }
            }
        }

        /// <summary>신원 확인에서 window를 처음 대조할 때만 검안서 또는 소지품 칸에 맞추고 이후의 이동과 수동 비교를 보존한다.</summary>
        internal void PlaceReference(DesktopWindow window, bool autopsy)
        {
            Rect cell = autopsy ? _autopsyFrame : _belongingsFrame;
            if (cell.width <= 0 || cell.height <= 0 || !_placedReferences.Add(window)) return;
            DesktopResizer resizer = _windows.First(entry => entry.window == window).resizer;
            if (resizer.Maximized || resizer.Kept || _compared.Contains(resizer)) return;
            resizer.RememberFrame();
            FitWindow(resizer, cell);
        }

        /// <summary>대화 상대에게 낼 소지품의 창 items와 메신저 chat을 처음 한 번만 나란히 놓는다. 사용자가 정한 크기도 가려지지 않게 맞추되 저장된 값은 바꾸지 않는다.</summary>
        internal void PlaceProof(DesktopWindow items, DesktopWindow chat)
        {
            if (!_placedReferences.Add(items)) return;
            Place(items, _proofFrame);
            Place(chat, _proofChatFrame);

            void Place(DesktopWindow window, Rect cell)
            {
                DesktopResizer resizer = _windows.First(entry => entry.window == window).resizer;
                window.RestoreSize();
                resizer.RememberFrame();
                resizer.Release(true);
                FitWindow(resizer, cell);
            }
        }

        /// <summary>비교 요청 시 현재 보이는 창만 배치하고 다시 누르면 그때 배치한 창만 원래 자리나 사용자가 바꾼 크기로 돌린다.</summary>
        internal void Toggle()
        {
            if (_compared.Length > 0)
            {
                foreach (var entry in _windows)
                {
                    if (!_compared.Contains(entry.resizer)) continue;
                    entry.window.RestoreSize();
                    entry.resizer.Release(false);
                    entry.resizer.RestoreFrame();
                }
                _compared = System.Array.Empty<DesktopResizer>();
            }
            else
            {
                var visible = _windows.Where(entry => entry.window.IsShown).ToArray();
                if (visible.Length < 2) return;
                // 사진 창까지 원래 크기로 돌려야 비교할 자리를 올바르게 계산할 수 있다.
                foreach (var entry in visible) entry.window.RestoreSize();
                _compared = visible.Select(entry => entry.resizer).Where(window => window != _evidence.photo).ToArray();
                foreach (DesktopResizer window in _compared)
                {
                    window.RememberFrame();
                    // 나란히 놓은 자리가 사용자가 정한 자리로 저장되지 않게 한다.
                    // 사진 옆에 지도만 놓이면 아래쪽을 다른 창과 나누지 않아 검색 결과를 펼칠 수 있다.
                    window.Release(true, window == _evidence.map && _compared.Length == 1);
                }
                Arrange(_compared, visible.Any(entry => entry.resizer == _evidence.photo));
            }
            RefreshLabel();
        }

        /// <summary>사진 창이 차지한 frame 양쪽 중 넓은 쪽을 골라 작업 영역 area에서 쓸 수 있는 자리를 반환한다.</summary>
        private Rect BesidePhoto(Rect area, Rect frame)
        {
            float left = frame.xMin - area.xMin;
            float right = area.xMax - frame.xMax;
            // 사진을 화면 너비만큼 키운 경우 다른 창이 사라지지 않게 겹쳐 놓는다.
            if (Mathf.Max(left, right) <= _gap * 2f) return area;
            if (right >= left) area.xMin = frame.xMax + _gap;
            else area.xMax = frame.xMin - _gap;
            return area;
        }

        /// <summary>사진 창을 고정하고 남은 영역에 다른 창을 배치한다. 사진 옆에 창이 두 개면 위아래로 나눈다.</summary>
        private void Arrange(DesktopResizer[] visible, bool reading)
        {
            Rect area = _workspace.Area;
            area.xMin += _iconWidth;
            area.xMax -= _gap;
            area.yMin += _taskbar.rect.height + _gap;
            area.yMax -= _gap;
            if (!reading && visible.Length == 3)
            {
                ArrangeThree(visible);
                return;
            }

            bool stack = reading && visible.Length <= 2;
            int columns = stack ? 1 : Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(visible.Length)));
            int rows = (visible.Length + columns - 1) / columns;
            float[] widths = new float[columns];
            float[] heights = new float[rows];
            float[] fixedWidths = new float[columns];
            float[] fixedHeights = new float[rows];
            for (int i = 0; i < visible.Length; i++)
            {
                Vector2 minimum = visible[i].MinimumSize;
                widths[i % columns] = Mathf.Max(widths[i % columns], minimum.x);
                heights[i / columns] = Mathf.Max(heights[i / columns], minimum.y);
                if (!visible[i].Responsive) continue;
                fixedWidths[i % columns] = Mathf.Max(fixedWidths[i % columns], minimum.x);
                fixedHeights[i / columns] = Mathf.Max(fixedHeights[i / columns], minimum.y);
            }

            if (reading)
            {
                Rect beside = BesidePhoto(area, _evidence.photo.DesktopFrame);
                // 사진 옆에 열을 놓을 수 없으면 사진을 움직이지 않고 앞쪽 작업 영역을 쓴다.
                float minimum = fixedWidths.Sum() + _gap * (columns - 1);
                if (beside.width >= minimum && (columns == 1 || beside.width >= widths.Sum() * .65f)) area = beside;
            }
            Vector2 available = new Vector2(area.width - _gap * (columns - 1),
                area.height - _gap * (rows - 1));
            Vector2 required = new Vector2(widths.Sum(), heights.Sum());
            float scale = Mathf.Min(1f, available.x / required.x, available.y / required.y);
            Vector2 extra = available - required * scale;
            float top = area.yMax;
            if (rows == 1)
            {
                float preferred = visible.Max(window => window.OriginalHeight) * scale;
                float height = Mathf.Clamp(preferred, heights[0] * scale, available.y);
                extra.y = height - heights[0] * scale;
                if (reading && visible.Length == 1 && visible[0] == _evidence.map)
                    top = Mathf.Clamp(_evidence.photo.DesktopFrame.yMax, area.yMin + height, _workspace.Area.yMax);
                else top -= (available.y - height) * .5f;
            }
            Allocate(widths, fixedWidths, scale, extra.x);
            Allocate(heights, fixedHeights, scale, extra.y);
            for (int row = 0; row < rows; row++)
            {
                float left = area.xMin;
                float height = heights[row];
                int count = Mathf.Min(columns, visible.Length - row * columns);
                for (int column = 0; column < count; column++)
                {
                    int index = row * columns + column;
                    float width = widths[column];
                    if (count == 1) left += (area.xMax - left - width) * .5f;
                    bool alignTop = reading && rows == 1 && visible[index] == _evidence.map;
                    Vector2 minimum = visible[index].MinimumSize;
                    float fit = Mathf.Min(scale, width / minimum.x, height / minimum.y);
                    visible[index].FitCell(new Rect(left, top - height, width, height), fit, alignTop);
                    left += width + _gap;
                }
                top -= height + _gap;
            }
        }

        /// <summary>칸 크기 sizes에 배율 scale과 여백 extra를 적용하고 반응형 창에 필요한 최소 공간 limits를 먼저 배정한다.</summary>
        private static void Allocate(float[] sizes, float[] limits, float scale, float extra)
        {
            float available = sizes.Sum() * scale + extra;
            float reserved = limits.Sum();
            float spare = 0f;
            for (int i = 0; i < sizes.Length; i++)
            {
                sizes[i] = Mathf.Max(0f, sizes[i] * scale + extra / sizes.Length - limits[i]);
                spare += sizes[i];
            }
            for (int i = 0; i < sizes.Length; i++)
            {
                if (reserved >= available && reserved > 0f) sizes[i] = limits[i] * available / reserved;
                else sizes[i] = limits[i] + (spare > 0f ? sizes[i] * (available - reserved) / spare : 0f);
            }
        }

        /// <summary>
        /// 보이는 창 셋 visible에서 글을 읽는 창 하나를 오른쪽에 길게 놓고 나머지 둘을 왼쪽 위아래에 놓는다.
        /// 글을 읽는 창이 없으면 배치 순서의 마지막 창을 오른쪽에 놓는다. 세 창의 자리와 배율을 바꾼다.
        /// </summary>
        private void ArrangeThree(DesktopResizer[] visible)
        {
            DesktopResizer right = visible.LastOrDefault(window => window.ForReading);
            if (right == null) right = visible[^1];
            // 왼쪽에서도 글을 읽는 창을 아래에 두어 사진이 늘 위에 놓이게 한다.
            DesktopResizer[] left = visible.Where(window => window != right).OrderBy(window => window.ForReading).ToArray();

            Rect area = _workspace.Area;
            Rect free = Rect.MinMaxRect(area.xMin + _iconWidth, area.yMin + _taskbar.rect.height + _gap, area.xMax - _gap, area.yMax - _gap);
            float room = free.width - _gap;
            float width = Mathf.Clamp(room * _leftShare, left.Max(window => window.Responsive ? window.MinimumSize.x : 0f),
                room - (right.Responsive ? right.MinimumSize.x : 0f));
            // 왼쪽 두 창의 높이는 저마다의 비율로 나누고, 남는 높이는 글을 더 보여 줄 수 있는 아래 창에 준다.
            float upper = HeightAt(left[0], width);
            float spare = free.height - _gap - upper - HeightAt(left[1], width);
            if (left[0].ForReading == left[1].ForReading) upper += spare * 0.5f;
            float[] heights = { upper, free.height - _gap - upper };
            Allocate(heights, left.Select(window => window.Responsive ? window.MinimumSize.y : 0f).ToArray(), 1f, 0f);
            upper = heights[0];
            FitWindow(left[0], new Rect(free.xMin, free.yMax - upper, width, upper));
            FitWindow(left[1], new Rect(free.xMin, free.yMin, width, free.height - _gap - upper));
            FitWindow(right, new Rect(free.xMin + width + _gap, free.yMin, free.width - width - _gap, free.height));
        }

        /// <summary>창 window를 최소 크기의 비율 그대로 너비 width에 맞췄을 때의 높이를 반환한다.</summary>
        private static float HeightAt(DesktopResizer window, float width) => window.MinimumSize.y / window.MinimumSize.x * width;

        /// <summary>창 window를 칸 cell에 맞춘다. 칸이 창의 최소 크기보다 작으면 창의 배율을 줄인다.</summary>
        private static void FitWindow(DesktopResizer window, Rect cell)
        {
            Vector2 minimum = window.MinimumSize;
            window.FitCell(cell, Mathf.Min(1f, cell.width / minimum.x, cell.height / minimum.y));
        }
    }
}
