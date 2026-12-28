using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사 단말에서 보이는 창을 나란히 놓고 비교를 마치면 원래 자리로 돌린다.</summary>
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
        private readonly List<(DesktopWindow window, DesktopResizer resizer)> _windows = new();
        private bool _comparing;

        internal Button Button => _button;
        internal int MostWindows => _mostWindows;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshLabel;
            RefreshLabel();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshLabel;
        }

        /// <summary>현재 언어와 비교 상태에 맞는 다음 동작을 작업 표시줄 단추에 적는다.</summary>
        private void RefreshLabel() => _label.text = (_comparing ? _restoreLabel : _compareLabel).GetLocalizedString();

        /// <summary>단말의 전체 창 windows에서 크기 조절기를 찾아 창 전환과 무관한 배치 순서로 저장한다.</summary>
        internal void Bind(IEnumerable<DesktopWindow> windows)
        {
            foreach (DesktopWindow window in windows)
                _windows.Add((window, window.GetComponentInChildren<DesktopResizer>(true)));
        }

        /// <summary>보이는 창 수 count와 열기 또는 복원 여부 opened에 따라 비교를 시작하거나 종료하고 비교 중에는 창을 다시 배치한다.</summary>
        internal void WindowCountChanged(int count, bool opened)
        {
            if (!_comparing)
            {
                if (_autoCompare && opened && count >= 2) Toggle();
                return;
            }

            if (_autoCompare && count < 2) Toggle();
            else Arrange();
        }

        /// <summary>비교를 시작하면 숨은 창까지 현재 자리와 배율을 기억하고 보이는 창을 정리한다. 종료하면 모든 창을 복원한다.</summary>
        internal void Toggle()
        {
            _comparing = !_comparing;
            if (_comparing)
            {
                foreach (var entry in _windows)
                    entry.resizer.RememberFrame();
                Arrange();
            }
            else
            {
                Restore();
            }
            RefreshLabel();
        }

        /// <summary>각 창이 기억한 위치와 크기, 배율을 사용해 비교 전 배치를 복원한다.</summary>
        private void Restore()
        {
            foreach (var entry in _windows)
                entry.resizer.RestoreFrame();
        }

        /// <summary>아이콘과 작업 표시줄을 제외한 영역에 보이는 창을 배치하고 최소 크기가 들어가지 않으면 창만 같은 비율로 줄인다.</summary>
        private void Arrange()
        {
            DesktopResizer[] visible = _windows.Where(entry => entry.window.IsShown).Select(entry => entry.resizer).ToArray();
            if (visible.Length < 2)
            {
                Restore();
                return;
            }

            // 세 창은 왼쪽 둘과 오른쪽 하나로 놓는다.
            if (visible.Length == 3)
            {
                ArrangeThree(visible);
                return;
            }

            // 가로가 긴 창이 많아 다섯 개와 여섯 개는 두 열로 읽는 편이 본문이 크게 보인다.
            int columns = Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(visible.Length)));
            int rows = (visible.Length + columns - 1) / columns;
            float[] widths = new float[columns];
            float[] heights = new float[rows];
            for (int i = 0; i < visible.Length; i++)
            {
                Vector2 minimum = visible[i].MinimumSize;
                widths[i % columns] = Mathf.Max(widths[i % columns], minimum.x);
                heights[i / columns] = Mathf.Max(heights[i / columns], minimum.y);
            }

            Rect area = _workspace.Area;
            Vector2 available = new Vector2(area.width - _iconWidth - _gap * columns,
                area.height - _taskbar.rect.height - _gap * (rows + 1));
            Vector2 required = new Vector2(widths.Sum(), heights.Sum());
            float scale = Mathf.Min(1f, available.x / required.x, available.y / required.y);
            Vector2 extra = available - required * scale;
            float top = area.yMax - _gap;
            if (rows == 1)
            {
                float preferred = visible.Max(window => window.OriginalHeight) * scale;
                float height = Mathf.Clamp(preferred, heights[0] * scale, available.y);
                extra.y = height - heights[0] * scale;
                top -= (available.y - height) * .5f;
            }
            for (int row = 0; row < rows; row++)
            {
                float left = area.xMin + _iconWidth;
                float height = heights[row] * scale + extra.y / rows;
                int count = Mathf.Min(columns, visible.Length - row * columns);
                for (int column = 0; column < count; column++)
                {
                    int index = row * columns + column;
                    float width = widths[column] * scale + extra.x / columns;
                    if (count == 1) left += (area.xMax - _gap - left - width) * .5f;
                    visible[index].FitCell(new Rect(left, top - height, width, height), scale);
                    left += width + _gap;
                }
                top -= height + _gap;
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
            float width = (free.width - _gap) * _leftShare;
            // 왼쪽 두 창의 높이는 저마다의 비율로 나누고, 남는 높이는 글을 더 보여 줄 수 있는 아래 창에 준다.
            float upper = HeightAt(left[0], width);
            float spare = free.height - _gap - upper - HeightAt(left[1], width);
            if (left[0].ForReading == left[1].ForReading) upper += spare * 0.5f;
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
