using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 기계눈 하나의 감각 조각들을 홍채 위에 띄우고, 플레이어가 끌어 합치게 한다. 같은 상황의 조각끼리만 붙고, 같은 감각이나 다른 상황의 조각은 튕겨 나간다.
    /// 상황 하나의 조각이 다 모이면 그 묶음이 가운데로 모여 글자마다 감각 색의 빛으로 풀리고, 그 빛이 섞이며 기억 문장 하나로 맺힌다. 그동안 다른 조각들은 투명해진다.
    /// 문장이 다 맺히면 받아 가는 쪽이 TakeSolved로 어느 상황을 풀었는지 알아 가고, FoldSentence로 문장을 접는다. 모든 상황을 찾은 뒤 ShowRecap으로 모은 문장들을 한 번 띄운다.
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
            // 기억 문장으로 합쳐지기 시작한 뒤 지난 시간(음수면 합쳐지는 중 아님)과 그때의 자리
            public float MeltT = -1f;
            public Vector2 MeltFrom;
            // 기억 문장을 맺기 시작했는지
            public bool Formed;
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
        [Tooltip("다 모인 묶음이 반짝인 뒤 가운데로 모이기 시작하기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _absorbDelay = 0.6f;
        [Tooltip("다 모인 묶음이 줄을 그대로 둔 채 가운데로 옮겨 가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _absorbSeconds = 0.8f;

        [Header("기억 문장")]
        [Tooltip("모인 조각의 글자들이 감각 색의 빛으로 풀리며 소용돌이치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _meltSeconds = 1.2f;
        [Tooltip("풀린 빛이 도는 소용돌이의 반지름")]
        [SerializeField, Min(0f)] private float _swirlRadius = 0.9f;
        [Tooltip("풀린 빛이 소용돌이에서 도는 바퀴 수")]
        [SerializeField, Min(0f)] private float _swirlTurns = 0.8f;
        [Tooltip("빛이 풀리기 시작한 뒤 기억 문장이 맺히기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _formDelay = 0.6f;
        [Tooltip("기억 문장이 앞 글자부터 다 맺히는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _formSeconds = 1.6f;
        [Tooltip("문장 안에서 글자끼리 맺히기 시작하는 때가 퍼진 정도 (0이면 한꺼번에, 클수록 앞 글자부터 한 글자씩)")]
        [SerializeField, Range(0f, 0.95f)] private float _formSpread = 0.7f;
        [Tooltip("기억 문장의 자리. 동공 가운데에서 떨어진 거리다")]
        [SerializeField] private Vector2 _sentenceOffset = Vector2.zero;
        [Tooltip("기억 문장 글의 크기")]
        [SerializeField, Min(0.1f)] private float _sentenceSize = 2.4f;
        [Tooltip("기억 문장이 줄바꿈되는 너비")]
        [SerializeField, Min(0.5f)] private float _sentenceWidth = 4.2f;
        [Tooltip("다 맺힌 기억 문장의 색")]
        [SerializeField] private Color _sentenceColor = Color.white;
        [Tooltip("합쳐지는 동안 다른 조각들이 투명해지거나 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _othersFadeSeconds = 0.4f;
        [Tooltip("넘긴 뒤 기억 문장이 가운데로 접히며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _foldSeconds = 0.6f;

        [Header("다 찾은 뒤")]
        [Tooltip("모은 기억 문장들 사이의 세로 거리")]
        [SerializeField, Min(0f)] private float _recapSpacing = 0.55f;
        [Tooltip("모은 기억 문장들의 글 크기")]
        [SerializeField, Min(0.1f)] private float _recapSize = 1.6f;
        [Tooltip("모은 기억 문장들이 위에서부터 차례로 나타나는 시간차(초)")]
        [SerializeField, Min(0f)] private float _recapStagger = 0.4f;
        [Tooltip("모은 기억 문장들이 나타나는 시간과 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _recapFadeSeconds = 0.6f;
        [Tooltip("모은 기억 문장들이 다 나타난 뒤 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _recapHoldSeconds = 2f;

        [Header("글")]
        [SerializeField] private TMP_FontAsset _font;
        [Tooltip("조각 글의 크기")]
        [SerializeField, Min(0.1f)] private float _fontSize = 1.6f;
        [SerializeField] private Color _textColor = new Color(0.95f, 0.93f, 0.88f, 1f);
        [Tooltip("감각마다의 조각 글 색. 감각 순서(후각, 촉각, 청각, 시각)대로 적는다. 비어 있는 감각은 위의 글 색으로 쓴다")]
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

        [Header("가리킬 때")]
        [Tooltip("마우스를 올리거나 끄는 조각 글 뒤에 은은하게 번지는 그림자 색. 끌 수 있다는 표시다")]
        [SerializeField] private Color _hoverShadowColor = new Color(0f, 0f, 0f, 1f);
        [Tooltip("가리킨 조각 그림자가 번지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _hoverSoftness = 1f;
        [Tooltip("가리킨 조각 그림자가 글 밖으로 퍼지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _hoverDilate = 1f;
        [Tooltip("가리킨 조각의 그림자가 짙어지거나 옅어지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hoverFadeSeconds = 0.2f;

        private readonly List<Group> _groups = new List<Group>();
        private SenseSet _set;
        private int[] _situationOf = new int[0];
        private TextMeshPro[] _texts = new TextMeshPro[0];
        private Material _material;
        // 가리킨 묶음의 글이 쓰는 재질, 가리킨 묶음, 그 그림자가 짙어진 정도
        private Material _hoverMaterial;
        private Group _hovered;
        private float _hoverAmount;
        private float _appearT = -1f;
        private Group _dragged;
        private Vector2 _grabOffset;
        private readonly Queue<int> _solved = new Queue<int>();
        // 상황마다의 조각 플래그. 기억 문장의 글을 여기서 읽는다
        private IReadOnlyList<string> _flags = Array.Empty<string>();
        // 맺히는 중이거나 떠 있는 기억 문장, 그 상황, 맺히기 시작한 뒤 지난 시간, 문장이 섞여 나오는 색
        private TextMeshPro _sentence;
        private int _sentenceSituation = -1;
        private float _formT = -1f;
        private Color _mixColor;
        private bool _sentenceDone;
        // 접히기 시작한 뒤 지난 시간(음수면 접히는 중 아님)
        private float _foldT = -1f;
        // 다른 조각들이 보이는 정도 (0 투명 ~ 1 보임)
        private float _othersAlpha = 1f;
        // 다 맺힌 기억 문장의 글들과, 한 번 띄우는 모은 문장들, 띄운 뒤 지난 시간(음수면 띄우는 중 아님)
        private readonly List<string> _sentenceTexts = new List<string>();
        private readonly List<TextMeshPro> _recap = new List<TextMeshPro>();
        private float _recapT = -1f;

        /// <summary>마우스를 받지 않을지. 화면이 바뀌거나 상황이 드러나는 동안 켠다</summary>
        public bool Locked { get; set; }
        /// <summary>조각이 퍼지는 중이거나, 다 모인 묶음이 동공으로 빨려 드는 중인지</summary>
        public bool IsBusy => _appearT >= 0f || _groups.Exists(g => g.MeltT >= 0f) || _sentence != null;
        /// <summary>기억 문장이 다 맺혀 떠 있어 넘기기를 받을 수 있는지</summary>
        public bool IsSentenceShown => _sentence != null && _sentenceDone && _foldT < 0f;
        /// <summary>기억 문장이 접히는 중인지</summary>
        public bool IsFolding => _foldT >= 0f;
        /// <summary>동공 자리에 기억 문장이 맺히거나 떠 있거나, 모은 문장들을 띄우는 중이라 동공을 가려야 하는지</summary>
        public bool CoversPupil => _groups.Exists(g => g.Formed) || _sentence != null || _recapT >= 0f;
        /// <summary>모은 기억 문장들을 띄우는 중인지</summary>
        public bool IsRecapping => _recapT >= 0f;
        /// <summary>이 눈의 상황 수</summary>
        public int SituationCount => _set != null ? _set.Situations.Length : 0;
        /// <summary>붙지 않는 조각끼리 부딪혀 튕길 때 알린다</summary>
        public event Action Rejected;

        void OnEnable() => Loc.LanguageChanged += RefreshTexts;

        void OnDisable() => Loc.LanguageChanged -= RefreshTexts;

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_hoverMaterial != null) Destroy(_hoverMaterial);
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
            TickHover(dt);
            TickMelt(dt);
            TickSentence(dt);
            TickRecap(dt);
            bool hidden = _groups.Exists(g => g.MeltT >= 0f) || _sentence != null;
            _othersAlpha = Mathf.MoveTowards(_othersAlpha, hidden ? 0f : 1f, dt / _othersFadeSeconds);
            Paint(dt);
        }

        /// <summary>
        /// 그 눈의 감각 조각들을 만들고 동공에서 퍼져 나오게 한다.
        /// set과 flags(상황 순서의 조각 플래그. 기억 문장의 이름과 글을 읽는다)를 사용하며, 조각 글 오브젝트, 묶음 목록, 퍼지는 시간을 새로 만든다.
        /// </summary>
        public void Show(SenseSet set, IReadOnlyList<string> flags)
        {
            _set = set;
            _flags = flags ?? Array.Empty<string>();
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
        /// 기억 문장이 다 맺힌 상황이 있으면 하나 꺼내 알려 준다.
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
        private TextMeshPro CreateText(int index) => CreateLabel($"감각 조각 {index + 1}", _fontSize, 0f, _sortingOrder);

        /// <summary>
        /// 이 오브젝트 아래에 가운데 맞춤 글 오브젝트를 만든다. 너비를 주면 그 너비에서 줄을 바꾼다.
        /// name, size(글 크기), width(줄바꿈 너비, 0이면 줄을 바꾸지 않는다), order(Sorting Order), _font, _material을 사용하며, 만든 글을 반환한다.
        /// </summary>
        private TextMeshPro CreateLabel(string name, float size, float width, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.font = _font;
            text.fontSharedMaterial = _material;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = width > 0f ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.richText = true;
            text.rectTransform.sizeDelta = new Vector2(width > 0f ? width : 4f, 1f);
            text.GetComponent<MeshRenderer>().sortingOrder = order;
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
            _hoverMaterial = new Material(_material);
        }

        /// <summary>
        /// 마우스가 올라간 묶음, 끄는 중이면 끄는 묶음의 그림자를 은은하게 짙고 넓게 하고, 벗어나면 원래 그림자로 돌린다. 다른 묶음으로 옮기면 새 묶음에서 다시 짙어진다.
        /// dt, 마우스 자리, Locked, 끄는 묶음, 가리킬 때 설정을 사용하며, _hovered, _hoverAmount, 가리킨 묶음 재질의 그림자 값을 바꾼다.
        /// </summary>
        private void TickHover(float dt)
        {
            if (_hoverMaterial == null) return;
            Mouse mouse = Mouse.current;
            Group target = null;
            if (mouse != null && !Locked && _appearT < 0f)
                target = _dragged ?? GroupAt(_camera.ScreenToWorldPoint(mouse.position.ReadValue()));
            if (target != null && target != _hovered)
            {
                _hovered = target;
                _hoverAmount = 0f;
            }
            _hoverAmount = Mathf.MoveTowards(_hoverAmount, target != null ? 1f : 0f, dt / _hoverFadeSeconds);
            if (target == null && _hoverAmount <= 0f) _hovered = null;
            float eased = _hoverAmount * _hoverAmount * (3f - 2f * _hoverAmount);
            _hoverMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, Color.Lerp(_shadowColor, _hoverShadowColor, eased));
            _hoverMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, Mathf.Lerp(_shadowSoftness, _hoverSoftness, eased));
            _hoverMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, Mathf.Lerp(_shadowDilate, _hoverDilate, eased));
        }

        /// <summary>
        /// 조각 글들을 현재 언어로 다시 쓴다. 감각은 이름 없이 글 색으로만 드러낸다.
        /// _set을 사용하며, 조각 글의 내용을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            if (_set == null) return;
            int i = 0;
            foreach (SenseSituation situation in _set.Situations)
                foreach (SensePiece piece in situation.Pieces)
                {
                    _texts[i].text = Strings.Scene(piece.Text);
                    _texts[i].ForceMeshUpdate();
                    i++;
                }
        }

        /// <summary>
        /// 조각의 감각에 정해 둔 글 색을 구한다.
        /// index(조각 번호)와 _set, _senseColors를 사용하며, 그 색(정해 두지 않았으면 _textColor)을 반환한다.
        /// </summary>
        private Color SenseColor(int index)
        {
            int sense = (int)SenseOf(index);
            return sense < _senseColors.Length ? _senseColors[sense] : _textColor;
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
        /// 눌린 자리에 있는 묶음을 찾는다. 합쳐지는 중인 묶음은 잡히지 않는다.
        /// 월드 좌표 world와 조각 글의 화면 범위, _pickMargin을 사용하며, 찾은 묶음(없으면 null)을 반환한다.
        /// </summary>
        private Group GroupAt(Vector3 world)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                if (group.MeltT >= 0f) continue;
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
        /// 놓은 묶음을 가장 가까운 묶음에 붙여 본다. 같은 상황이고 감각이 겹치지 않으면 붙고, 아니면 서로 튕긴다. 상황의 조각이 다 모이면 기억 문장으로 합쳐지기 시작한다.
        /// 놓은 묶음 dropped와 _mergeDistance를 사용하며, 묶음 목록과 묶음의 속도, 번쩍임을 바꾼다.
        /// </summary>
        private void Drop(Group dropped)
        {
            Group target = null;
            float best = _mergeDistance;
            foreach (Group group in _groups)
            {
                if (group == dropped || group.MeltT >= 0f) continue;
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
                target.MeltT = 0f;
                target.MeltFrom = target.Position;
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
                if (group == _dragged || group.MeltT >= 0f) continue;
                group.WanderAngle += UnityEngine.Random.Range(-_wander, _wander) * dt * 3f;
                Vector2 wander = new Vector2(Mathf.Cos(group.WanderAngle), Mathf.Sin(group.WanderAngle)) * _driftSpeed;

                Vector2 push = Vector2.zero;
                float radius = group.Position.magnitude;
                Vector2 outward = radius > 0.0001f ? group.Position / radius : Vector2.right;
                if (radius < _innerRadius) push += outward * (_innerRadius - radius) * 2f;
                if (radius > _outerRadius) push -= outward * (radius - _outerRadius) * 2f;
                foreach (Group other in _groups)
                {
                    if (other == group || other.MeltT >= 0f) continue;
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
        /// 다 모인 묶음을 잠깐 반짝이게 둔 뒤 가운데로 모으고, 글자가 빛으로 풀리는 동안 기억 문장을 맺기 시작한다. 글자가 다 풀리면 묶음을 지운다.
        /// dt와 모이는 시간, 풀리는 시간, 문장이 맺히기 시작하는 때의 설정을 사용하며, 묶음의 자리, 묶음 목록, 기억 문장을 바꾼다.
        /// </summary>
        private void TickMelt(float dt)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                if (group.MeltT < 0f) continue;
                group.MeltT += dt;
                float gather = GatherProgress(group);
                group.Position = Vector2.Lerp(group.MeltFrom, Vector2.zero, gather * gather * (3f - 2f * gather));
                if (!group.Formed && group.MeltT >= _absorbDelay + _absorbSeconds + _formDelay)
                {
                    group.Formed = true;
                    BeginSentence(_situationOf[group.Pieces[0]], MixColor(group));
                }
                if (!group.Formed || MeltProgress(group) < 1f) continue;
                _groups.RemoveAt(g);
                Destroy(group.Root.gameObject);
            }
        }

        /// <summary>
        /// 합쳐지는 묶음이 가운데로 모인 정도를 구한다.
        /// group의 MeltT, _absorbDelay, _absorbSeconds를 사용하며, 0(제자리)~1(가운데)을 반환한다.
        /// </summary>
        private float GatherProgress(Group group) => Mathf.Clamp01((group.MeltT - _absorbDelay) / _absorbSeconds);

        /// <summary>
        /// 합쳐지는 묶음의 글자가 빛으로 풀린 정도를 구한다.
        /// group의 MeltT, 모이는 시간과 _meltSeconds를 사용하며, 0(글자 그대로)~1(다 풀려 사라짐)을 반환한다.
        /// </summary>
        private float MeltProgress(Group group) => Mathf.Clamp01((group.MeltT - _absorbDelay - _absorbSeconds) / _meltSeconds);

        /// <summary>
        /// 묶음 조각들의 감각 색을 고르게 섞는다. 기억 문장은 이 색에서 시작해 문장 색으로 바뀐다.
        /// group의 조각들과 감각 색을 사용하며, 섞은 색을 반환한다.
        /// </summary>
        private Color MixColor(Group group)
        {
            Color sum = Color.clear;
            foreach (int piece in group.Pieces) sum += SenseColor(piece);
            return group.Pieces.Count > 0 ? sum / group.Pieces.Count : _sentenceColor;
        }

        /// <summary>
        /// 조각 글의 글자마다 제 감각 색을 띤 채 작아지며 가운데를 도는 소용돌이로 풀리고, 끝에 가까워질수록 옅어지게 한다.
        /// text, 조각 번호 piece, 풀린 정도 melt(0~1), 글 안에서 본 소용돌이 가운데 center, 소용돌이 설정을 사용하며, 글자의 꼭짓점과 진하기를 바꾼다.
        /// </summary>
        private void MeltLetters(TextMeshPro text, int piece, float melt, Vector2 center)
        {
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            float eased = melt * melt * (3f - 2f * melt);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, melt));
            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                float seed = piece * 13.1f + c * 7.7f;
                TMP_MeshInfo mesh = info.meshInfo[ch.materialReferenceIndex];
                Vector3 middle = (mesh.vertices[ch.vertexIndex] + mesh.vertices[ch.vertexIndex + 2]) * 0.5f;
                Vector2 from = (Vector2)middle - center;
                float radius = Mathf.Lerp(from.magnitude, _swirlRadius * Mathf.Lerp(0.35f, 1f, Mathf.PerlinNoise(seed, 0.7f)), eased);
                float angle = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg + _swirlTurns * 360f * melt * melt;
                Vector3 target = (Vector3)(center + (Vector2)Shapes.Polar(radius, angle));
                target.z = middle.z;
                float size = Mathf.Lerp(1f, 0.3f, eased);
                for (int v = 0; v < 4; v++)
                {
                    int k = ch.vertexIndex + v;
                    mesh.vertices[k] = target + (mesh.vertices[k] - middle) * size;
                    Color32 color = mesh.colors32[k];
                    color.a = (byte)(color.a * fade);
                    mesh.colors32[k] = color;
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 상황의 기억 문장 글 오브젝트를 만들고 맺히기 시작한다. 앞서 떠 있던 문장이 있으면 지운다.
        /// situation, 섞인 감각 색 mix, 그 상황의 조각 플래그와 기억 문장 설정을 사용하며, _sentence, _sentenceSituation, _formT, _mixColor, _sentenceDone, _foldT를 바꾼다.
        /// </summary>
        private void BeginSentence(int situation, Color mix)
        {
            if (_sentence != null) Destroy(_sentence.gameObject);
            _sentence = CreateLabel("기억 문장", _sentenceSize, _sentenceWidth, _sortingOrder + 1);
            _sentence.text = SentenceOf(situation);
            _sentence.transform.localPosition = _sentenceOffset;
            _sentence.color = _sentenceColor;
            _sentence.alpha = 0f;
            _sentenceSituation = situation;
            _mixColor = mix;
            _formT = 0f;
            _foldT = -1f;
            _sentenceDone = false;
        }

        /// <summary>
        /// 상황의 기억 문장 글을 구한다. 조각 플래그의 조사 글이다.
        /// situation과 _flags를 사용하며, 문장 글(조각이 없으면 빈 글)을 반환한다.
        /// </summary>
        private string SentenceOf(int situation)
        {
            string flag = situation >= 0 && situation < _flags.Count ? _flags[situation] : null;
            return Flags.TextOf(flag) ?? "";
        }

        /// <summary>
        /// 기억 문장을 앞 글자부터 맺고, 다 맺히면 그 상황을 푼 것으로 적는다. 넘긴 뒤에는 가운데로 접히며 사라진다.
        /// dt와 맺힘, 접힘 설정을 사용하며, 문장의 글자, 자리, 크기, 진하기와 _formT, _foldT, _sentenceDone, _solved, 모은 문장 글을 바꾼다.
        /// </summary>
        private void TickSentence(float dt)
        {
            if (_sentence == null) return;
            if (_foldT >= 0f)
            {
                _foldT += dt;
                float fold = Mathf.Clamp01(_foldT / _foldSeconds);
                float eased = fold * fold;
                _sentence.transform.localPosition = Vector2.Lerp(_sentenceOffset, Vector2.zero, eased);
                _sentence.transform.localScale = Vector3.one * Mathf.Max(0.001f, 1f - eased);
                _sentence.alpha = 1f - fold;
                if (fold < 1f) return;
                Destroy(_sentence.gameObject);
                _sentence = null;
                _foldT = -1f;
                return;
            }
            if (_sentenceDone) return;
            _formT += dt;
            float form = Mathf.Clamp01(_formT / _formSeconds);
            _sentence.color = _sentenceColor;
            if (form < 1f)
            {
                FormLetters(form);
                return;
            }
            _sentenceDone = true;
            _sentenceTexts.Add(SentenceOf(_sentenceSituation));
            _solved.Enqueue(_sentenceSituation);
        }

        /// <summary>
        /// 기억 문장의 글자마다 소용돌이 속 빛의 자리에서 작게 나타나 제자리로 모이고, 섞인 감각 색에서 문장 색으로 바뀌게 한다. 앞 글자부터 차례로 맺힌다.
        /// form(맺힌 정도 0~1), _formSpread, _mixColor, 소용돌이 설정을 사용하며, 문장 글자의 꼭짓점과 색을 바꾼다.
        /// </summary>
        private void FormLetters(float form)
        {
            _sentence.ForceMeshUpdate();
            TMP_TextInfo info = _sentence.textInfo;
            int count = info.characterCount;
            float spread = Mathf.Clamp(_formSpread, 0f, 0.95f);
            Vector2 center = -_sentenceOffset;
            for (int c = 0; c < count; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                float order = count > 1 ? (float)c / (count - 1) : 0f;
                float u = Mathf.Clamp01((form - order * spread) / (1f - spread));
                float eased = u * u * (3f - 2f * u);
                float seed = c * 5.3f + 91.7f;
                Vector2 swirl = center + (Vector2)Shapes.Polar(_swirlRadius * Mathf.Lerp(0.35f, 1f, Mathf.PerlinNoise(seed, 0.3f)), Mathf.PerlinNoise(0.9f, seed) * 720f + _swirlTurns * 360f);
                TMP_MeshInfo mesh = info.meshInfo[ch.materialReferenceIndex];
                Vector3 middle = (mesh.vertices[ch.vertexIndex] + mesh.vertices[ch.vertexIndex + 2]) * 0.5f;
                Vector3 place = Vector3.Lerp(new Vector3(swirl.x, swirl.y, middle.z), middle, eased);
                float size = Mathf.Lerp(0.3f, 1f, eased);
                Color tint = Color.Lerp(_mixColor, _sentenceColor, eased);
                byte alpha = (byte)(255f * Mathf.Clamp01(u * 3f));
                for (int v = 0; v < 4; v++)
                {
                    int k = ch.vertexIndex + v;
                    mesh.vertices[k] = place + (mesh.vertices[k] - middle) * size;
                    Color32 color = tint;
                    color.a = (byte)(mesh.colors32[k].a * alpha / 255);
                    mesh.colors32[k] = color;
                }
            }
            _sentence.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 다 맺혀 떠 있는 기억 문장을 가운데로 접으며 사라지게 한다. 문장이 다 맺히지 않았거나 이미 접히는 중이면 아무것도 하지 않는다.
        /// 입력값은 없으며, _foldT를 바꾼다.
        /// </summary>
        public void FoldSentence()
        {
            if (!IsSentenceShown) return;
            _foldT = 0f;
        }

        /// <summary>
        /// 이 눈에서 맺은 기억 문장들을 동공 둘레에 위에서부터 나란히 한 번 띄운다. 차례로 나타나 머문 뒤 함께 사라진다.
        /// 모은 문장 글과 다 찾은 뒤 설정을 사용하며, 모은 문장 글 오브젝트와 _recapT를 바꾼다.
        /// </summary>
        public void ShowRecap()
        {
            ClearRecap();
            float total = 0f;
            foreach (string sentence in _sentenceTexts)
            {
                TextMeshPro text = CreateLabel("모은 기억 문장", _recapSize, _sentenceWidth, _sortingOrder + 1);
                text.text = sentence;
                text.alpha = 0f;
                text.ForceMeshUpdate();
                _recap.Add(text);
                total += text.preferredHeight;
            }
            total += _recapSpacing * Mathf.Max(0, _recap.Count - 1);
            float y = total * 0.5f;
            foreach (TextMeshPro text in _recap)
            {
                float height = text.preferredHeight;
                text.transform.localPosition = new Vector3(0f, y - height * 0.5f, 0f);
                y -= height + _recapSpacing;
            }
            _recapT = _recap.Count > 0 ? 0f : -1f;
        }

        /// <summary>
        /// 모은 기억 문장들을 차례로 나타냈다가 머문 뒤 함께 옅어지게 하고, 다 사라지면 지운다.
        /// dt와 다 찾은 뒤 설정을 사용하며, 모은 문장 글의 진하기와 _recapT를 바꾼다.
        /// </summary>
        private void TickRecap(float dt)
        {
            if (_recapT < 0f) return;
            _recapT += dt;
            float end = Mathf.Max(0, _recap.Count - 1) * _recapStagger + _recapFadeSeconds + _recapHoldSeconds;
            float leave = Mathf.Clamp01((_recapT - end) / _recapFadeSeconds);
            for (int i = 0; i < _recap.Count; i++)
                _recap[i].alpha = Mathf.Clamp01((_recapT - i * _recapStagger) / _recapFadeSeconds) * (1f - leave);
            if (leave >= 1f) ClearRecap();
        }

        /// <summary>
        /// 띄운 모은 기억 문장들을 지운다.
        /// 입력값은 없으며, 모은 문장 글 오브젝트와 _recapT를 바꾼다.
        /// </summary>
        private void ClearRecap()
        {
            foreach (TextMeshPro text in _recap) Destroy(text.gameObject);
            _recap.Clear();
            _recapT = -1f;
        }

        /// <summary>
        /// 묶음과 조각 글을 지금 자리, 번쩍임, 나타남 정도에 맞게 그린다. 합쳐지는 묶음은 줄을 그대로 둔 채 글자를 빛으로 풀며, 나머지 묶음은 _othersAlpha만큼만 보인다.
        /// dt, 묶음 목록, 글 색 설정, _othersAlpha를 사용하며, 묶음과 조각 글의 자리, 색, 투명도, 글자 꼭짓점을 바꾼다.
        /// </summary>
        private void Paint(float dt)
        {
            float alpha = _appearT >= 0f ? Mathf.Clamp01(_appearT * 1.5f) : 1f;
            foreach (Group group in _groups)
            {
                group.Flash = Mathf.Max(0f, group.Flash - dt / _flashSeconds);
                bool melting = group.MeltT >= 0f;
                // 다 모인 묶음은 가운데로 모이기 전까지 붙을 때의 색으로 빛난다.
                float flash = melting ? 1f - GatherProgress(group) : group.Flash;
                float melt = melting ? MeltProgress(group) : 0f;
                float lineHeight = _lineHeight;
                group.Root.localPosition = group.Position;
                float top = (group.Pieces.Count - 1) * lineHeight * 0.5f;
                for (int i = 0; i < group.Pieces.Count; i++)
                {
                    TextMeshPro text = _texts[group.Pieces[i]];
                    text.transform.localPosition = new Vector3(0f, top - i * lineHeight, 0f);
                    Material material = group == _hovered ? _hoverMaterial : _material;
                    if (text.fontSharedMaterial != material) text.fontSharedMaterial = material;
                    Color color = Color.Lerp(SenseColor(group.Pieces[i]), group.FlashColor, flash);
                    color.a = alpha * (melting ? 1f : _othersAlpha);
                    text.enabled = color.a > 0f && melt < 1f;
                    // 색을 바꾸면 글 그림을 다시 만들므로, 색을 먼저 칠한 뒤 글자 꼭짓점을 옮긴다.
                    text.color = color;
                    if (melt > 0f && text.enabled) MeltLetters(text, group.Pieces[i], melt, -(Vector2)text.transform.localPosition);
                }
            }
        }
    }
}
