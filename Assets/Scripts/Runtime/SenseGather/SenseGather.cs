using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 기계눈 하나의 감각 조각들을 홍채 위에 띄우고, 플레이어가 끌어 합치게 한다. 같은 상황의 조각끼리만 붙고, 같은 감각이나 다른 상황의 조각은 튕겨 나간다.
    /// 상황 하나의 조각이 다 모이면 그 묶음이 동공으로 빨려 들어가고, 받아 가는 쪽이 TakeSolved로 어느 상황을 풀었는지 알아 간다.
    /// 조각은 이 오브젝트 아래에 글 오브젝트로 만들고, 모양은 이 컴포넌트의 Inspector 값으로 정한다.
    /// </summary>
    public class SenseGather : MonoBehaviour
    {
        // 조각 하나 또는 붙은 조각들. 함께 떠다니고 함께 끌린다.
        private class Group
        {
            public Transform Root;
            public readonly List<int> Pieces = new List<int>();
            public Vector2 Position;
            public Vector2 Velocity;
            public Vector2 Home;
            public float WanderAngle;
            public float Flash;
            public Color FlashColor;
            public float AbsorbT = -1f;
            public Vector2 AbsorbFrom;
        }

        [Header("연결")]
        [Tooltip("마우스 자리를 재는 카메라")]
        [SerializeField] private Camera _camera;

        [Header("자리")]
        [Tooltip("조각이 떠다니는 띠의 안쪽 반지름. 동공을 가리지 않게 동공보다 조금 크게 둔다")]
        [SerializeField, Min(0f)] private float _innerRadius = 1.1f;
        [Tooltip("조각이 떠다니는 띠의 바깥쪽 반지름")]
        [SerializeField, Min(0.1f)] private float _outerRadius = 2.5f;
        [Tooltip("묶음끼리 이만큼은 떨어져 떠다닌다")]
        [SerializeField, Min(0f)] private float _spacing = 0.75f;
        [Tooltip("묶음 안에서 위아래 조각의 가운데 사이 거리")]
        [SerializeField, Min(0f)] private float _lineHeight = 0.5f;

        [Header("움직임")]
        [Tooltip("떠다니는 빠르기 (1초에 움직이는 거리)")]
        [SerializeField, Min(0f)] private float _driftSpeed = 0.07f;
        [Tooltip("떠다니는 방향이 바뀌는 정도")]
        [SerializeField, Min(0f)] private float _wander = 0.8f;
        [Tooltip("끌던 조각을 놓았을 때 이만큼 안에 다른 묶음이 있으면 붙여 본다")]
        [SerializeField, Min(0.05f)] private float _mergeDistance = 0.6f;
        [Tooltip("조각 글 둘레로 이만큼 넓게 눌러도 잡힌다")]
        [SerializeField, Min(0f)] private float _pickMargin = 0.06f;
        [Tooltip("붙지 않는 조각끼리 튕겨 나가는 빠르기")]
        [SerializeField, Min(0f)] private float _bounceSpeed = 1.6f;
        [Tooltip("튕긴 뒤 빠르기가 줄어드는 정도 (1초에)")]
        [SerializeField, Min(0f)] private float _damping = 3f;

        [Header("연출 시간")]
        [Tooltip("조각들이 동공에서 나와 제자리로 퍼지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 1.4f;
        [Tooltip("붙거나 튕길 때 번쩍이는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flashSeconds = 0.5f;
        [Tooltip("다 모인 묶음이 반짝인 뒤 동공으로 빨려 들어가기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _absorbDelay = 0.6f;
        [Tooltip("다 모인 묶음이 동공으로 빨려 들어가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _absorbSeconds = 0.8f;

        [Header("글")]
        [SerializeField] private TMP_FontAsset _font;
        [Tooltip("조각 글의 크기")]
        [SerializeField, Min(0.1f)] private float _fontSize = 1.6f;
        [Tooltip("감각 이름의 크기. 조각 글 크기에 대한 백분율")]
        [SerializeField, Range(10f, 100f)] private float _senseSize = 70f;
        [SerializeField] private Color _textColor = new Color(0.95f, 0.93f, 0.88f, 1f);
        [Tooltip("감각마다의 이름. 감각 순서(후각, 온도, 손의 느낌, 소리, 본 것)대로 적는다")]
        [SerializeField, SceneText] private string[] _senseNames = new string[0];
        [Tooltip("감각마다의 이름 색. 감각 순서대로 적는다")]
        [SerializeField] private Color[] _senseColors = new Color[0];
        [Tooltip("붙을 때 번쩍이는 색")]
        [SerializeField] private Color _mergeColor = new Color(1f, 0.85f, 0.5f, 1f);
        [Tooltip("튕길 때 번쩍이는 색")]
        [SerializeField] private Color _rejectColor = new Color(1f, 0.4f, 0.35f, 1f);
        [Tooltip("글 뒤에 번지는 어두운 그림자의 색")]
        [SerializeField] private Color _shadowColor = new Color(0f, 0f, 0f, 0.85f);
        [Tooltip("그림자가 번지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _shadowSoftness = 0.6f;
        [Tooltip("그림자가 글 밖으로 퍼지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _shadowDilate = 0.5f;
        [Tooltip("조각 글의 Sorting Order. 홍채와 한붓그리기 그림보다 위에 둔다")]
        [SerializeField] private int _sortingOrder = 30;

        private readonly List<Group> _groups = new List<Group>();
        private SenseSet _set;
        private int[] _situationOf = new int[0];
        private TextMeshPro[] _texts = new TextMeshPro[0];
        private Material _material;
        private float _appearT = -1f;
        private Group _dragged;
        private Vector2 _grabOffset;
        private readonly Queue<int> _solved = new Queue<int>();

        /// <summary>마우스를 받지 않을지. 화면이 바뀌거나 상황이 드러나는 동안 켠다</summary>
        public bool Locked { get; set; }
        /// <summary>조각이 퍼지는 중이거나, 다 모인 묶음이 동공으로 빨려 드는 중인지</summary>
        public bool IsBusy => _appearT >= 0f || _groups.Exists(g => g.AbsorbT >= 0f);
        /// <summary>이 눈의 상황 수</summary>
        public int SituationCount => _set != null ? _set.Situations.Length : 0;
        /// <summary>붙지 않는 조각끼리 부딪혀 튕길 때 알린다</summary>
        public event Action Rejected;

        void OnEnable() => Loc.LanguageChanged += RefreshTexts;

        void OnDisable() => Loc.LanguageChanged -= RefreshTexts;

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_appearT >= 0f) TickAppear(dt);
            else
            {
                ReadMouse();
                Drift(dt);
            }
            TickAbsorb(dt);
            Paint(dt);
        }

        /// <summary>
        /// 그 눈의 감각 조각들을 만들고 동공에서 퍼져 나오게 한다.
        /// set을 사용하며, 조각 글 오브젝트, 묶음 목록, 퍼지는 시간을 새로 만든다.
        /// </summary>
        public void Show(SenseSet set)
        {
            _set = set;
            EnsureMaterial();
            var situations = new List<int>();
            var pieces = new List<SensePiece>();
            for (int s = 0; s < set.Situations.Length; s++)
                foreach (SensePiece piece in set.Situations[s].Pieces)
                {
                    situations.Add(s);
                    pieces.Add(piece);
                }
            _situationOf = situations.ToArray();
            _texts = new TextMeshPro[pieces.Count];

            // 같은 상황의 조각이 나란히 놓이지 않게 섞어서 띠를 따라 고르게 둔다.
            int[] order = Shuffled(pieces.Count);
            for (int k = 0; k < order.Length; k++)
            {
                int i = order[k];
                _texts[i] = CreateText(i);
                var group = new Group { Root = new GameObject($"감각 묶음 {k + 1}").transform };
                group.Root.SetParent(transform, false);
                _texts[i].transform.SetParent(group.Root, false);
                group.Pieces.Add(i);
                float angle = (k + 0.5f) / order.Length * Mathf.PI * 2f + UnityEngine.Random.Range(-0.15f, 0.15f);
                float radius = Mathf.Lerp(_innerRadius, _outerRadius, k % 2 == 0 ? 0.35f : 0.8f);
                group.Home = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                group.WanderAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                _groups.Add(group);
            }
            RefreshTexts();
            _appearT = 0f;
        }

        /// <summary>
        /// 다 모여 동공으로 빨려 든 상황이 있으면 하나 꺼내 알려 준다.
        /// _solved를 사용하며, 상황 번호를 situation에 쓰고 꺼냈으면 true를 반환한다.
        /// </summary>
        public bool TakeSolved(out int situation)
        {
            situation = -1;
            if (_solved.Count == 0) return false;
            situation = _solved.Dequeue();
            return true;
        }

        /// <summary>
        /// 조각 하나의 글 오브젝트를 만든다.
        /// 조각 번호 index와 글 모양 설정을 사용하며, 만든 글을 반환한다. 글 내용은 RefreshTexts가 쓴다.
        /// </summary>
        private TextMeshPro CreateText(int index)
        {
            var go = new GameObject($"감각 조각 {index + 1}");
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.font = _font;
            text.fontSharedMaterial = _material;
            text.fontSize = _fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = true;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
            text.GetComponent<MeshRenderer>().sortingOrder = _sortingOrder;
            return text;
        }

        /// <summary>
        /// 글 뒤에 그림자를 깐 조각 글 재질을 한 번 만든다.
        /// _font와 그림자 설정을 사용하며, _material을 만든다.
        /// </summary>
        private void EnsureMaterial()
        {
            if (_material != null) return;
            _material = new Material(_font.material);
            _material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            _material.SetColor(ShaderUtilities.ID_UnderlayColor, _shadowColor);
            _material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, _shadowSoftness);
            _material.SetFloat(ShaderUtilities.ID_UnderlayDilate, _shadowDilate);
        }

        /// <summary>
        /// 조각 글들을 현재 언어로 다시 쓴다. 감각 이름은 감각 색으로 작게 위에 쓴다.
        /// _set, _senseNames, _senseColors를 사용하며, 조각 글의 내용을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            if (_set == null) return;
            int i = 0;
            foreach (SenseSituation situation in _set.Situations)
                foreach (SensePiece piece in situation.Pieces)
                {
                    int sense = (int)piece.Sense;
                    string senseName = sense < _senseNames.Length ? Strings.Scene(_senseNames[sense]) : piece.Sense.ToString();
                    Color color = sense < _senseColors.Length ? _senseColors[sense] : _textColor;
                    _texts[i].text = $"<size={_senseSize}%><color=#{ColorUtility.ToHtmlStringRGBA(color)}>{senseName}</color></size>\n{Strings.Scene(piece.Text)}";
                    _texts[i].ForceMeshUpdate();
                    i++;
                }
        }

        /// <summary>
        /// 0부터 count-1까지를 섞은 순서를 만든다.
        /// count를 사용하며, 섞은 번호 배열을 반환한다.
        /// </summary>
        private static int[] Shuffled(int count)
        {
            int[] order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        /// <summary>
        /// 조각들이 동공에서 제자리로 퍼져 나오게 한다. 다 퍼지면 끌 수 있다.
        /// dt와 _appearSeconds를 사용하며, _appearT와 묶음의 자리를 바꾼다.
        /// </summary>
        private void TickAppear(float dt)
        {
            _appearT = Mathf.Min(1f, _appearT + dt / _appearSeconds);
            float eased = 1f - Mathf.Pow(1f - _appearT, 3f);
            foreach (Group group in _groups) group.Position = group.Home * eased;
            if (_appearT >= 1f) _appearT = -1f;
        }

        /// <summary>
        /// 화면 좌표를 홍채 중심 기준 자리로 바꾼다.
        /// screen과 _camera를 사용하며, 이 오브젝트 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 PointerOnIris(Vector2 screen) => transform.InverseTransformPoint(_camera.ScreenToWorldPoint(screen));

        /// <summary>
        /// 왼쪽 버튼으로 묶음을 잡아 끌고, 놓으면 가까운 묶음에 붙여 본다.
        /// 마우스 상태와 Locked를 사용하며, _dragged와 묶음의 자리, 묶음 목록을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || Locked)
            {
                _dragged = null;
                return;
            }
            Vector2 screen = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _dragged = GroupAt(_camera.ScreenToWorldPoint(screen));
                if (_dragged != null) _grabOffset = _dragged.Position - PointerOnIris(screen);
            }
            if (_dragged == null) return;
            if (mouse.leftButton.isPressed)
            {
                Vector2 target = Vector2.ClampMagnitude(PointerOnIris(screen) + _grabOffset, _outerRadius * 1.1f);
                _dragged.Velocity = Vector2.zero;
                _dragged.Position = target;
                return;
            }
            Drop(_dragged);
            _dragged = null;
        }

        /// <summary>
        /// 눌린 자리에 있는 묶음을 찾는다. 빨려 드는 중인 묶음은 잡히지 않는다.
        /// 월드 좌표 world와 조각 글의 화면 범위, _pickMargin을 사용하며, 찾은 묶음(없으면 null)을 반환한다.
        /// </summary>
        private Group GroupAt(Vector3 world)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                if (group.AbsorbT >= 0f) continue;
                foreach (int piece in group.Pieces)
                {
                    Bounds bounds = _texts[piece].GetComponent<MeshRenderer>().bounds;
                    bounds.Expand(_pickMargin * 2f);
                    world.z = bounds.center.z;
                    if (bounds.Contains(world)) return group;
                }
            }
            return null;
        }

        /// <summary>
        /// 놓은 묶음을 가장 가까운 묶음에 붙여 본다. 같은 상황이고 감각이 겹치지 않으면 붙고, 아니면 서로 튕긴다. 상황의 조각이 다 모이면 동공으로 빨려 들기 시작한다.
        /// 놓은 묶음 dropped와 _mergeDistance를 사용하며, 묶음 목록과 묶음의 속도, 번쩍임을 바꾼다.
        /// </summary>
        private void Drop(Group dropped)
        {
            Group target = null;
            float best = _mergeDistance;
            foreach (Group group in _groups)
            {
                if (group == dropped || group.AbsorbT >= 0f) continue;
                float distance = Vector2.Distance(group.Position, dropped.Position);
                if (distance < best)
                {
                    best = distance;
                    target = group;
                }
            }
            if (target == null) return;

            if (!CanJoin(dropped, target))
            {
                Vector2 away = dropped.Position - target.Position;
                if (away.sqrMagnitude < 0.0001f) away = UnityEngine.Random.insideUnitCircle;
                away.Normalize();
                dropped.Velocity = away * _bounceSpeed;
                target.Velocity = -away * _bounceSpeed * 0.5f;
                Flash(dropped, _rejectColor);
                Flash(target, _rejectColor);
                Rejected?.Invoke();
                return;
            }

            foreach (int piece in dropped.Pieces)
            {
                target.Pieces.Add(piece);
                _texts[piece].transform.SetParent(target.Root, false);
            }
            // 감각 순서대로 위에서 아래로 늘어서게 한다.
            target.Pieces.Sort((a, b) => SenseOf(a).CompareTo(SenseOf(b)));
            _groups.Remove(dropped);
            Destroy(dropped.Root.gameObject);
            target.Position = (target.Position + dropped.Position) * 0.5f;
            target.Velocity = Vector2.zero;
            Flash(target, _mergeColor);
            if (target.Pieces.Count == _set.Situations[_situationOf[target.Pieces[0]]].Pieces.Length)
            {
                target.AbsorbT = 0f;
                target.AbsorbFrom = target.Position;
            }
        }

        /// <summary>
        /// 두 묶음이 붙을 수 있는지 본다. 모두 같은 상황이고 같은 감각이 둘 생기지 않아야 한다.
        /// 묶음 a와 b의 조각을 사용하며, 붙을 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanJoin(Group a, Group b)
        {
            int situation = _situationOf[a.Pieces[0]];
            foreach (int piece in b.Pieces) if (_situationOf[piece] != situation) return false;
            foreach (int pa in a.Pieces)
                foreach (int pb in b.Pieces)
                    if (SenseOf(pa) == SenseOf(pb)) return false;
            return true;
        }

        /// <summary>
        /// 조각 하나의 감각을 구한다.
        /// 조각 번호 piece와 _set을 사용하며, 그 조각의 감각을 반환한다.
        /// </summary>
        private Sense SenseOf(int piece)
        {
            int i = 0;
            foreach (SenseSituation situation in _set.Situations)
                foreach (SensePiece p in situation.Pieces)
                    if (i++ == piece) return p.Sense;
            return Sense.Smell;
        }

        /// <summary>
        /// 묶음을 그 색으로 번쩍이게 한다.
        /// group과 color를 사용하며, 묶음의 번쩍임을 바꾼다.
        /// </summary>
        private static void Flash(Group group, Color color)
        {
            group.Flash = 1f;
            group.FlashColor = color;
        }

        /// <summary>
        /// 잡지 않은 묶음을 띠 안에서 천천히 떠다니게 하고, 묶음끼리 겹치지 않게 밀어낸다.
        /// dt와 움직임 설정을 사용하며, 묶음의 자리와 속도를 바꾼다.
        /// </summary>
        private void Drift(float dt)
        {
            foreach (Group group in _groups)
            {
                if (group == _dragged || group.AbsorbT >= 0f) continue;
                group.WanderAngle += UnityEngine.Random.Range(-_wander, _wander) * dt * 3f;
                Vector2 wander = new Vector2(Mathf.Cos(group.WanderAngle), Mathf.Sin(group.WanderAngle)) * _driftSpeed;

                Vector2 push = Vector2.zero;
                float radius = group.Position.magnitude;
                Vector2 outward = radius > 0.0001f ? group.Position / radius : Vector2.right;
                if (radius < _innerRadius) push += outward * (_innerRadius - radius) * 2f;
                if (radius > _outerRadius) push -= outward * (radius - _outerRadius) * 2f;
                foreach (Group other in _groups)
                {
                    if (other == group || other.AbsorbT >= 0f) continue;
                    Vector2 apart = group.Position - other.Position;
                    float need = _spacing + (group.Pieces.Count + other.Pieces.Count - 2) * _lineHeight * 0.5f;
                    float distance = apart.magnitude;
                    if (distance < need && distance > 0.0001f) push += apart / distance * (need - distance);
                }

                group.Velocity = Vector2.MoveTowards(group.Velocity, Vector2.zero, _damping * dt * Mathf.Max(group.Velocity.magnitude, 0.1f));
                group.Position += (wander + push + group.Velocity) * dt;
            }
        }

        /// <summary>
        /// 다 모인 묶음을 잠깐 반짝이게 둔 뒤 동공으로 빨아들인다. 다 빨려 들면 묶음을 지우고 그 상황을 푼 것으로 적는다.
        /// dt와 빨려 드는 시간 설정을 사용하며, 묶음의 자리와 크기, 묶음 목록, _solved를 바꾼다.
        /// </summary>
        private void TickAbsorb(float dt)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                if (group.AbsorbT < 0f) continue;
                group.AbsorbT += dt;
                float t = Mathf.Clamp01((group.AbsorbT - _absorbDelay) / _absorbSeconds);
                float eased = t * t;
                group.Position = Vector2.Lerp(group.AbsorbFrom, Vector2.zero, eased);
                group.Root.localScale = Vector3.one * (1f - eased);
                if (t < 1f) continue;
                _solved.Enqueue(_situationOf[group.Pieces[0]]);
                _groups.RemoveAt(g);
                Destroy(group.Root.gameObject);
            }
        }

        /// <summary>
        /// 묶음과 조각 글을 지금 자리, 번쩍임, 나타남 정도에 맞게 그린다.
        /// dt, 묶음 목록, 글 색 설정을 사용하며, 묶음과 조각 글의 자리, 색, 투명도를 바꾼다.
        /// </summary>
        private void Paint(float dt)
        {
            float alpha = _appearT >= 0f ? Mathf.Clamp01(_appearT * 1.5f) : 1f;
            foreach (Group group in _groups)
            {
                group.Flash = Mathf.Max(0f, group.Flash - dt / _flashSeconds);
                // 다 모인 묶음은 빨려 들 때까지 붙을 때의 색으로 빛난다.
                float flash = group.AbsorbT >= 0f ? 1f : group.Flash;
                Color color = Color.Lerp(_textColor, group.FlashColor, flash);
                color.a = alpha;
                group.Root.localPosition = group.Position;
                float top = (group.Pieces.Count - 1) * _lineHeight * 0.5f;
                for (int i = 0; i < group.Pieces.Count; i++)
                {
                    TextMeshPro text = _texts[group.Pieces[i]];
                    text.transform.localPosition = new Vector3(0f, top - i * _lineHeight, 0f);
                    text.color = color;
                }
            }
        }
    }
}
