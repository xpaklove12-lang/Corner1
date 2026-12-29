using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>사진과 조사 글을 창 너비에 맞춰 나란히 놓거나 쌓고 이동과 진행 단추를 본문 밖에 고정한다.</summary>
    public sealed class PhotoWindowLayout : ResponsiveWindowLayout
    {
        [Header("사진 창")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _details;
        [SerializeField] private RectTransform _history;
        [SerializeField] private TMP_Text[] _tabs;
        [SerializeField] private RectTransform _counter;
        [SerializeField, Min(1f)] private float _wideAt;
        [SerializeField, Min(1f)] private float _zoomWidth;
        [SerializeField, Min(1f)] private float _aspect;

        [Header("사진과 조사 글")]
        [SerializeField] private CrtScrollRect _scroll;
        [SerializeField] private RectTransform _mat;
        [SerializeField] private RectTransform _photo;
        [SerializeField] private RectTransform _zoomMark;
        [SerializeField] private RectTransform _enlarged;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _survey;
        private string _lastSurvey;

        [Header("사진 이동과 진행")]
        [SerializeField] private RectTransform _previous;
        [SerializeField] private RectTransform _page;
        [SerializeField] private RectTransform _next;
        [SerializeField] private TMP_Text _map;
        [SerializeField] private RectTransform _advance;
        [SerializeField] private TMP_Text _advanceLabel;
        private (bool details, bool history, bool map, bool advance) _visible;

        [Header("수신 대기")]
        [SerializeField] private RectTransform _waiting;
        [SerializeField] private RectTransform _sheet;
        [SerializeField] private RectTransform _device;
        [SerializeField] private TMP_Text _notice;
        [SerializeField] private TMP_Text _guide;

        void Update()
        {
            if (_enlarged.gameObject.activeInHierarchy)
                ArrangeZoom(Mathf.Max(_zoomWidth, _photo.rect.width * 1.2f), _details.rect.width, _scroll.viewport.rect.height);

            // 지도나 후보 창을 열 때는 글이 같아도 이동 단추가 바뀐다.
            var visible = (_details.gameObject.activeSelf, _history.gameObject.activeSelf,
                _map.gameObject.activeSelf, _advance.gameObject.activeSelf);
            if (_visible == visible) return;
            _visible = visible;
            InvalidateLayout();
        }

        /// <summary>창 너비 width와 높이 height에 맞춰 본문, 대기 안내와 조작을 배치하고 필요한 창 높이를 돌려준다.</summary>
        protected override float Arrange(float width, float height)
        {
            float top = -_content.anchoredPosition.y;
            float inner = width - 16f;
            float bottom = height - top - 8f;
            SetRect(_content, 0f, top, width, height - top);
            bool reading = _details.gameObject.activeSelf;
            float controls = ArrangeControls(inner, bottom, reading);
            float available = Mathf.Max(1f, bottom - controls);
            float needed = reading ? ArrangeReport(inner, available) : ArrangeWaiting(inner, available);
            return top + needed + controls + 8f;
        }

        /// <summary>너비 width와 하단 bottom, 판독 여부 reading으로 진행 단추와 사진 이동 줄을 배치하고 사용 높이를 반환한다.</summary>
        private float ArrangeControls(float width, float bottom, bool reading)
        {
            bool advance = _advance.gameObject.activeSelf;
            bool map = reading && _map.gameObject.activeSelf;
            float navWidth = map ? 344f : 148f;
            float actionWidth = advance ? Mathf.Min(width, Mathf.Max(200f, _advanceLabel.GetPreferredValues(_advanceLabel.text).x + 28f)) : 0f;
            bool stacked = advance && reading && width < navWidth + actionWidth + 8f;
            float actionHeight = advance ? Mathf.Max(44f, TextHeight(_advanceLabel, actionWidth - 16f) + 12f) : 0f;
            if (advance) SetRect(_advance, 8f + width - actionWidth, bottom - actionHeight, actionWidth, actionHeight);
            if (!reading) return advance ? actionHeight + 6f : 0f;

            float navBottom = stacked ? bottom - actionHeight - 4f : bottom;
            float y = navBottom - 44f;
            SetRect(_previous, 0f, y, 40f, 44f);
            SetRect(_page, 40f, y, 68f, 44f);
            SetRect(_next, 108f, y, 40f, 44f);
            if (map) SetRect(_map.rectTransform, 156f, y, 188f, 44f);
            float used = (stacked ? actionHeight + 48f : Mathf.Max(44f, actionHeight)) + 6f;
            if (_history.gameObject.activeSelf) used += ArrangeHistory(width, bottom - used);
            return used;
        }

        /// <summary>폭 width에서 열린 판독 기록에만 탭 너비를 배분하고 bottom 위에 놓은 탭의 총높이를 반환한다.</summary>
        private float ArrangeHistory(float width, float bottom)
        {
            int count = 0;
            foreach (TMP_Text tab in _tabs)
                if (tab.transform.parent.gameObject.activeSelf) count++;
            if (count == 0) return 0f;

            float cell = (width - 64f) / count;
            float height = 37f;
            foreach (TMP_Text tab in _tabs)
                if (tab.transform.parent.gameObject.activeSelf)
                    height = Mathf.Max(height, TextHeight(tab, cell - 6f) + 6f);

            SetRect(_history, 8f, bottom - height, width, height);
            SetRect(_counter, width - 62f, 0f, 62f, height);
            float left = 0f;
            foreach (TMP_Text tab in _tabs)
            {
                RectTransform slot = (RectTransform)tab.transform.parent;
                if (!slot.gameObject.activeSelf) continue;
                SetRect(slot, left, 0f, cell - 2f, height);
                left += cell;
            }
            return height + 4f;
        }

        /// <summary>폭 width와 가용 높이 height에서 사진 비율을 보존하고 본문을 배치해 스크롤 전 필요한 높이를 반환한다.</summary>
        private float ArrangeReport(float width, float height)
        {
            bool wide = width >= _wideAt;
            float photoWidth = wide ? Mathf.Floor(width * 0.52f) : Mathf.Min(width, _wideAt * 0.72f);
            float photoHeight = photoWidth / _aspect;
            float x = (wide ? photoWidth : 0f) + 12f;
            float textWidth = width - x - 12f;
            float y = (wide ? 0f : photoHeight) + 10f;
            y = PlaceText(_title, x, y, textWidth) + 8f;
            y = PlaceText(_survey, x, y, textWidth) + 12f;

            float needed = Mathf.Max(y, photoHeight);
            float paper = Mathf.Max(needed, height);
            SetRect(_details, 8f, 0f, width, _content.rect.height);
            SetRect(_scroll.viewport, 0f, 0f, width, height);
            float offset = _lastSurvey == _survey.text ? _scroll.content.anchoredPosition.y : 0f;
            _lastSurvey = _survey.text;
            SetRect(_scroll.content, 0f, -Mathf.Clamp(offset, 0f, paper - height), width, paper);
            SetRect(_mat, 0f, 0f, wide ? photoWidth : width, wide ? paper : photoHeight);
            SetRect(_photo, wide ? 0f : (width - photoWidth) * 0.5f, wide ? (paper - photoHeight) * 0.5f : 0f, photoWidth, photoHeight);
            SetRect(_zoomMark, photoWidth - 38f, photoHeight - 42f, 32f, 40f);
            return needed;
        }

        /// <summary>사진 영역 width와 height의 중앙에 희망 너비 enlarged의 확대 사진을 놓고 바탕 화면 밖으로 나가지 않게 제한한다.</summary>
        private void ArrangeZoom(float enlarged, float width, float height)
        {
            RectTransform desktop = (RectTransform)transform.parent;
            Vector2 min = _details.InverseTransformPoint(desktop.TransformPoint(desktop.rect.min));
            Vector2 max = _details.InverseTransformPoint(desktop.TransformPoint(desktop.rect.max));
            float w = Mathf.Min(enlarged, Mathf.Min(max.x - min.x, (max.y - min.y) * _aspect));
            float h = w / _aspect;
            float x = Mathf.Clamp(0f, min.x + w * 0.5f, max.x - w * 0.5f);
            float y = Mathf.Clamp((_details.rect.height - height) * 0.5f, min.y + h * 0.5f, max.y - h * 0.5f);
            SetRect(_enlarged, (width - w) * 0.5f + x, (_details.rect.height - h) * 0.5f - y, w, h);
        }

        /// <summary>폭 width에서 대기 안내와 방법 문구가 필요한 높이를 반환하고 height 안에서 두 문구를 가운데 맞춘다.</summary>
        private float ArrangeWaiting(float width, float height)
        {
            SetRect(_waiting, 8f, 0f, width, height);
            SetRect(_sheet, 2f, 2f, width - 4f, height - 4f);
            float textWidth = width - 30f;
            float message = TextHeight(_notice, textWidth);
            float guide = TextHeight(_guide, textWidth);
            float space = Mathf.Max(0f, height - message - guide - 12f);
            float icon = _device.gameObject.activeSelf ? Mathf.Min(64f, Mathf.Max(0f, space - 24f)) : 0f;
            float y = (space + icon) * 0.5f;
            SetRect(_device, (width - icon) * 0.5f, Mathf.Max(0f, y - icon - 8f), icon, icon);
            SetRect(_notice.rectTransform, 15f, y, textWidth, message);
            SetRect(_guide.rectTransform, 15f, y + message + 12f, textWidth, guide);
            return message + guide + (_device.gameObject.activeSelf ? 112f : 64f);
        }

        /// <summary>문구 label을 x, y에서 width에 맞춰 배치하고 다음 줄을 시작할 세로 위치를 반환한다.</summary>
        private static float PlaceText(TMP_Text label, float x, float y, float width)
        {
            float height = TextHeight(label, width);
            SetRect(label.rectTransform, x, y, width, height);
            return y + height;
        }

        /// <summary>문구 label을 지정한 width에서 줄바꿈하는 데 필요한 높이를 픽셀로 올림해 반환한다.</summary>
        private static float TextHeight(TMP_Text label, float width) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y);
    }
}
