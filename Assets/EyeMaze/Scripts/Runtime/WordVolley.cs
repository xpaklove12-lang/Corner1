using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 가장자리 밖에서 날아와 무대를 가로지르는 말. 상처 주는 말은 피하고, 진심의 말은 받는다.
    /// 말은 아스키 게임처럼 창 모양이다. 날아가는 방향으로 눕고, 뒤에 자루, 앞에 큰 창끝이 붙으며 글자는 앞으로 갈수록 커진다.
    /// 말 글자는 씬에 미리 만들어 둔 TextMeshPro 칸들을 재사용하고, 날아오기 전 경고 선은 Play 중에 만든다.
    /// 좌표는 이 오브젝트 기준 로컬이고, 말 칸들도 이 오브젝트 아래에 둔다.
    /// </summary>
    public class WordVolley : MonoBehaviour
    {
        private const int WARN_SORTING_ORDER = 3;
        private const int WORD_SORTING_ORDER = 10;

        private enum WordState { Idle, Waiting, Warning, Flying }

        /// <summary>날아오는 말 하나의 자리, 방향, 종류, 상태.</summary>
        private class Word
        {
            public TextMeshPro Text;
            public LineRenderer Warn;
            public Vector2 Position;
            public Vector2 Direction;
            public float Speed;
            public float Travel;
            public bool Sincere;
            public WordState State;
            public float Timer;
            public float WarnTime;
            public float Angle;
        }

        [Header("연결")]
        [Tooltip("말 글자 칸들. 에디터 메뉴(3D Object > Text - TextMeshPro)로 이 오브젝트 아래에 만들어 둔다. 동시에 날 수 있는 말 수다")]
        [SerializeField] private TextMeshPro[] _slots = new TextMeshPro[0];
        [Tooltip("경고 선에 쓰는 정점 색 재질")]
        [SerializeField] private Material _material;

        [Header("말")]
        [SerializeField] private string[] _hurtWords = { "또야?", "네 탓이야", "시끄러워", "신경 꺼", "됐어", "왜 그래", "몰라" };
        [SerializeField] private string[] _sincereWords = { "고마워", "미안해", "무서웠어", "괜찮아?", "도와줘", "보고 싶어" };
        [SerializeField] private Color _hurtColor = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] private Color _sincereColor = new Color(0.55f, 0.75f, 1f, 1f);
        [Tooltip("말 글자 크기")]
        [SerializeField] private float _fontSize = 5f;
        [Tooltip("닿음 판정에서 말 글자 영역을 줄이는 비율(0~1)")]
        [SerializeField, Range(0.3f, 1f)] private float _hitShrink = 0.8f;

        [Header("창 모양")]
        [Tooltip("말 뒤에 붙는 자루")]
        [SerializeField] private string _shaft = "==";
        [Tooltip("오른쪽, 왼쪽으로 날아갈 때의 창끝")]
        [SerializeField] private string _tipRight = ">";
        [SerializeField] private string _tipLeft = "<";
        [Tooltip("자루 글자 크기(%)")]
        [SerializeField] private int _shaftSize = 70;
        [Tooltip("말 첫 글자와 끝 글자 크기(%). 사이 글자는 그 사이로 커진다")]
        [SerializeField] private int _letterSizeFrom = 80;
        [SerializeField] private int _letterSizeTo = 115;
        [Tooltip("창끝 글자 크기(%)")]
        [SerializeField] private int _tipSize = 150;

        [Header("경고")]
        [SerializeField] private float _warnWidth = 0.03f;
        [SerializeField] private float _warnLength = 0.9f;
        [SerializeField] private float _warnBlinkSpeed = 18f;

        private readonly List<Word> _words = new List<Word>();

        void Awake()
        {
            foreach (TextMeshPro slot in _slots)
            {
                slot.fontSize = _fontSize;
                slot.alignment = TextAlignmentOptions.Center;
                slot.enableWordWrapping = false;
                slot.richText = true;
                slot.sortingOrder = WORD_SORTING_ORDER;
                slot.gameObject.SetActive(false);
                _words.Add(new Word { Text = slot, Warn = CreateWarnLine() });
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * _warnBlinkSpeed);
            foreach (Word word in _words)
            {
                if (word.State == WordState.Idle) continue;
                Advance(word, dt);
                Draw(word, blink);
            }
        }

        /// <summary>
        /// 말 하나를 건다. delay 뒤 warnTime 동안 경고하고, start에서 direction으로 speed로 날아가 travel 거리를 가면 거둔다.
        /// start(로컬), direction, speed, travel, warnTime, delay, sincere(진심의 말인지)를 사용하며,
        /// 쉬고 있는 말 칸 하나에 무작위 말을 넣는다. 빈 칸이 없으면 걸지 않는다.
        /// </summary>
        public void Launch(Vector2 start, Vector2 direction, float speed, float travel, float warnTime, float delay, bool sincere)
        {
            Word word = _words.Find(w => w.State == WordState.Idle);
            if (word == null) return;
            word.Position = start;
            word.Direction = direction.normalized;
            word.Speed = speed;
            word.Travel = travel;
            word.Sincere = sincere;
            word.WarnTime = warnTime;
            word.State = WordState.Waiting;
            word.Timer = delay;
            string[] list = sincere ? _sincereWords : _hurtWords;
            // 왼쪽으로 가는 말은 글자가 뒤집히지 않게 반대로 돌리고 창끝을 왼쪽에 둔다.
            bool leftward = word.Direction.x < 0f;
            float angle = Mathf.Atan2(word.Direction.y, word.Direction.x) * Mathf.Rad2Deg;
            word.Angle = leftward ? angle + 180f : angle;
            word.Text.text = SpearText(list[Random.Range(0, list.Length)], leftward);
            word.Text.color = sincere ? _sincereColor : _hurtColor;
        }

        /// <summary>
        /// 날고 있는 말 중 position에서 radius 안에 닿은 것을 찾는다. 진심의 말은 받은 것으로 보고 거둔다.
        /// position(로컬)과 radius를 사용하며, 상처 주는 말에 닿았으면 hurt, 받은 진심의 말 수를 caught로 돌려준다.
        /// </summary>
        public void Touch(Vector2 position, float radius, out bool hurt, out int caught)
        {
            hurt = false;
            caught = 0;
            foreach (Word word in _words)
            {
                if (word.State != WordState.Flying || !Overlaps(word, position, radius)) continue;
                if (word.Sincere)
                {
                    caught++;
                    Hide(word);
                }
                else
                {
                    hurt = true;
                }
            }
        }

        /// <summary>
        /// 모든 말을 거두고 숨긴다.
        /// 입력값은 없으며, 모든 말의 상태와 표시를 바꾼다.
        /// </summary>
        public void ClearAll()
        {
            foreach (Word word in _words) Hide(word);
        }

        /// <summary>
        /// 말 하나의 시간을 흘려 기다림, 경고, 날기 순서로 넘기고, 날 때는 앞으로 옮기다 다 가면 거둔다.
        /// word와 dt를 사용하며, 말의 상태, 시간, 자리를 바꾼다.
        /// </summary>
        private void Advance(Word word, float dt)
        {
            if (word.State == WordState.Flying)
            {
                float step = word.Speed * dt;
                word.Position += word.Direction * step;
                word.Travel -= step;
                if (word.Travel <= 0f) Hide(word);
                return;
            }
            word.Timer -= dt;
            if (word.Timer > 0f) return;
            if (word.State == WordState.Waiting)
            {
                word.State = WordState.Warning;
                word.Timer += word.WarnTime;
            }
            else
            {
                word.State = WordState.Flying;
            }
        }

        /// <summary>
        /// 경고 중에는 말 색으로 짧은 선을 깜빡이고, 날 때는 말 글자를 그 자리에 보인다.
        /// word, blink(0~1)와 경고 설정을 사용하며, 경고 선과 말 칸의 표시와 자리를 바꾼다.
        /// </summary>
        private void Draw(Word word, float blink)
        {
            if (word.State == WordState.Idle) return;
            bool warning = word.State == WordState.Warning;
            word.Warn.enabled = warning;
            if (warning)
            {
                Shapes.SetPoints(word.Warn, new[] { (Vector3)word.Position, (Vector3)(word.Position + word.Direction * _warnLength) }, false);
                word.Warn.widthMultiplier = _warnWidth;
                Color c = word.Text.color;
                c.a *= Mathf.Lerp(0.3f, 1f, blink);
                Shapes.SetColor(word.Warn, c);
            }
            bool flying = word.State == WordState.Flying;
            if (word.Text.gameObject.activeSelf != flying) word.Text.gameObject.SetActive(flying);
            if (!flying) return;
            word.Text.transform.localPosition = word.Position;
            word.Text.transform.localRotation = Quaternion.Euler(0f, 0f, word.Angle);
        }

        /// <summary>
        /// 말을 창 모양 글자로 엮는다. 자루, 앞으로 갈수록 커지는 말 글자, 큰 창끝 순서이고, 왼쪽으로 가면 순서를 뒤집는다.
        /// text, leftward와 창 모양 설정을 사용하며, TextMeshPro 크기 태그가 든 글을 반환한다.
        /// </summary>
        private string SpearText(string text, bool leftward)
        {
            var sb = new System.Text.StringBuilder();
            string shaft = $"<size={_shaftSize}%>{_shaft}</size>";
            string tip = $"<size={_tipSize}%>{(leftward ? _tipLeft : _tipRight)}</size>";
            if (leftward) sb.Append(tip);
            else sb.Append(shaft);
            int count = text.Length;
            for (int i = 0; i < count; i++)
            {
                // 창끝 쪽으로 갈수록 크게: 오른쪽으로 가면 뒤 글자가, 왼쪽으로 가면 앞 글자가 창끝에 가깝다.
                float t = count == 1 ? 1f : i / (count - 1f);
                if (leftward) t = 1f - t;
                int size = Mathf.RoundToInt(Mathf.Lerp(_letterSizeFrom, _letterSizeTo, t));
                sb.Append($"<size={size}%>{text[i]}</size>");
            }
            if (leftward) sb.Append(shaft);
            else sb.Append(tip);
            return sb.ToString();
        }

        /// <summary>
        /// 말 글자 영역(조금 줄인 사각형, 말과 함께 돌아감)과 점 하나가 닿았는지 확인한다.
        /// word, position(로컬), radius를 사용하며, 닿았으면 true를 반환한다.
        /// </summary>
        private bool Overlaps(Word word, Vector2 position, float radius)
        {
            Bounds bounds = word.Text.textBounds;
            Vector2 half = (Vector2)bounds.extents * _hitShrink;
            // 점을 말 글자의 회전 전 좌표로 돌려 놓고 사각형과 비교한다.
            Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, -word.Angle) * (Vector3)(position - word.Position)) - (Vector2)bounds.center;
            float dx = Mathf.Max(0f, Mathf.Abs(d.x) - half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(d.y) - half.y);
            return dx * dx + dy * dy <= radius * radius;
        }

        /// <summary>
        /// 말 하나를 쉬는 상태로 돌리고 숨긴다.
        /// word를 사용하며, 상태와 경고 선, 말 칸의 표시를 바꾼다.
        /// </summary>
        private static void Hide(Word word)
        {
            word.State = WordState.Idle;
            word.Timer = 0f;
            word.Warn.enabled = false;
            word.Text.gameObject.SetActive(false);
        }

        /// <summary>
        /// 이 오브젝트 아래에 경고 선 하나를 만든다.
        /// _material을 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateWarnLine()
        {
            var go = new GameObject("말 경고");
            go.transform.SetParent(transform, false);
            LineRenderer line = Shapes.Ensure(go, _material, 0);
            line.sortingOrder = WARN_SORTING_ORDER;
            line.enabled = false;
            return line;
        }
    }
}
