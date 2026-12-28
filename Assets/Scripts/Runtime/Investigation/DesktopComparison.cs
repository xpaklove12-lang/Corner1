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
        private (DesktopResizer photo, DesktopResizer map, DesktopResizer candidates) _evidence;
        private DesktopResizer[] _compared = System.Array.Empty<DesktopResizer>();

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
        private void RefreshLabel() => _label.text = (_compared.Length > 0 ? _restoreLabel : _compareLabel).GetLocalizedString();

        /// <summary>단말의 창 windows에서 크기 조절기를 찾고 사진, 지도, 후보 목록을 함께 비교할 때의 순서를 기억한다.</summary>
        internal void Bind(IEnumerable<DesktopWindow> windows, DesktopWindow photo, DesktopWindow map, DesktopWindow candidates)
        {
            foreach (DesktopWindow window in windows)
            {
                DesktopResizer resizer = window.GetComponentInChildren<DesktopResizer>(true);
                _windows.Add((window, resizer));
                if (window == photo) _evidence.photo = resizer;
                else if (window == map) _evidence.map = resizer;
                else if (window == candidates) _evidence.candidates = resizer;
            }
        }

        /// <summary>비교 요청 시 현재 보이는 창만 배치하고 다시 누르면 그때 배치한 창만 원래 자리로 돌린다.</summary>
        internal void Toggle()
        {
            if (_compared.Length > 0)
            {
                foreach (DesktopResizer window in _compared) window.RestoreFrame();
                _compared = System.Array.Empty<DesktopResizer>();
            }
            else
            {
                var visible = _windows.Where(entry => entry.window.IsShown).Select(entry => entry.resizer).ToArray();
                if (visible.Length < 2) return;
                _compared = visible.Where(window => window != _evidence.photo).ToArray();
                foreach (DesktopResizer window in _compared) window.RememberFrame();
                Arrange(_compared, visible.Contains(_evidence.photo));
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

        /// <summary>사진 창을 고정하고 남은 영역에 다른 창을 배치한다. 지도와 후보는 사진 옆에서 위아래로 나눈다.</summary>
        private void Arrange(DesktopResizer[] visible, bool reading)
        {
            Rect area = _workspace.Area;
            area.xMin += _iconWidth;
            area.xMax -= _gap;
            area.yMin += _taskbar.rect.height + _gap;
            area.yMax -= _gap;
            if (reading) area = BesidePhoto(area, _evidence.photo.DesktopFrame);

            bool stack = reading && (visible.Length <= 2 || (visible.Length == 3 && visible.Contains(_evidence.map) && visible.Contains(_evidence.candidates)));
            int columns = stack ? 1 : Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(visible.Length)));
            int rows = (visible.Length + columns - 1) / columns;
            float[] widths = new float[columns];
            float[] heights = new float[rows];
            for (int i = 0; i < visible.Length; i++)
            {
                Vector2 minimum = visible[i].MinimumSize;
                widths[i % columns] = Mathf.Max(widths[i % columns], minimum.x);
                heights[i / columns] = Mathf.Max(heights[i / columns], minimum.y);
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
            for (int row = 0; row < rows; row++)
            {
                float left = area.xMin;
                float height = heights[row] * scale + extra.y / rows;
                int count = Mathf.Min(columns, visible.Length - row * columns);
                for (int column = 0; column < count; column++)
                {
                    int index = row * columns + column;
                    float width = widths[column] * scale + extra.x / columns;
                    if (count == 1) left += (area.xMax - left - width) * .5f;
                    bool alignTop = reading && rows == 1 && visible[index] == _evidence.map;
                    visible[index].FitCell(new Rect(left, top - height, width, height), scale, alignTop);
                    left += width + _gap;
                }
                top -= height + _gap;
            }
        }
    }
}
