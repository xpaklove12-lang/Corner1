using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 주요 기억으로 분류된 문장을 모아, 상대에게 던질 수 있는 질문으로 바꿔 보여 주는 칸.
    /// 미리 둔 줄들을 위에서부터 채우며, 새 줄은 기억 문장을 잠깐 보인 뒤 글자가 뒤섞이며 질문으로 바뀐다.
    /// 질문이 된 줄은 누를 수 있고, 이미 던진 질문은 흐리게 남는다.
    /// </summary>
    public class KeyMemoryPanel : MonoBehaviour
    {
        /// <summary>
        /// 줄 하나의 상태.
        /// </summary>
        private class Entry
        {
            public KeyMemory Source;
            public string Memory;
            public string Question;
            public string Glyphs;
            public float Age;
            public bool Done;
            public bool Asked;
        }

        [Header("연결")]
        [Tooltip("모은 질문을 위에서부터 채우는 줄들")]
        [SerializeField] private TMP_Text[] _entries;

        [Header("질문으로 바뀜")]
        [Tooltip("새 줄이 처음 보이는 색")]
        [SerializeField] private Color _flashColor = new Color(1f, 0.86f, 0.2f, 1f);
        [Tooltip("기억 문장을 그대로 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdTime = 0.6f;
        [Tooltip("글자가 뒤섞이며 질문으로 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _morphTime = 1f;
        [Tooltip("뒤섞이는 글자가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _scrambleStep = 0.05f;
        [Tooltip("질문이 된 뒤 제 색으로 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _settleTime = 0.8f;

        [Header("누르기")]
        [Tooltip("누를 수 있는 질문 위에 마우스를 올렸을 때의 색")]
        [SerializeField] private Color _hoverColor = new Color(1f, 0.86f, 0.2f, 1f);
        [Tooltip("이미 던진 질문의 색")]
        [SerializeField] private Color _askedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        private Color[] _baseColors;
        private Entry[] _states;
        private int _count;
        private Canvas _rootCanvas;

        /// <summary>다음 질문이 들어갈 줄. 줄이 다 찼으면 마지막 줄</summary>
        public TMP_Text NextEntry => _entries[Mathf.Min(_count, _entries.Length - 1)];
        /// <summary>질문을 누를 수 있는지. 대화 중에는 끈다</summary>
        public bool Interactable { get; set; } = true;

        void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            _baseColors = new Color[_entries.Length];
            _states = new Entry[_entries.Length];
            for (int i = 0; i < _entries.Length; i++)
            {
                _baseColors[i] = _entries[i].color;
                _entries[i].gameObject.SetActive(false);
            }
        }

        void Update()
        {
            for (int i = 0; i < _count; i++)
            {
                if (!_states[i].Done) Animate(i, Time.deltaTime);
            }
            UpdateHover();
        }

        /// <summary>
        /// 다음 줄에 기억 문장을 적고, 질문으로 바뀌기 시작하게 한다.
        /// memory(모은 주요 기억)를 사용하며, 다음 줄의 글과 색, 보임, _count를 바꾼다.
        /// 줄이 다 찼으면 아무것도 하지 않는다.
        /// </summary>
        public void Add(KeyMemory memory)
        {
            if (_count >= _entries.Length) return;

            string memoryText = Strings.Scene(memory.Memory);
            string question = Strings.Scene(memory.Question);
            _states[_count] = new Entry
            {
                Source = memory,
                Memory = memoryText,
                Question = question,
                Glyphs = (memoryText + question).Replace(" ", ""),
            };
            TMP_Text entry = _entries[_count];
            entry.text = memoryText;
            entry.color = _flashColor;
            entry.gameObject.SetActive(true);
            _count++;
        }

        /// <summary>
        /// 화면의 screen 자리에 누를 수 있는 질문 줄이 있는지 찾는다.
        /// screen과 캔버스 카메라, 줄마다의 글 범위를 사용하며, 찾으면 참과 그 줄 번호를 반환한다.
        /// 아직 바뀌는 중이거나 이미 던진 질문은 고르지 않는다.
        /// </summary>
        public bool TryPick(Vector2 screen, out int index)
        {
            Camera uiCamera = _rootCanvas.worldCamera;
            for (int i = 0; i < _count; i++)
            {
                if (!_states[i].Done || _states[i].Asked) continue;

                TMP_Text entry = _entries[i];
                RectTransformUtility.ScreenPointToLocalPointInRectangle(entry.rectTransform, screen, uiCamera, out Vector2 local);
                Bounds bounds = entry.textBounds;
                if (local.x < bounds.min.x || local.x > bounds.max.x || local.y < bounds.min.y || local.y > bounds.max.y) continue;

                index = i;
                return true;
            }
            index = -1;
            return false;
        }

        /// <summary>
        /// 줄 하나의 주요 기억을 돌려준다.
        /// index를 사용하며, 그 줄의 주요 기억을 반환한다.
        /// </summary>
        public KeyMemory Get(int index)
        {
            return _states[index].Source;
        }

        /// <summary>
        /// 줄 하나를 이미 던진 질문으로 표시한다.
        /// index와 _askedColor를 사용하며, 그 줄의 상태와 색을 바꾼다.
        /// </summary>
        public void MarkAsked(int index)
        {
            _states[index].Asked = true;
            _entries[index].color = _askedColor;
        }

        /// <summary>
        /// 마우스가 올라간 누를 수 있는 질문 줄만 강조색으로 바꾼다.
        /// 마우스 자리, Interactable, 줄 상태를 사용하며, 질문이 된 줄들의 색을 바꾼다.
        /// </summary>
        private void UpdateHover()
        {
            int hovered = -1;
            Mouse mouse = Mouse.current;
            if (Interactable && mouse != null) TryPick(mouse.position.ReadValue(), out hovered);

            for (int i = 0; i < _count; i++)
            {
                Entry state = _states[i];
                if (!state.Done || state.Asked) continue;
                _entries[i].color = i == hovered ? _hoverColor : _baseColors[i];
            }
        }

        /// <summary>
        /// 줄 하나를 기억 문장, 뒤섞임, 질문 순서로 바꾸고 색을 되돌린다.
        /// index와 dt, 바뀜 시간 값들을 사용하며, 그 줄의 글과 색, 상태를 바꾼다.
        /// </summary>
        private void Animate(int index, float dt)
        {
            Entry state = _states[index];
            TMP_Text entry = _entries[index];
            state.Age += dt;

            float morphAge = state.Age - _holdTime;
            if (morphAge < 0f) return;

            if (morphAge < _morphTime)
            {
                entry.text = Scramble(state, morphAge / _morphTime);
                return;
            }

            float settle = Mathf.Clamp01((morphAge - _morphTime) / _settleTime);
            entry.text = state.Question;
            entry.color = Color.Lerp(_flashColor, _baseColors[index], settle);
            state.Done = settle >= 1f;
        }

        /// <summary>
        /// 질문 앞쪽부터 글자를 확정하고 나머지는 뒤섞인 글자로 채운 글을 만든다.
        /// state(기억 문장, 질문, 뒤섞을 글자)와 t(0 ~ 1 진행), _scrambleStep을 사용하며, 지금 보일 글을 반환한다.
        /// </summary>
        private string Scramble(Entry state, float t)
        {
            // 글 길이는 기억 문장 길이에서 질문 길이로 옮겨 간다.
            int length = Mathf.RoundToInt(Mathf.Lerp(state.Memory.Length, state.Question.Length, t));
            int settled = Mathf.FloorToInt(t * state.Question.Length);
            int seed = Mathf.FloorToInt(state.Age / _scrambleStep);

            var chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                if (i < settled && i < state.Question.Length) { chars[i] = state.Question[i]; continue; }

                char source = i < state.Question.Length ? state.Question[i] : ' ';
                if (source == ' ' || state.Glyphs.Length == 0) { chars[i] = ' '; continue; }

                // 같은 간격 동안은 같은 글자를 보여 깜빡임을 줄인다.
                int pick = Mathf.Abs((seed * 31 + i * 17) % state.Glyphs.Length);
                chars[i] = state.Glyphs[pick];
            }
            return new string(chars);
        }
    }
}
