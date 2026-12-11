using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기 판의 규칙. 단어들을 둥근 자리 안에서 흘러가며 출렁이게 하고, 끌어 놓은 단어가 다른 단어와 만나면 그 짝의 문장을 만든다.
    /// 표에 있는 짝이면 두 단어가 사라지고 문장이 생긴다. 줄은 그 짝이 적힌 줄이고, 맞는 짝이면 맞는 문장이다. 표에 없는 짝이면 서로 튕긴다.
    /// </summary>
    public class SentenceBoard : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("단어들. 쓰는 단어 수보다 많은 것은 숨긴다. 부모의 가운데가 떠다니는 자리의 중심이다")]
        [SerializeField] private SentenceWord[] _words;

        [Header("떠다니기")]
        [Tooltip("단어 양끝이 머무는 둥근 자리의 반지름(픽셀)")]
        [SerializeField, Min(0f)] private float _radius = 300f;
        [Tooltip("처음 단어를 놓을 자리. 줄을 정하는 단어들, 그다음 짝 단어들 순서로 놓인다. 모자라면 둥근 줄에 놓는다")]
        [SerializeField] private Vector2[] _startSpots = new Vector2[0];
        [Tooltip("자리가 모자랄 때 단어들을 놓는 둥근 줄의 반지름 비율")]
        [SerializeField, Range(0f, 1f)] private float _startRing = 0.6f;
        [Tooltip("흘러가는 빠르기(초당 픽셀)")]
        [SerializeField, Min(0f)] private float _floatSpeed = 28f;
        [Tooltip("위아래로 출렁이는 폭(픽셀). 가운데에서 위아래로 이만큼 오간다")]
        [SerializeField, Min(0f)] private float _bobHeight = 12f;
        [Tooltip("한 번 출렁이는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _bobSeconds = 2.4f;
        [Tooltip("떠다니는 단어끼리 띄울 최소 간격(픽셀)")]
        [SerializeField, Min(0f)] private float _gap = 8f;

        [Header("튕김")]
        [Tooltip("문장이 되지 않는 두 단어를 맞붙였을 때 서로 밀려나는 빠르기(초당 픽셀)")]
        [SerializeField, Min(0f)] private float _bounceSpeed = 240f;
        [Tooltip("밀려난 빠르기가 흘러가는 빠르기로 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _bounceSeconds = 0.6f;

        [Header("되돌리기")]
        [Tooltip("목록의 문장을 단어로 되돌릴 때 두 단어가 양옆으로 벌어지는 거리(픽셀)")]
        [SerializeField, Min(0f)] private float _releaseSpread = 90f;

        private IReadOnlyList<SentenceTable.Pair>[] _lines = new IReadOnlyList<SentenceTable.Pair>[0];
        private Joined[] _made = new Joined[0];
        private float _time;
        private bool _interactable = true;

        public int SentenceCount { get; private set; }
        public int MadeCount { get; private set; }
        public event Action<int, string, bool> SentenceMade;
        public event Action<int> SentenceReleased;
        public event Action PairRefused;

        /// <summary>문장이 되어 판에서 사라진 두 단어</summary>
        private class Joined
        {
            public SentenceWord First;
            public SentenceWord Second;
        }

        void OnEnable()
        {
            foreach (SentenceWord word in _words) word.Dropped += OnDropped;
        }

        void OnDisable()
        {
            foreach (SentenceWord word in _words) word.Dropped -= OnDropped;
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// 단어들을 한 프레임만큼 움직인다. 흘러가는 빠르기에 위아래 출렁임을 더하고, 가장자리와 서로 겹친 단어를 밀어 낸다.
        /// dt(지난 시간)와 떠다니기 설정값을 사용하며, 단어의 자리와 빠르기, _time을 바꾼다.
        /// </summary>
        private void Tick(float dt)
        {
            _time += dt;
            float settle = Mathf.Abs(_bounceSpeed - _floatSpeed) / _bounceSeconds * dt;
            float omega = 2f * Mathf.PI / _bobSeconds;
            for (int i = 0; i < _words.Length; i++)
            {
                SentenceWord word = _words[i];
                if (!word.gameObject.activeSelf || word.Dragging) continue;
                // 튕겨 난 빠르기는 흘러가는 빠르기로 서서히 돌아온다.
                Vector2 velocity = word.Velocity;
                float speed = Mathf.MoveTowards(velocity.magnitude, _floatSpeed, settle);
                velocity = velocity.sqrMagnitude > 0.0001f ? velocity.normalized * speed : Vector2.up * _floatSpeed;
                // 출렁임은 단어마다 박자를 어긋나게 해 위아래로만 더한다.
                float bob = _bobHeight * omega * Mathf.Cos(omega * _time + i * 1.7f);
                Vector2 position = word.Rect.anchoredPosition + (velocity + Vector2.up * bob) * dt;
                KeepInside(word, ref position, ref velocity);
                word.Velocity = velocity;
                word.Rect.anchoredPosition = position;
            }
            for (int i = 0; i < _words.Length; i++)
            {
                for (int j = i + 1; j < _words.Length; j++) Separate(_words[i], _words[j]);
            }
        }

        /// <summary>
        /// 꺼낼 말 줄마다 짝 목록을 받아 단어를 띄운다. 줄을 정하는 단어들을 먼저, 짝 단어들을 그다음에 처음 자리에 놓는다.
        /// 단어 오브젝트가 모자라면 오류를 남기고 뒤 줄부터 뺀다.
        /// lines(줄마다 두 단어와 문장의 짝 목록)를 사용하며, _lines, SentenceCount, 단어의 글과 자리, 빠르기, 활성 상태를 바꾼다.
        /// </summary>
        public void Setup(IReadOnlyList<SentenceTable.Pair>[] lines)
        {
            int count = lines.Length;
            while (count > 0 && WordTexts(lines, count).Count > _words.Length) count--;
            if (count < lines.Length) Debug.LogError($"단어 오브젝트가 {_words.Length}개라 꺼낼 말 {lines.Length}줄 가운데 {count}줄만 띄운다.", this);
            SentenceCount = count;
            _lines = new IReadOnlyList<SentenceTable.Pair>[count];
            Array.Copy(lines, _lines, count);
            _made = new Joined[count];
            MadeCount = 0;

            List<string> texts = WordTexts(lines, count);
            for (int i = 0; i < _words.Length; i++)
            {
                SentenceWord word = _words[i];
                if (i >= texts.Count)
                {
                    word.gameObject.SetActive(false);
                    continue;
                }
                word.Setup(texts[i]);
                float angle = (90f - 360f * i / texts.Count) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 position = i < _startSpots.Length ? _startSpots[i] : direction * (_radius * _startRing);
                Vector2 velocity = new Vector2(-direction.y, direction.x) * _floatSpeed;
                KeepInside(word, ref position, ref velocity);
                word.Rect.anchoredPosition = position;
                word.Velocity = velocity;
            }
        }

        /// <summary>
        /// 앞 count줄에 쓰이는 단어를 겹치지 않게 모은다. 줄을 정하는 단어들이 먼저, 짝 단어들이 그다음이다.
        /// lines와 count를 사용하며, 단어 글 목록을 반환한다.
        /// </summary>
        private static List<string> WordTexts(IReadOnlyList<SentenceTable.Pair>[] lines, int count)
        {
            var texts = new List<string>();
            for (int l = 0; l < count; l++)
            {
                foreach (SentenceTable.Pair pair in lines[l]) if (!texts.Contains(pair.Word)) texts.Add(pair.Word);
            }
            for (int l = 0; l < count; l++)
            {
                foreach (SentenceTable.Pair pair in lines[l]) if (!texts.Contains(pair.With)) texts.Add(pair.With);
            }
            return texts;
        }

        /// <summary>
        /// 판 조작을 켜거나 끈다. 끄면 단어를 끌 수 없다.
        /// value를 사용하며, _interactable과 단어의 끌기 가능 여부를 바꾼다.
        /// </summary>
        public void SetInteractable(bool value)
        {
            _interactable = value;
            foreach (SentenceWord word in _words) word.Draggable = value;
        }

        /// <summary>
        /// 목록에 들어간 문장 하나를 두 단어로 되돌려 판에 다시 띄운다. 두 단어는 문장이 된 자리에서 양옆으로 벌어진다.
        /// line(꺼낼 말 줄 번호)과 _made를 사용하며, 두 단어의 자리와 빠르기, 활성 상태, MadeCount를 바꾸고 SentenceReleased를 알린다.
        /// </summary>
        public void Release(int line)
        {
            if (!_interactable || line < 0 || line >= _made.Length || _made[line] == null) return;
            Joined joined = _made[line];
            _made[line] = null;
            MadeCount--;
            Vector2 center = joined.First.Rect.anchoredPosition;
            Spread(joined.First, center, -1f);
            Spread(joined.Second, center, 1f);
            SentenceReleased?.Invoke(line);
        }

        /// <summary>
        /// 사라졌던 단어를 다시 보이고 가운데에서 한쪽으로 벌려 놓는다.
        /// word, center, side(왼쪽 -1, 오른쪽 1)와 _releaseSpread를 사용하며, 단어의 활성 상태와 자리, 빠르기를 바꾼다.
        /// </summary>
        private void Spread(SentenceWord word, Vector2 center, float side)
        {
            word.gameObject.SetActive(true);
            Vector2 position = center + Vector2.right * (side * _releaseSpread);
            Vector2 velocity = Vector2.right * (side * _floatSpeed);
            KeepInside(word, ref position, ref velocity);
            word.Rect.anchoredPosition = position;
            word.Velocity = velocity;
        }

        /// <summary>
        /// 놓인 단어를 처리한다. 다른 단어 위에 놓았고 그 짝이 표에 있으면 두 단어가 사라지고 문장이 된다.
        /// 표에 없는 짝이면 서로 튕기고, 아래에 단어가 없으면 그 자리에서 다시 떠다닌다.
        /// word와 hit(놓은 자리 아래의 오브젝트)를 사용하며, 두 단어의 활성 상태와 빠르기, _made, MadeCount를 바꾸고 SentenceMade나 PairRefused를 알린다.
        /// </summary>
        private void OnDropped(SentenceWord word, GameObject hit)
        {
            SentenceWord target = hit != null ? hit.GetComponentInParent<SentenceWord>() : null;
            // 같은 순간에 놓인 다른 단어가 먼저 문장이 되어 사라진 단어에는 붙이지 않는다.
            if (!_interactable || target == null || target == word || !target.gameObject.activeSelf)
            {
                PullInside(word);
                return;
            }
            if (!FindPair(word.Text, target.Text, out int line, out SentenceTable.Pair pair))
            {
                Bounce(word, target);
                PairRefused?.Invoke();
                return;
            }
            word.Rect.anchoredPosition = target.Rect.anchoredPosition;
            word.gameObject.SetActive(false);
            target.gameObject.SetActive(false);
            _made[line] = new Joined { First = target, Second = word };
            MadeCount++;
            SentenceMade?.Invoke(line, pair.Text, pair.Correct);
        }

        /// <summary>
        /// 두 단어가 이루는 짝을 아직 비어 있는 꺼낼 말 줄에서 찾는다. 어느 단어를 끌어 왔는지는 따지지 않는다.
        /// a, b(두 단어 글)와 _lines, _made를 사용하며, 찾으면 true와 함께 줄 번호와 짝을 내보낸다.
        /// </summary>
        private bool FindPair(string a, string b, out int line, out SentenceTable.Pair found)
        {
            for (line = 0; line < SentenceCount; line++)
            {
                if (_made[line] != null) continue;
                foreach (SentenceTable.Pair pair in _lines[line])
                {
                    if ((pair.Word == a && pair.With == b) || (pair.Word == b && pair.With == a))
                    {
                        found = pair;
                        return true;
                    }
                }
            }
            line = -1;
            found = null;
            return false;
        }

        /// <summary>
        /// 단어가 둥근 자리 밖에 있으면 안으로 당긴다.
        /// word를 사용하며, 그 자리와 빠르기를 바꾼다.
        /// </summary>
        private void PullInside(SentenceWord word)
        {
            Vector2 position = word.Rect.anchoredPosition;
            Vector2 velocity = word.Velocity;
            KeepInside(word, ref position, ref velocity);
            word.Rect.anchoredPosition = position;
            word.Velocity = velocity;
        }

        /// <summary>
        /// 두 단어를 서로 반대쪽으로 밀어낸다.
        /// a(놓은 단어)와 b(아래 단어)를 사용하며, 둘의 빠르기와 놓은 단어의 자리를 바꾼다.
        /// </summary>
        private void Bounce(SentenceWord a, SentenceWord b)
        {
            Vector2 away = a.Rect.anchoredPosition - b.Rect.anchoredPosition;
            if (away.sqrMagnitude < 1f) away = Vector2.right;
            away.Normalize();
            a.Velocity = away * _bounceSpeed;
            b.Velocity = -away * _bounceSpeed;
            PullInside(a);
        }

        /// <summary>
        /// 떠다니는 두 단어가 겹치면 덜 겹친 쪽으로 반씩 밀어 떼고, 그 방향으로 서로 멀어지게 빠르기를 돌린다.
        /// a, b와 _gap을 사용하며, 두 단어의 자리와 빠르기를 바꾼다.
        /// </summary>
        private void Separate(SentenceWord a, SentenceWord b)
        {
            if (!a.gameObject.activeSelf || !b.gameObject.activeSelf || a.Dragging || b.Dragging) return;
            Vector2 delta = b.Rect.anchoredPosition - a.Rect.anchoredPosition;
            Vector2 reach = (a.Rect.sizeDelta + b.Rect.sizeDelta) * 0.5f + Vector2.one * _gap;
            float overlapX = reach.x - Mathf.Abs(delta.x);
            float overlapY = reach.y - Mathf.Abs(delta.y);
            if (overlapX <= 0f || overlapY <= 0f) return;
            float signX = delta.x < 0f ? -1f : 1f;
            float signY = delta.y < 0f ? -1f : 1f;
            if (overlapX < overlapY)
            {
                Vector2 push = new Vector2(signX * overlapX * 0.5f, 0f);
                a.Rect.anchoredPosition -= push;
                b.Rect.anchoredPosition += push;
                a.Velocity = new Vector2(-Mathf.Abs(a.Velocity.x) * signX, a.Velocity.y);
                b.Velocity = new Vector2(Mathf.Abs(b.Velocity.x) * signX, b.Velocity.y);
            }
            else
            {
                Vector2 push = new Vector2(0f, signY * overlapY * 0.5f);
                a.Rect.anchoredPosition -= push;
                b.Rect.anchoredPosition += push;
                a.Velocity = new Vector2(a.Velocity.x, -Mathf.Abs(a.Velocity.y) * signY);
                b.Velocity = new Vector2(b.Velocity.x, Mathf.Abs(b.Velocity.y) * signY);
            }
        }

        /// <summary>
        /// 단어 양끝이 둥근 자리 밖으로 나가지 않게 막고, 가장자리에 닿으면 빠르기를 안쪽으로 되튕긴다.
        /// 높이는 그대로 두고 가로로만 당기며, 단어가 그 높이에 들어가지 않을 만큼 넓을 때만 높이도 가운데로 당긴다.
        /// word의 크기와 _radius를 사용하며, position과 velocity를 바꾼다.
        /// </summary>
        private void KeepInside(SentenceWord word, ref Vector2 position, ref Vector2 velocity)
        {
            Vector2 size = word.Rect.sizeDelta;
            float inner = Mathf.Max(0f, _radius - size.y * 0.5f);
            float half = size.x * 0.5f;
            float side = position.x < 0f ? -1f : 1f;
            Vector2 end = new Vector2(position.x + side * half, position.y);
            if (end.magnitude <= inner) return;
            Vector2 normal = end.normalized;
            if (Vector2.Dot(velocity, normal) > 0f) velocity = Vector2.Reflect(velocity, normal);
            float yLimit = half < inner ? Mathf.Sqrt(inner * inner - half * half) : 0f;
            float y = Mathf.Clamp(position.y, -yLimit, yLimit);
            float reach = Mathf.Sqrt(Mathf.Max(0f, inner * inner - y * y));
            float x = Mathf.Clamp(Mathf.Abs(position.x), 0f, Mathf.Max(0f, reach - half));
            position = new Vector2(side * x, y);
        }
    }
}
