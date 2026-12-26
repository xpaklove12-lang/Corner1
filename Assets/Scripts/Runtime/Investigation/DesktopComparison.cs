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
        private readonly List<(DesktopWindow window, DesktopResizer resizer)> _windows = new();
        private bool _comparing;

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
    }
}
