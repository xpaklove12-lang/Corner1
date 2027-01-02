using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>창 크기와 표시 문구가 바뀌면 다음 화면 갱신 전에 해당 창의 배치를 맞춘다.</summary>
    public abstract class ResponsiveWindowLayout : MonoBehaviour
    {
        [Header("창 배치")]
        [SerializeField] private DesktopResizer _resizer;
        private readonly Dictionary<TMP_Text, string> _shown = new();
        private bool _dirty;
        protected DesktopResizer Resizer => _resizer;
        protected virtual bool FitHeightToContent => true;
        internal virtual float? MinimumHeight => null;

        protected virtual void OnEnable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(TextChanged);
            InvalidateLayout();
        }

        protected virtual void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(TextChanged);
            _shown.Clear();
        }

        protected virtual void OnRectTransformDimensionsChange() => InvalidateLayout();

        /// <summary>changed가 이 창의 글이고 내용이 달라졌을 때만 문구를 기록하고 재배치를 예약한다.</summary>
        private void TextChanged(Object changed)
        {
            if (changed is not TMP_Text label || !label.transform.IsChildOf(transform)) return;
            if (_shown.TryGetValue(label, out string previous) && previous == label.text) return;
            _shown[label] = label.text;
            InvalidateLayout();
        }

        /// <summary>표시 항목이 달라진 창을 한 프레임에 한 번만 다시 배치하도록 표시한다.</summary>
        protected internal void InvalidateLayout() => _dirty = true;

        void LateUpdate()
        {
            if (!_dirty) return;
            _dirty = false;
            RectTransform window = (RectTransform)transform;
            Rect rect = window.rect;
            float desired = Arrange(rect.width, rect.height);
            if (FitHeightToContent && _resizer.FitContentHeight(desired))
            {
                _dirty = false;
                Arrange(window.rect.width, window.rect.height);
            }
        }

        /// <summary>현재 창의 너비 width와 높이 height로 내용을 배치하고 제목 줄을 포함해 필요한 전체 높이를 반환한다.</summary>
        protected abstract float Arrange(float width, float height);

        /// <summary>부모 왼쪽 위 기준 위치 left, top과 크기 width, height로 target을 배치하며 기존 피벗을 유지한다.</summary>
        protected internal static void SetRect(RectTransform target, float left, float top, float width, float height)
        {
            Vector2 size = new Vector2(Mathf.Max(0f, width), Mathf.Max(0f, height));
            Vector2 pivot = target.pivot;
            Vector2 position = new Vector2(left + size.x * pivot.x, -top - size.y * (1f - pivot.y));
            if (target.anchorMin != Vector2.up) target.anchorMin = Vector2.up;
            if (target.anchorMax != Vector2.up) target.anchorMax = Vector2.up;
            if (target.sizeDelta != size) target.sizeDelta = size;
            if (target.anchoredPosition != position) target.anchoredPosition = position;
        }
    }
}
