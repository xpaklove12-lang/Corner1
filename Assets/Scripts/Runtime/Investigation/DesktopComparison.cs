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
        [SerializeField, Min(0f)] private float _iconWidth = 100f;
        [SerializeField, Min(0f)] private float _gap = 10f;
        private readonly List<(DesktopWindow window, DesktopResizer resizer)> _windows = new();
        private readonly Dictionary<DesktopResizer, Rect> _originals = new();
        private bool _comparing;
        private float _workHeightRatio;

        internal Button Button => _button;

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

        /// <summary>비교를 시작하면 숨은 창까지 현재 자리를 기억하고 보이는 창을 정리한다. 종료하면 작업 영역과 모든 창을 복원한다.</summary>
        internal void Toggle()
        {
            _comparing = !_comparing;
            if (_comparing)
            {
                _workHeightRatio = 1f - _taskbar.rect.height / ((RectTransform)_taskbar.parent).rect.height;
                foreach (var entry in _windows)
                    _originals[entry.resizer] = entry.resizer.Frame;
                Arrange();
            }
            else
            {
                Restore();
                _originals.Clear();
            }
            RefreshLabel();
        }

        /// <summary>저장한 창별 영역과 기본 바탕 화면 크기를 사용해 비교를 시작하기 전의 배치를 복원한다.</summary>
        private void Restore()
        {
            _workspace.FitComparison(Vector2.zero);
            foreach (var entry in _originals)
                entry.Key.Place(entry.Value);
        }

        /// <summary>비교 중 보이는 창의 최소 크기로 열 너비와 행 높이를 정하고 남는 공간을 고르게 나눠 각 칸에 창을 놓는다.</summary>
        internal void Arrange()
        {
            if (!_comparing) return;
            DesktopResizer[] visible = _windows.Where(entry => entry.window.IsShown).Select(entry => entry.resizer).ToArray();
            if (visible.Length < 2)
            {
                Restore();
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

            // 작업 영역이 넓어져도 모니터 아래쪽의 작업 표시줄 배경은 같은 비율로 남긴다.
            float heightNeeded = heights.Sum() + _gap * (rows + 1);
            Vector2 required = new Vector2(_iconWidth + widths.Sum() + _gap * columns,
                heightNeeded / _workHeightRatio);
            Rect area = _workspace.FitComparison(required);
            Vector2 extra = new Vector2(area.width - required.x, area.height * _workHeightRatio - heightNeeded);
            float top = area.yMax - _gap;
            if (rows == 1)
            {
                float available = heights[0] + extra.y;
                float preferred = visible.Max(window => _originals[window].height);
                extra.y = Mathf.Clamp(preferred - heights[0], 0f, extra.y);
                top -= (available - heights[0] - extra.y) * .5f;
            }
            for (int row = 0; row < rows; row++)
            {
                float left = area.xMin + _iconWidth;
                float height = heights[row] + extra.y / rows;
                int count = Mathf.Min(columns, visible.Length - row * columns);
                for (int column = 0; column < count; column++)
                {
                    int index = row * columns + column;
                    float width = widths[column] + extra.x / columns;
                    if (count == 1) left += (area.xMax - _gap - left - width) * .5f;
                    visible[index].FitCell(new Rect(left, top - height, width, height));
                    left += width + _gap;
                }
                top -= height + _gap;
            }
        }
    }
}
