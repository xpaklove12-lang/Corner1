using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사 단말에서 보이는 창을 나란히 놓고 비교를 마치면 원래 자리로 돌린다. 사용자가 크기를 바꾼 창은 그대로 두고 나머지를 남은 자리에 놓는다.</summary>
    public sealed class DesktopComparison : MonoBehaviour
    {
        [Header("작업 표시줄")]
        [SerializeField] private DesktopWorkspace _workspace;
        [SerializeField] private RectTransform _taskbar;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private LocalizedString _compareLabel;
        [SerializeField] private LocalizedString _restoreLabel;

        [Header("비교 영역")]
        [Tooltip("창을 열거나 복원해서 두 개 이상 보이면 자동으로 나란히 놓는다")]
        [SerializeField] private bool _autoCompare;
        [SerializeField, Min(0f)] private float _iconWidth = 100f;
        [SerializeField, Min(0f)] private float _gap = 10f;
        [Tooltip("창 세 개를 놓을 때 왼쪽 위아래 두 창이 차지하는 너비의 비율")]
        [SerializeField, Range(0.3f, 0.7f)] private float _leftShare = 0.545f;
        [Tooltip("함께 보이는 창의 수. 넘으면 가장 오래 앞에 오지 않은 창이 작업 표시줄로 내려간다")]
        [SerializeField, Min(2)] private int _mostWindows = 4;
        [Tooltip("사용자가 크기를 바꾼 창 옆에 나머지 창을 놓을 때 줄어들 수 있는 배율. 자리가 더 좁으면 이 배율을 지키고 바꾼 창 위로 겹친다")]
        [SerializeField, Range(0.3f, 1f)] private float _leastScale = 0.6f;
        [Tooltip("가장 크게 놓을 수 있는 배율의 이 비율까지는 비슷하게 읽히는 것으로 보고, 그 가운데 바꾼 창을 가장 덜 덮는 자리를 고른다")]
        [SerializeField, Range(0.5f, 1f)] private float _similarScale = 0.9f;
        private readonly List<(DesktopWindow window, DesktopResizer resizer)> _windows = new();
        private bool _comparing;
        private Vector2 _desktopSize;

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

        /// <summary>현재 언어와 비교 상태에 맞는 다음 동작을 작업 표시줄 단추에 적는다.</summary>
        private void RefreshLabel() => _label.text = (_comparing ? _restoreLabel : _compareLabel).GetLocalizedString();

        /// <summary>단말의 전체 창 windows에서 크기 조절기를 찾아 창 전환과 무관한 배치 순서로 저장하고, 사용자가 바꿔 둔 크기를 불러온다.</summary>
        internal void Bind(IEnumerable<DesktopWindow> windows)
        {
            foreach (DesktopWindow window in windows)
            {
                DesktopResizer resizer = window.GetComponentInChildren<DesktopResizer>(true);
                resizer.LoadFrame();
                _windows.Add((window, resizer));
            }
        }

        /// <summary>보이는 창 수 count와 열기 또는 복원 여부 opened에 따라 비교를 시작하거나 종료하고 비교 중에는 창을 다시 배치한다.</summary>
        internal void WindowCountChanged(int count, bool opened)
        {
            if (!_comparing && _autoCompare && opened && count >= 2) Begin();
            else if (_comparing && _autoCompare && count < 2) Finish();
            else Refit();
        }

        /// <summary>단추나 단축키를 누르면 비교를 시작하거나 끝낸다. 직접 시작하면 사용자가 크기를 바꾼 창까지 모두 나란히 놓는다. 입력값은 없으며 창의 배치를 바꾼다.</summary>
        internal void Toggle()
        {
            if (_comparing)
            {
                Finish();
                return;
            }
            foreach (DesktopResizer window in Visible()) window.Release(true);
            Begin();
        }

        /// <summary>숨은 창까지 현재 자리와 배율을 기억하고 보이는 창을 나란히 놓는다. 입력값은 없으며 비교 상태와 창의 배치를 바꾼다.</summary>
        private void Begin()
        {
            _comparing = true;
            foreach (var entry in _windows)
                entry.resizer.RememberFrame();
            Arrange();
            RefreshLabel();
        }

        /// <summary>비교를 끝내고 모든 창을 비교 전 자리나 사용자가 바꾼 크기로 돌린다. 입력값은 없으며 비교 상태와 창의 배치를 바꾼다.</summary>
        private void Finish()
        {
            _comparing = false;
            Restore();
            RefreshLabel();
        }

        /// <summary>바탕 화면의 크기가 앞서 맞춘 때와 달라졌을 때만 보이는 창을 다시 맞춘다. 입력값은 없으며 창의 배치를 바꾼다.</summary>
        private void FollowDesktop()
        {
            // 책상에 다녀오기만 했을 때 옮겨 둔 창이 다시 정렬되지 않게 한다.
            if (_workspace.Area.size == _desktopSize) return;
            _desktopSize = _workspace.Area.size;
            Refit();
        }

        /// <summary>창의 수나 바탕 화면 크기가 바뀌면 비교 중에는 다시 나란히 놓고, 아니면 사용자가 크기를 바꾼 창만 작업 영역 안에 다시 놓는다. 입력값은 없다.</summary>
        private void Refit()
        {
            if (_comparing)
            {
                Arrange();
                return;
            }
            foreach (DesktopResizer window in Visible())
                if (window.Kept) window.RestoreFrame();
        }

        /// <summary>지금 화면에 보이는 창의 크기 조절기를 배치 순서대로 반환한다. 입력값은 없다.</summary>
        private DesktopResizer[] Visible() => _windows.Where(entry => entry.window.IsShown).Select(entry => entry.resizer).ToArray();

        /// <summary>모두 나란히 놓으려고 잠시 쓰지 않던 크기까지 되살려, 각 창이 기억한 위치와 크기, 배율로 되돌린다.</summary>
        private void Restore()
        {
            foreach (var entry in _windows)
            {
                entry.resizer.Release(false);
                entry.resizer.RestoreFrame();
            }
        }

        /// <summary>아이콘과 작업 표시줄을 제외한 영역에 보이는 창을 배치한다. 사용자가 크기를 바꾼 창은 그 영역에 두고 나머지를 남은 자리에 놓는다.</summary>
        private void Arrange()
        {
            DesktopResizer[] visible = Visible();
            if (visible.Length < 2)
            {
                Restore();
                return;
            }

            DesktopResizer[] kept = visible.Where(window => window.Kept).ToArray();
            DesktopResizer[] others = visible.Where(window => !window.Kept).ToArray();
            foreach (DesktopResizer window in kept) window.RestoreFrame();
            if (others.Length == 0) return;

            Rect area = _workspace.Area;
            Rect free = Rect.MinMaxRect(area.xMin + _iconWidth, area.yMin + _taskbar.rect.height + _gap, area.xMax - _gap, area.yMax - _gap);
            // 가로가 긴 창이 많아 다섯 개와 여섯 개는 두 열로 읽는 편이 본문이 크게 보인다.
            int columns = Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(others.Length)));
            if (kept.Length > 0) free = Beside(kept, others, free, out columns);
            // 두 열로 놓을 세 창은 왼쪽 둘과 오른쪽 하나로 놓는다.
            if (others.Length == 3 && columns == 2) ArrangeThree(others, free);
            else ArrangeGrid(others, free, columns);
        }

        /// <summary>
        /// 전체 영역 free에서 크기를 바꾼 창 kept를 피해 나머지 창 others를 가장 크게 놓을 수 있는 자리와 열의 수를 찾는다.
        /// 그 자리가 정한 배율로도 좁으면 필요한 만큼만 바꾼 창 쪽으로 넓힌다. 놓을 영역을 반환하고 columns에 열의 수를 넣는다.
        /// </summary>
        private Rect Beside(DesktopResizer[] kept, DesktopResizer[] others, Rect free, out int columns)
        {
            Rect[] taken = kept.Select(window => window.Area)
                .Select(area => Rect.MinMaxRect(area.xMin - _gap, area.yMin - _gap, area.xMax + _gap, area.yMax + _gap)).ToArray();
            float[] xs = taken.SelectMany(area => new[] { area.xMin, area.xMax }).Where(x => x > free.xMin && x < free.xMax)
                .Append(free.xMin).Append(free.xMax).Distinct().ToArray();
            float[] ys = taken.SelectMany(area => new[] { area.yMin, area.yMax }).Where(y => y > free.yMin && y < free.yMax)
                .Append(free.yMin).Append(free.yMax).Distinct().ToArray();
            // 빈 자리가 하나도 없으면 오른쪽 끝에서부터 넓힌다.
            List<Rect> rooms = new List<Rect> { new Rect(free.xMax, free.center.y, 0f, 0f) };
            foreach (float left in xs)
            foreach (float right in xs)
            foreach (float bottom in ys)
            foreach (float top in ys)
            {
                if (left >= right || bottom >= top) continue;
                Rect room = Rect.MinMaxRect(left, bottom, right, top);
                if (!taken.Any(area => area.Overlaps(room))) rooms.Add(room);
            }
            // 더 넓은 빈 자리의 한구석만 쓰지 않게 다른 자리 안에 드는 자리는 뺀다.
            rooms = rooms.Where(room => !rooms.Any(other => other != room && Holds(other, room))).ToList();

            // 옆이 좁으면 세로로 쌓는 편이 크게 보이므로 자리와 열의 수를 모두 견준다.
            var options = new List<(Rect area, int columns, float scale, float covered)>();
            for (int count = 1; count <= others.Length; count++)
            {
                Vector2 needed = Needed(others, count, out Vector2 gaps);
                foreach (Rect room in rooms)
                {
                    Rect area = Widened(room, needed * _leastScale + gaps, free);
                    float scale = Mathf.Min(1f, (area.width - gaps.x) / needed.x, (area.height - gaps.y) / needed.y);
                    options.Add((area, count, scale, Mathf.Round(taken.Sum(other => Shared(area, other)))));
                }
            }
            float largest = options.Max(option => option.scale);
            var best = options.Where(option => option.scale >= largest * _similarScale).OrderBy(option => option.covered)
                .ThenByDescending(option => option.scale).ThenByDescending(option => option.area.width * option.area.height).First();
            columns = best.columns;
            return best.area;
        }

        /// <summary>빈 자리 room을 가운데는 그대로 둔 채 크기 least까지 넓혀 전체 영역 free 안에 넣은 영역을 반환한다.</summary>
        private static Rect Widened(Rect room, Vector2 least, Rect free)
        {
            Vector2 size = Vector2.Min(free.size, Vector2.Max(room.size, least));
            Vector2 corner = room.center - size * 0.5f;
            return new Rect(Mathf.Clamp(corner.x, free.xMin, free.xMax - size.x), Mathf.Clamp(corner.y, free.yMin, free.yMax - size.y), size.x, size.y);
        }

        /// <summary>영역 outer 안에 영역 inner가 모두 들어가면 true를 반환한다.</summary>
        private static bool Holds(Rect outer, Rect inner) =>
            outer.xMin <= inner.xMin && outer.xMax >= inner.xMax && outer.yMin <= inner.yMin && outer.yMax >= inner.yMax;

        /// <summary>두 영역 one과 two가 겹치는 넓이를 반환한다. 겹치지 않으면 0이다.</summary>
        private static float Shared(Rect one, Rect two) =>
            Mathf.Max(0f, Mathf.Min(one.xMax, two.xMax) - Mathf.Max(one.xMin, two.xMin))
            * Mathf.Max(0f, Mathf.Min(one.yMax, two.yMax) - Mathf.Max(one.yMin, two.yMin));

        /// <summary>창 windows를 columns개 열로 놓을 때 모두 줄이지 않고 들어가는 크기를 반환하고, 창과 함께 줄지 않는 사이 간격의 합을 gaps에 넣는다.</summary>
        private Vector2 Needed(DesktopResizer[] windows, int columns, out Vector2 gaps)
        {
            if (windows.Length == 3 && columns == 2)
            {
                DesktopResizer[] left = LeftSide(windows, out DesktopResizer right);
                float width = Mathf.Max(left.Max(window => window.MinimumSize.x) / _leftShare, right.MinimumSize.x / (1f - _leftShare));
                float narrow = left.Max(window => window.MinimumSize.x);
                float height = left.Sum(window => HeightAt(window, narrow));
                gaps = new Vector2(_gap, _gap);
                return new Vector2(width, Mathf.Max(height, right.MinimumSize.y));
            }
            Vector2 required = Required(windows, columns, out float[] widths, out float[] heights);
            gaps = new Vector2(_gap * (widths.Length - 1), _gap * (heights.Length - 1));
            return required;
        }

        /// <summary>창 windows를 columns개 열로 나눠 칸마다의 최소 너비 widths와 줄마다의 최소 높이 heights를 채우고, 사이 간격을 뺀 합을 반환한다.</summary>
        private static Vector2 Required(DesktopResizer[] windows, int columns, out float[] widths, out float[] heights)
        {
            widths = new float[columns];
            heights = new float[(windows.Length + columns - 1) / columns];
            for (int i = 0; i < windows.Length; i++)
            {
                Vector2 minimum = windows[i].MinimumSize;
                widths[i % columns] = Mathf.Max(widths[i % columns], minimum.x);
                heights[i / columns] = Mathf.Max(heights[i / columns], minimum.y);
            }
            return new Vector2(widths.Sum(), heights.Sum());
        }

        /// <summary>창 visible을 영역 free에 columns개 열로 놓고 최소 크기가 들어가지 않으면 창만 같은 비율로 줄인다.</summary>
        private void ArrangeGrid(DesktopResizer[] visible, Rect free, int columns)
        {
            Vector2 required = Required(visible, columns, out float[] widths, out float[] heights);
            int rows = heights.Length;
            Vector2 available = free.size - new Vector2(_gap * (columns - 1), _gap * (rows - 1));
            float scale = Mathf.Min(1f, available.x / required.x, available.y / required.y);
            Vector2 extra = available - required * scale;
            float top = free.yMax;
            if (rows == 1)
            {
                float preferred = visible.Max(window => window.OriginalHeight) * scale;
                float height = Mathf.Clamp(preferred, heights[0] * scale, available.y);
                extra.y = height - heights[0] * scale;
                top -= (available.y - height) * .5f;
            }
            for (int row = 0; row < rows; row++)
            {
                float left = free.xMin;
                float height = heights[row] * scale + extra.y / rows;
                int count = Mathf.Min(columns, visible.Length - row * columns);
                for (int column = 0; column < count; column++)
                {
                    int index = row * columns + column;
                    float width = widths[column] * scale + extra.x / columns;
                    if (count == 1) left += (free.xMax - left - width) * .5f;
                    visible[index].FitCell(new Rect(left, top - height, width, height), scale);
                    left += width + _gap;
                }
                top -= height + _gap;
            }
        }

        /// <summary>
        /// 창 셋 visible을 영역 free에 놓는다. 글을 읽는 창 하나를 오른쪽에 길게, 나머지 둘을 왼쪽 위아래에 둔다.
        /// 글을 읽는 창이 없으면 배치 순서의 마지막 창을 오른쪽에 놓는다. 세 창의 자리와 배율을 바꾼다.
        /// </summary>
        private void ArrangeThree(DesktopResizer[] visible, Rect free)
        {
            DesktopResizer[] left = LeftSide(visible, out DesktopResizer right);
            float width = (free.width - _gap) * _leftShare;
            // 왼쪽 두 창의 높이는 저마다의 비율로 나누고, 남는 높이는 글을 더 보여 줄 수 있는 아래 창에 준다.
            float upper = HeightAt(left[0], width);
            float both = upper + HeightAt(left[1], width);
            float spare = free.height - _gap - both;
            // 자리가 낮으면 두 창을 같은 비율로 줄여 한쪽 글씨만 작아지지 않게 한다.
            if (spare < 0f) upper *= (free.height - _gap) / both;
            else if (left[0].ForReading == left[1].ForReading) upper += spare * 0.5f;
            FitWindow(left[0], new Rect(free.xMin, free.yMax - upper, width, upper));
            FitWindow(left[1], new Rect(free.xMin, free.yMin, width, free.height - _gap - upper));
            FitWindow(right, new Rect(free.xMin + width + _gap, free.yMin, free.width - width - _gap, free.height));
        }

        /// <summary>창 셋 windows에서 글을 읽는 창 하나를 골라 right에 넣고, 나머지 둘을 왼쪽에 위에서 아래로 놓을 순서로 반환한다.</summary>
        private static DesktopResizer[] LeftSide(DesktopResizer[] windows, out DesktopResizer right)
        {
            DesktopResizer reading = windows.LastOrDefault(window => window.ForReading);
            if (reading == null) reading = windows[^1];
            right = reading;
            // 왼쪽에서도 글을 읽는 창을 아래에 두어 사진이 늘 위에 놓이게 한다.
            return windows.Where(window => window != reading).OrderBy(window => window.ForReading).ToArray();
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
