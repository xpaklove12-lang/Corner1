using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 주운 단서 글을 화면 가장자리에 띄워 천천히 떠다니게 한다. 글 칸은 씬에 미리 만들어 둔 Text이고, 칸마다 씬에 놓인 자리 둘레를 떠다닌다.
    /// 그 단서로 만든 말을 고르면 그 글을 연하고 투명하게 바꿔, 어느 정보를 썼고 무엇이 남았는지 보이게 한다.
    /// </summary>
    public class ClueDrift : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("미로가 그려지는 눈 화면. 단서 글이 주운 칸 자리에서 나타나도록 위치를 계산하는 데 쓴다")]
        [SerializeField] private RectTransform _eyeView;
        [Tooltip("단서 글 칸. 주운 순서대로 하나씩 쓰고, 씬에 놓인 자리가 떠다닐 자리다")]
        [SerializeField] private Text[] _slots = new Text[0];

        [Header("색")]
        [Tooltip("아직 쓰지 않은 단서 글 색")]
        [SerializeField] private Color _color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
        [Tooltip("그 단서로 만든 말을 고른 뒤의 글 색. 연하고 투명하게 둔다")]
        [SerializeField] private Color _usedColor = new Color(0.6f, 0.6f, 0.6f, 0.3f);
        [Tooltip("글 색이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _colorSeconds = 0.6f;

        [Header("글")]
        [Tooltip("단서 글의 둘째 줄부터(내용 줄)의 글자 크기. 첫 줄(제목)은 글 칸의 글자 크기를 쓴다")]
        [SerializeField, Min(1)] private int _detailSize = 20;

        [Header("움직임")]
        [Tooltip("주운 칸 자리에서 떠다닐 자리까지 흘러가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 1.5f;
        [Tooltip("떠다닐 자리 둘레를 흔들리는 폭(픽셀)")]
        [SerializeField, Min(0f)] private float _driftAmplitude = 6f;
        [Tooltip("한 번 흔들리는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _driftSeconds = 6f;

        // 칸마다 씬에 놓인 자리, 맡은 단서, 나타나기 시작한 시각, 나타난 자리, 흐려졌는지, 색이 바뀌기 시작한 시각
        private Vector2[] _homes;
        private string[] _flags;
        private float[] _shownAt;
        private Vector2[] _from;
        private bool[] _used;
        private float[] _usedAt;

        void Awake()
        {
            int n = _slots.Length;
            _homes = new Vector2[n];
            _flags = new string[n];
            _shownAt = new float[n];
            _from = new Vector2[n];
            _used = new bool[n];
            _usedAt = new float[n];
            for (int i = 0; i < n; i++)
            {
                _homes[i] = _slots[i].rectTransform.anchoredPosition;
                // 단서를 줍기 전에는 글 칸이 보이지 않는다.
                _slots[i].enabled = false;
            }
        }

        void Update()
        {
            float now = Time.time;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_flags[i] == null) continue;
                float k = Mathf.SmoothStep(0f, 1f, (now - _shownAt[i]) / _appearSeconds);
                // 칸마다 흔들리는 박자를 어긋나게 해 함께 움직이지 않게 한다.
                float phase = i * 1.7f;
                float w = (now / _driftSeconds) * Mathf.PI * 2f + phase;
                Vector2 drift = new Vector2(Mathf.Sin(w), Mathf.Cos(w * 0.7f)) * _driftAmplitude;
                _slots[i].rectTransform.anchoredPosition = Vector2.Lerp(_from[i], _homes[i] + drift, k);

                Color target = _used[i] ? Color.Lerp(_color, _usedColor, Mathf.Clamp01((now - _usedAt[i]) / _colorSeconds)) : _color;
                target.a *= k;
                _slots[i].color = target;
            }
        }

        /// <summary>
        /// 단서 글을 빈 칸 하나에 넣고, 눈 화면의 주운 자리에서 그 칸의 떠다닐 자리로 흘러가게 한다. 이미 띄운 단서거나 빈 칸이 없으면 아무것도 하지 않는다.
        /// flag(단서 이름), text(보일 글), viewport(미로 카메라 기준 주운 자리, 0~1)를 사용하며, 글 칸의 글, 표시 상태, 맡은 단서와 시작 위치를 바꾼다.
        /// </summary>
        public void Show(string flag, string text, Vector2 viewport)
        {
            if (string.IsNullOrEmpty(flag) || Array.IndexOf(_flags, flag) >= 0) return;
            int slot = Array.IndexOf(_flags, null);
            if (slot < 0) return;
            _flags[slot] = flag;
            _shownAt[slot] = Time.time;
            _used[slot] = false;
            _from[slot] = ViewportToSlot(_slots[slot].rectTransform, viewport);
            _slots[slot].text = Format(text);
            _slots[slot].color = new Color(_color.r, _color.g, _color.b, 0f);
            _slots[slot].enabled = true;
        }

        /// <summary>
        /// 고른 말의 바탕 단서 글을 연하고 투명하게 바꾼다. 띄우지 않은 단서는 넘어간다.
        /// flags(고른 말의 조건 단서들)를 사용하며, 그 칸의 흐려짐 상태와 시각을 바꾼다.
        /// </summary>
        public void MarkUsed(IEnumerable<string> flags)
        {
            foreach (string flag in flags)
            {
                int slot = Array.IndexOf(_flags, flag);
                if (slot < 0 || _used[slot]) continue;
                _used[slot] = true;
                _usedAt[slot] = Time.time;
            }
        }

        /// <summary>
        /// 단서 글의 첫 줄은 제목으로 두고, 둘째 줄부터는 _detailSize 크기로 작게 보이게 서식을 붙인다.
        /// text와 _detailSize를 사용하며, 서식을 붙인 글을 반환한다.
        /// </summary>
        private string Format(string text)
        {
            int br = text.IndexOf('\n');
            if (br < 0) return text;
            return text.Substring(0, br) + "\n<size=" + _detailSize + ">" + text.Substring(br + 1) + "</size>";
        }

        /// <summary>
        /// 눈 화면 위의 비율 위치를 글 칸 부모 기준 anchoredPosition으로 바꾼다.
        /// slot(글 칸), viewport(0~1), _eyeView의 크기와 위치를 사용하며, 글 칸의 anchoredPosition 값을 반환한다.
        /// </summary>
        private Vector2 ViewportToSlot(RectTransform slot, Vector2 viewport)
        {
            Rect r = _eyeView.rect;
            Vector3 world = _eyeView.TransformPoint(new Vector3(r.x + r.width * viewport.x, r.y + r.height * viewport.y, 0f));
            RectTransform parent = (RectTransform)slot.parent;
            Vector2 local = parent.InverseTransformPoint(world);
            // anchoredPosition은 앵커 기준이므로 부모 안에서의 앵커 자리를 뺀다.
            Vector2 anchor = Vector2.Lerp(slot.anchorMin, slot.anchorMax, 0.5f);
            Vector2 anchorPos = parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
            return local - anchorPos;
        }
    }
}
