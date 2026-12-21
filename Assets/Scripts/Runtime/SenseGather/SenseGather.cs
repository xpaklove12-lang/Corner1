using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 기계눈 하나의 감각 조각들을 홍채 위에 띄우고, 플레이어가 끌어 합치게 한다. 같은 상황의 조각끼리만 붙고, 같은 감각이나 다른 상황의 조각은 튕겨 나간다.
    /// 상황 하나의 조각이 다 모이면 그 묶음이 붙인 자리에서 글자마다 감각 색의 빛으로 풀려 사라진다. 그동안 다른 조각들은 투명해진다.
    /// 다 풀리면 받아 가는 쪽이 TakeSolved로 어느 상황을 어디서 풀었는지 알아 가 그 자리에 조각과 기억 문장(조사 글)을 잇는다.
    /// 묶음마다 글 아래에 작은 빛 구슬이 있어, 구슬(또는 글)을 잡아 끌고 구슬끼리 가까이 놓으면 붙여 본다.
    /// 조각과 구슬은 이 오브젝트 아래에 글 오브젝트와 스프라이트로 만들고, 모양은 이 컴포넌트의 Inspector 값으로 정한다.
    /// </summary>
    public class SenseGather : MonoBehaviour
    {
        // 조각 하나 또는 붙은 조각들. 함께 떠다니고 함께 끌린다.
        private class Group
        {
            public Transform Root;
            // 묶음의 자리에 놓이는 빛 구슬. 글은 그 위에 쌓인다.
            public SpriteRenderer Orb;
            public readonly List<int> Pieces = new List<int>();
            public Vector2 Position;
            public Vector2 Velocity;
            public Vector2 Home;
            public float WanderAngle;
            public float Flash;
            public Color FlashColor;
            // 빛으로 풀리기 시작한 뒤 지난 시간(음수면 풀리는 중 아님)과, 풀린 빛이 모여드는 자리
            public float MeltT = -1f;
            public Vector2 MergePoint;
            // 받아 가는 쪽에 푼 것으로 넘겼는지
            public bool Handed;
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
        [Tooltip("다 모인 묶음이 붙인 자리에서 반짝인 뒤 빛으로 풀리기 시작하기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _absorbDelay = 0.6f;

        [Header("빛으로 풀림")]
        [Tooltip("모인 조각의 글자들이 감각 색의 빛으로 풀리며 소용돌이치는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _meltSeconds = 1.2f;
        [Tooltip("풀린 빛이 도는 소용돌이의 반지름")]
        [SerializeField, Min(0f)] private float _swirlRadius = 0.9f;
        [Tooltip("풀린 빛이 소용돌이에서 도는 바퀴 수")]
        [SerializeField, Min(0f)] private float _swirlTurns = 0.8f;
        [Tooltip("풀린 빛이 한 점으로 모여들기 시작하는 때 (풀린 정도 0~1)")]
        [SerializeField, Range(0f, 1f)] private float _convergeFrom = 0.4f;
        [Tooltip("풀린 빛이 모여드는 자리가 눈 가운데에서 벗어날 수 있는 가장 먼 거리. 그 자리에서 조각이 맺히고 마음의 목소리가 맴돌므로, 목소리가 판독기 창 밖으로 나가지 않게 안쪽으로 당긴다")]
        [SerializeField, Min(0f)] private float _mergeReach = 0.6f;
        [Tooltip("그 자리에 조각이 맺히기 시작하는 때 (풀린 정도 0~1). 빛이 다 모이기 전에 조각이 자라기 시작해 하나로 이어져 보이게 한다")]
        [SerializeField, Range(0f, 1f)] private float _handOffAt = 0.65f;
        [Tooltip("풀리는 동안과 조사 글을 읽는 동안 다른 조각들이 투명해지거나 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _othersFadeSeconds = 0.4f;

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

        [Header("빛 구슬")]
        [Tooltip("빛 구슬 스프라이트에 쓸 재질. 투명도를 그대로 그리는 Sprite-Unlit-Default를 건다")]
        [SerializeField] private Material _orbMaterial;
        [Tooltip("글 아래 빛 구슬의 지름. 구슬을 잡아 끌어 다른 구슬에 가져가면 붙여 본다")]
        [SerializeField, Min(0.01f)] private float _orbSize = 0.5f;
        [Tooltip("구슬 가운데에서 맨 아래 글 줄 가운데까지의 높이")]
        [SerializeField, Min(0f)] private float _orbGap = 0.4f;
        [Tooltip("구슬을 잡을 수 있는 반지름")]
        [SerializeField, Min(0.01f)] private float _orbPickRadius = 0.35f;
        [Tooltip("구슬의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _orbAlpha = 0.9f;
        [Tooltip("구슬이 숨 쉬듯 커졌다 작아지는 정도")]
        [SerializeField, Range(0f, 0.5f)] private float _orbPulse = 0.08f;
        [Tooltip("가리키거나 끄는 구슬이 커지는 배율")]
        [SerializeField, Min(1f)] private float _orbHoverScale = 1.35f;
        [Tooltip("구슬 그림의 한 변 화소 수. 실행할 때 둥근 빛을 그려 쓴다")]
        [SerializeField, Min(8)] private int _orbPixels = 64;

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
        private Texture2D _orbTexture;
        private Sprite _orbSprite;
        // 가리킨 묶음의 글이 쓰는 재질, 가리킨 묶음, 그 그림자가 짙어진 정도
        private Material _hoverMaterial;
        private Group _hovered;
        private float _hoverAmount;
        private float _appearT = -1f;
        private Group _dragged;
        private Vector2 _grabOffset;
        // 다 풀린 상황과 풀린 자리(월드 좌표)
        private readonly Queue<(int situation, Vector3 at)> _solved = new Queue<(int situation, Vector3 at)>();
        // 다른 조각들이 보이는 정도 (0 투명 ~ 1 보임)
        private float _othersAlpha = 1f;

        /// <summary>마우스를 받지 않을지. 화면이 바뀌거나 상황이 드러나는 동안 켠다</summary>
        public bool Locked { get; set; }
        /// <summary>조각이 퍼지는 중이거나, 다 모인 묶음이 빛으로 풀리는 중인지</summary>
        public bool IsBusy => _appearT >= 0f || _groups.Exists(g => g.MeltT >= 0f);
        /// <summary>다른 조각들을 투명하게 둘지. 조사 글을 읽는 동안 받아 가는 쪽이 켠다</summary>
        public bool Dimmed { get; set; }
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
            if (_orbSprite != null) Destroy(_orbSprite);
            if (_orbTexture != null) Destroy(_orbTexture);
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
            bool hidden = _groups.Exists(g => g.MeltT >= 0f) || Dimmed;
            _othersAlpha = Mathf.MoveTowards(_othersAlpha, hidden ? 0f : 1f, dt / _othersFadeSeconds);
            Paint(dt);
        }

        /// <summary>
        /// 그 눈의 감각 조각들과 묶음마다의 빛 구슬을 만들고 동공에서 퍼져 나오게 한다.
        /// set을 사용하며, 조각 글 오브젝트, 구슬, 묶음 목록, 퍼지는 시간을 새로 만든다.
        /// </summary>
        public void Show(SenseSet set)
        {
            _set = set;
            EnsureMaterial();
            EnsureOrbSprite();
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
                group.Orb = CreateOrb(group.Root);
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
        /// 빛으로 다 풀린 상황이 있으면 하나 꺼내 알려 준다.
        /// _solved를 사용하며, 상황 번호를 situation에, 풀린 자리(월드 좌표)를 at에 쓰고 꺼냈으면 true를 반환한다.
        /// </summary>
        public bool TakeSolved(out int situation, out Vector3 at)
        {
            situation = -1;
            at = transform.position;
            if (_solved.Count == 0) return false;
            (situation, at) = _solved.Dequeue();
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
        /// 묶음 아래에 빛 구슬 스프라이트를 만든다. 글보다 한 단계 뒤에 그린다.
        /// parent(묶음), _orbSprite, _orbMaterial, _sortingOrder를 사용하며, 만든 구슬을 반환한다.
        /// </summary>
        private SpriteRenderer CreateOrb(Transform parent)
        {
            var go = new GameObject("빛 구슬");
            go.transform.SetParent(parent, false);
            SpriteRenderer orb = go.AddComponent<SpriteRenderer>();
            orb.sprite = _orbSprite;
            orb.sharedMaterial = _orbMaterial;
            orb.sortingOrder = _sortingOrder - 1;
            return orb;
        }

        /// <summary>
        /// 가운데가 밝고 가장자리로 갈수록 옅어지는 둥근 빛 그림을 한 번 그린다. 크기 1의 흰 그림이고 색은 구슬마다 입힌다.
        /// _orbPixels를 사용하며, _orbTexture와 _orbSprite를 만든다.
        /// </summary>
        private void EnsureOrbSprite()
        {
            if (_orbSprite != null) return;
            int size = _orbPixels;
            _orbTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                    // 또렷한 속과 넓게 번지는 빛을 겹친다.
                    float core = 1f - Mathf.SmoothStep(0.25f, 0.4f, r);
                    float glow = Mathf.Exp(-r * r * 6f) * (1f - Mathf.SmoothStep(0.85f, 1f, r));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core + glow * 0.6f));
                }
            _orbTexture.SetPixels32(pixels);
            _orbTexture.Apply(false);
            _orbSprite = Sprite.Create(_orbTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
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
        /// 눌린 자리에 있는 묶음을 찾는다. 빛 구슬을 먼저 보고, 없으면 조각 글을 본다. 합쳐지는 중인 묶음은 잡히지 않는다.
        /// 월드 좌표 world, 구슬 자리와 _orbPickRadius, 조각 글의 화면 범위와 _pickMargin을 사용하며, 찾은 묶음(없으면 null)을 반환한다.
        /// </summary>
        private Group GroupAt(Vector3 world)
        {
            Vector2 local = transform.InverseTransformPoint(world);
            for (int g = _groups.Count - 1; g >= 0; g--)
                if (_groups[g].MeltT < 0f && Vector2.Distance(local, _groups[g].Position) <= _orbPickRadius) return _groups[g];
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
        /// 놓은 묶음을 빛 구슬이 가장 가까운 묶음에 붙여 본다. 같은 상황이고 감각이 겹치지 않으면 붙고, 아니면 서로 튕긴다. 상황의 조각이 다 모이면 기억 문장으로 합쳐지기 시작한다.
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
                target.MergePoint = Vector2.ClampMagnitude(target.Position, _mergeReach);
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
        /// 다 모인 묶음을 붙인 자리에서 잠깐 반짝이게 둔 뒤 글자를 빛으로 풀어 모이는 자리로 소용돌이쳐 모은다.
        /// 다 모이기 전(_handOffAt)에 그 상황과 모이는 자리를 푼 것으로 적어 조각이 맺히기 시작하게 하고, 다 풀리면 묶음을 지운다.
        /// dt와 기다리는 시간, 풀리는 시간, _handOffAt을 사용하며, 묶음 목록과 _solved를 바꾼다.
        /// </summary>
        private void TickMelt(float dt)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                if (group.MeltT < 0f) continue;
                group.MeltT += dt;
                float melt = MeltProgress(group);
                if (!group.Handed && melt >= _handOffAt)
                {
                    group.Handed = true;
                    _solved.Enqueue((_situationOf[group.Pieces[0]], transform.TransformPoint(group.MergePoint)));
                }
                if (melt < 1f) continue;
                _groups.RemoveAt(g);
                Destroy(group.Root.gameObject);
            }
        }

        /// <summary>
        /// 합쳐지는 묶음의 글자가 빛으로 풀린 정도를 구한다.
        /// group의 MeltT, 기다리는 시간과 _meltSeconds를 사용하며, 0(글자 그대로)~1(다 풀려 사라짐)을 반환한다.
        /// </summary>
        private float MeltProgress(Group group) => Mathf.Clamp01((group.MeltT - _absorbDelay) / _meltSeconds);

        /// <summary>
        /// 조각 글의 글자마다 제 감각 색을 띤 채 작아지며 가운데를 도는 소용돌이로 풀리고, _convergeFrom부터는 가운데 한 점으로 모여들며 옅어지게 한다.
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
                // 소용돌이가 끝으로 갈수록 반지름을 줄여 조각이 맺히는 한 점으로 모은다.
                radius *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_convergeFrom, 1f, melt));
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
        /// 묶음과 빛 구슬, 조각 글을 지금 자리, 번쩍임, 나타남 정도에 맞게 그린다. 합쳐지는 묶음은 줄을 그대로 둔 채 글자를 빛으로 풀며, 나머지 묶음은 _othersAlpha만큼만 보인다.
        /// dt, 묶음 목록, 글 색 설정, _othersAlpha를 사용하며, 묶음과 조각 글의 자리, 색, 투명도, 글자 꼭짓점을 바꾼다.
        /// </summary>
        private void Paint(float dt)
        {
            float alpha = _appearT >= 0f ? Mathf.Clamp01(_appearT * 1.5f) : 1f;
            foreach (Group group in _groups)
            {
                group.Flash = Mathf.Max(0f, group.Flash - dt / _flashSeconds);
                bool melting = group.MeltT >= 0f;
                // 다 모인 묶음은 빛으로 풀리기 전까지 붙을 때의 색으로 빛나고, 풀리며 그 빛이 옅어진다.
                float flash = melting ? 1f - MeltProgress(group) : group.Flash;
                float melt = melting ? MeltProgress(group) : 0f;
                float lineHeight = _lineHeight;
                group.Root.localPosition = group.Position;
                PaintOrb(group, flash, melt, alpha);
                // 글은 구슬 위로 쌓고, 맨 아래 줄이 구슬에서 _orbGap만큼 떨어지게 한다.
                float top = _orbGap + (group.Pieces.Count - 1) * lineHeight;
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
                    if (melt > 0f && text.enabled) MeltLetters(text, group.Pieces[i], melt, group.MergePoint - group.Position - (Vector2)text.transform.localPosition);
                }
            }
        }

        /// <summary>
        /// 묶음의 빛 구슬을 그린다. 색은 묶음에 든 감각 색을 섞은 것이고, 숨 쉬듯 크기가 바뀌며 가리키면 커진다. 빛으로 풀리는 동안 옅어진다.
        /// group, 번쩍임 flash, 풀린 정도 melt, 나타남 정도 alpha, 구슬 설정과 가리킨 정도, _othersAlpha를 사용하며, 구슬의 색과 크기를 바꾼다.
        /// </summary>
        private void PaintOrb(Group group, float flash, float melt, float alpha)
        {
            Color mix = Color.clear;
            foreach (int piece in group.Pieces) mix += SenseColor(piece);
            mix /= group.Pieces.Count;
            Color color = Color.Lerp(mix, group.FlashColor, flash);
            color.a = alpha * _orbAlpha * (group.MeltT >= 0f ? 1f - melt : _othersAlpha);
            group.Orb.color = color;
            group.Orb.enabled = color.a > 0f;
            float hover = group == _hovered ? _hoverAmount * _hoverAmount * (3f - 2f * _hoverAmount) : 0f;
            float pulse = 1f + _orbPulse * Mathf.Sin(Time.time * 2.4f + group.WanderAngle);
            group.Orb.transform.localScale = Vector3.one * (_orbSize * pulse * Mathf.Lerp(1f, _orbHoverScale, hover));
        }
    }
}
