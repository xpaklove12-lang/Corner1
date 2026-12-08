using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 눈의 검은자위 안으로 속마음 같은 글을 옆으로 지나가게 한다.
    /// 원형 마스크 칸을 매 프레임 검은자위 자리와 크기에 맞추고, 그 안에서 미리 둔 글 칸들을 돌려 쓴다.
    /// 지나가는 글을 누르면 노랗게 변해 살짝 위로 밀린 뒤, 누른 자리부터 글자가 가루로 부서져 사라진다.
    /// 가끔 섞여 나오는 주요 기억 문장은 누르면 가루가 되지 않고 주요 기억 칸으로 날아가, 상대에게 던질 질문으로 바뀐다.
    /// 질문을 던지는 대화 중에는 글을 누르지 않는다.
    /// </summary>
    public class ThoughtDrift : MonoBehaviour
    {
        /// <summary>
        /// 지나가는 글 칸 하나의 상태. 자리와 속도는 검은자위 지름을 1로 잰 값이다.
        /// </summary>
        private class Drifter
        {
            public TMP_Text Label;
            public Color BaseColor;
            public bool Active;
            public int KeyIndex = -1;
            public float X;
            public float Y;
            public float Speed;
            public float SizeRatio;
            public float HalfWidth;
            public float Alpha;
            public float Age;
            public float Lifetime;
            public bool Hitting;
            public float HitAge;
            public float HitStartY;
            public bool Dissolving;
            public float DissolveAge;
            public float DissolveDuration;
            public float OriginX;
            public bool Collecting;
            public float CollectAge;
            public Vector2 CollectFrom;
            public float CollectFromScale;
        }

        private const int HEIGHT_TRIES = 16;
        private const int PLACE_TRIES = 12;
        private const float KEY_RETRY_SECONDS = 0.5f;

        [Header("연결")]
        [Tooltip("검은자위를 그리는 눈")]
        [SerializeField] private EyeVisual _eye;
        [Tooltip("눈을 비추는 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("검은자위에 맞춰 옮기는 원형 마스크 칸. 글 칸들의 부모")]
        [SerializeField] private RectTransform _area;
        [Tooltip("돌려 쓰는 글 칸들. 동시에 지나갈 수 있는 글 수가 된다")]
        [SerializeField] private TMP_Text[] _labels;
        [Tooltip("누른 글을 가루로 그리는 그래픽. 마스크 칸 안에 둔다")]
        [SerializeField] private WordDust _dust;
        [Tooltip("주요 기억으로 분류된 문장을 모으는 칸")]
        [SerializeField] private KeyMemoryPanel _memoryPanel;
        [Tooltip("질문을 던지는 대화. 대화 중에는 글을 누르지 않는다")]
        [SerializeField] private PeekTalk _talk;

        [Header("문구")]
        [Tooltip("무작위로 골라 띄우는 속마음 글")]
        [SerializeField, SceneText] private string[] _thoughts;

        [Header("주요 기억")]
        [Tooltip("다른 글과 똑같이 보이며 가끔 섞여 나오는 주요 기억 문장과 그 질문, 대답. 누르면 주요 기억으로 분류해 질문으로 바꾼다")]
        [SerializeField] private KeyMemory[] _keyMemories;
        [Tooltip("다음 주요 기억 문장이 섞여 나오기까지의 최소, 최대 시간(초)")]
        [SerializeField] private Vector2 _keyIntervalRange = new Vector2(5f, 9f);
        [Tooltip("누른 주요 기억 문장이 주요 기억 칸까지 날아가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _collectDuration = 0.8f;

        [Header("나타나는 간격")]
        [Tooltip("다음 글이 나타나기까지의 최소, 최대 시간(초)")]
        [SerializeField] private Vector2 _intervalRange = new Vector2(0.13f, 0.37f);

        [Header("움직임")]
        [Tooltip("옆으로 지나가는 최소, 최대 속도 (검은자위 지름/초)")]
        [SerializeField] private Vector2 _speedRange = new Vector2(0.08f, 0.25f);
        [Tooltip("지나가는 높이 범위 (검은자위 아래 0 ~ 위 1)")]
        [SerializeField] private Vector2 _heightRange = new Vector2(0.05f, 0.95f);
        [Tooltip("높이마다 동시에 떠 있는 글 수를 고르게 맞춘다. 끄면 가운데 글이 더 오래 남아 가운데로 몰려 보인다")]
        [SerializeField] private bool _evenDensity = true;
        [Tooltip("지나가는 글끼리 겹치지 않게 자리를 고른다. 빈자리가 없으면 그 차례에는 글을 띄우지 않는다")]
        [SerializeField] private bool _avoidOverlap = true;
        [Tooltip("겹침을 볼 때 줄 높이 배율 (글 크기에 대한 비율). 클수록 위아래로 더 떨어진다")]
        [SerializeField, Min(0.5f)] private float _lineGap = 1.15f;
        [Tooltip("겹침을 볼 때 같은 줄 글 사이에 남길 가로 틈 (검은자위 지름 비율)")]
        [SerializeField, Min(0f)] private float _wordGap = 0.03f;

        [Header("모양")]
        [Tooltip("글 크기 최소, 최대 (검은자위 지름에 대한 비율)")]
        [SerializeField] private Vector2 _sizeRange = new Vector2(0.05f, 0.1f);
        [Tooltip("원 가장자리 높이에서의 글 크기 배율. 원이 좁은 높이일수록 이 값 쪽으로 작아져 덜 잘린다 (1이면 줄이지 않음)")]
        [SerializeField, Range(0.1f, 1f)] private float _edgeSizeScale = 0.6f;
        [Tooltip("가장 진할 때의 투명도 최소, 최대 (0 ~ 1)")]
        [SerializeField] private Vector2 _alphaRange = new Vector2(0.35f, 0.8f);
        [Tooltip("처음과 끝에 서서히 나타나고 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeTime = 1f;

        [Header("누를 때")]
        [Tooltip("누른 글이 바뀌는 색")]
        [SerializeField] private Color _hitColor = new Color(1f, 0.86f, 0.2f, 1f);
        [Tooltip("누른 글이 위로 밀리는 거리 (글자 높이에 대한 비율)")]
        [SerializeField] private float _hitRise = 0.8f;
        [Tooltip("누른 글이 밀려 올라가는 동안 커지는 비율")]
        [SerializeField, Min(0f)] private float _hitScale = 1.12f;
        [Tooltip("노랗게 변해 밀려 올라간 뒤 가루가 되기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hitDuration = 0.22f;

        [Header("대화 중")]
        [Tooltip("질문을 던지는 대화 중 지나가는 글의 투명도 배율. 대화 칸에 가려지는 글이 눈에 덜 띄게 한다")]
        [SerializeField, Range(0f, 1f)] private float _talkDim = 0.3f;
        [Tooltip("대화를 시작하고 끝낼 때 글이 흐려지고 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _talkDimTime = 0.3f;

        private Drifter[] _drifters;
        private float _nextSpawnTimer;
        private int _lastIndex = -1;
        private float _diameter;
        private Canvas _rootCanvas;
        private float _nextKeyTimer;
        private bool[] _collected;
        private float _talkBlend;

        void Awake()
        {
            _rootCanvas = _area.GetComponentInParent<Canvas>().rootCanvas;
            _drifters = new Drifter[_labels.Length];
            for (int i = 0; i < _labels.Length; i++)
            {
                _drifters[i] = new Drifter { Label = _labels[i], BaseColor = _labels[i].color };
                _labels[i].gameObject.SetActive(false);
            }
            _nextSpawnTimer = Random.Range(0f, _intervalRange.x);
            _nextKeyTimer = Random.Range(_keyIntervalRange.x, _keyIntervalRange.y);
            _collected = new bool[_keyMemories.Length];
        }

        void LateUpdate()
        {
            FitAreaToIris();
            HandleClick();

            float dt = Time.deltaTime;
            _nextSpawnTimer -= dt;
            if (_nextSpawnTimer <= 0f)
            {
                if (_thoughts.Length > 0) TrySpawn(-1);
                _nextSpawnTimer = Random.Range(_intervalRange.x, _intervalRange.y);
            }

            _nextKeyTimer -= dt;
            if (_nextKeyTimer <= 0f)
            {
                int key = PickKeyIndex();
                // 겹치지 않는 자리가 없어 못 띄웠으면 잠깐 뒤 다시 해 본다.
                bool spawned = key < 0 || TrySpawn(key);
                _nextKeyTimer = spawned ? Random.Range(_keyIntervalRange.x, _keyIntervalRange.y) : KEY_RETRY_SECONDS;
            }

            // 눈이 감기거나 대화 중이면 글도 그만큼 흐려진다.
            _talkBlend = Mathf.MoveTowards(_talkBlend, _talk.BlocksClick ? 1f : 0f, dt / _talkDimTime);
            float open = (1f - _eye.Closed) * Mathf.Lerp(1f, _talkDim, _talkBlend);
            for (int i = 0; i < _drifters.Length; i++)
            {
                if (!_drifters[i].Active) continue;
                if (_drifters[i].Hitting) TickHit(_drifters[i], dt);
                else if (_drifters[i].Collecting) TickCollect(_drifters[i], dt);
                else if (_drifters[i].Dissolving) TickDissolve(_drifters[i], dt);
                else Tick(_drifters[i], dt, open);
            }
        }

        /// <summary>
        /// 원형 마스크 칸을 화면에 보이는 검은자위 자리와 크기에 맞춘다.
        /// _eye의 중심과 IrisRadius, _worldCamera, 캔버스 카메라를 사용하며, _area의 자리와 크기, _diameter를 바꾼다.
        /// </summary>
        private void FitAreaToIris()
        {
            Transform eye = _eye.transform;
            Vector3 center = eye.position;
            Vector3 edge = center + eye.TransformVector(new Vector3(_eye.IrisRadius, 0f, 0f));

            RectTransform parent = (RectTransform)_area.parent;
            Camera uiCamera = _rootCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, _worldCamera.WorldToScreenPoint(center), uiCamera, out Vector2 localCenter);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, _worldCamera.WorldToScreenPoint(edge), uiCamera, out Vector2 localEdge);

            _diameter = Vector2.Distance(localCenter, localEdge) * 2f;
            // 마스크 칸은 부모 가운데에 앵커를 둔다.
            _area.anchoredPosition = localCenter - parent.rect.center;
            _area.sizeDelta = new Vector2(_diameter, _diameter);
        }

        /// <summary>
        /// 쉬는 글 칸 하나에 새 글을 정해 검은자위 한쪽 밖에서 출발시킨다. 이미 지나가는 글과 겹치지 않는 높이와 방향을 찾는다.
        /// keyIndex(주요 기억 문장 번호, 일반 글이면 -1), _thoughts와 _keyMemories, 범위 값들, _diameter를 사용하며,
        /// 고른 Drifter의 상태와 글 칸의 글을 바꾼다. 띄웠으면 참을, 쉬는 칸이나 겹치지 않는 자리가 없으면 거짓을 반환한다.
        /// </summary>
        private bool TrySpawn(int keyIndex)
        {
            if (_diameter <= 0f) return false;

            Drifter drifter = FindIdle();
            if (drifter == null) return false;

            // 주요 기억 문장도 일반 글과 같은 모양과 움직임으로 섞어 보낸다.
            TMP_Text label = drifter.Label;
            label.text = Strings.Scene(keyIndex >= 0 ? _keyMemories[keyIndex].Memory : _thoughts[PickIndex()]);
            float baseSize = Random.Range(_sizeRange.x, _sizeRange.y);
            label.fontSize = baseSize * _diameter;
            label.color = drifter.BaseColor;
            label.maskable = true;
            label.rectTransform.localScale = Vector3.one;
            label.alpha = 0f;
            // 꺼진 글 칸은 글 폭을 재지 못하므로 투명하게 켜 두고 잰다.
            label.gameObject.SetActive(true);
            // 글 폭은 글 크기에 비례하므로, 지름 비율 글 크기 1당 반폭으로 재 둔다.
            float halfWidthPerSize = label.GetPreferredValues().x * 0.5f / _diameter / baseSize;

            for (int i = 0; i < PLACE_TRIES; i++)
            {
                // 원 밖에서 들어와 반대쪽 원 밖으로 나가도록 출발점과 끝점을 정한다.
                float y = PickHeight(baseSize, halfWidthPerSize);
                float size = baseSize * SizeScaleAt(y);
                float halfWidth = halfWidthPerSize * size;
                float reach = HalfChord(y) + halfWidth;
                float direction = Random.value < 0.5f ? -1f : 1f;
                float speed = direction * Random.Range(_speedRange.x, _speedRange.y);
                float lifetime = 2f * reach / Mathf.Abs(speed);
                if (_avoidOverlap && Collides(-direction * reach, y, speed, size, halfWidth, lifetime)) continue;

                drifter.KeyIndex = keyIndex;
                drifter.X = -direction * reach;
                drifter.Y = y;
                drifter.SizeRatio = size;
                drifter.HalfWidth = halfWidth;
                drifter.Speed = speed;
                drifter.Lifetime = lifetime;
                drifter.Alpha = Random.Range(_alphaRange.x, _alphaRange.y);
                drifter.Age = 0f;
                drifter.Hitting = false;
                drifter.Dissolving = false;
                drifter.Collecting = false;
                drifter.Active = true;
                Place(drifter);
                return true;
            }

            label.gameObject.SetActive(false);
            return false;
        }

        /// <summary>
        /// 새 글이 지금 지나가는 글과 같은 줄에서 부딪히거나 겹치는지 본다. 두 글 모두 곧게 같은 속도로 가므로,
        /// 두 글 사이 거리는 시간에 대해 직선이고 처음과 끝만 보면 된다.
        /// x, y, speed, size, halfWidth, lifetime(새 글의 출발 자리와 움직임, 크기, 반폭, 머무는 시간), _drifters, _lineGap, _wordGap을 사용하며,
        /// 겹치는 글이 있으면 참을 반환한다. 눌려서 떠오르거나 부서지거나 모이는 글은 보지 않는다.
        /// </summary>
        private bool Collides(float x, float y, float speed, float size, float halfWidth, float lifetime)
        {
            for (int i = 0; i < _drifters.Length; i++)
            {
                Drifter other = _drifters[i];
                if (!other.Active || other.Hitting || other.Dissolving || other.Collecting) continue;
                if (Mathf.Abs(other.Y - y) >= (other.SizeRatio + size) * 0.5f * _lineGap) continue;

                float time = Mathf.Min(other.Lifetime - other.Age, lifetime);
                float gap = other.HalfWidth + halfWidth + _wordGap;
                float start = x - other.X;
                float end = start + (speed - other.Speed) * time;
                // 처음과 끝의 앞뒤가 바뀌면 그 사이에 지나쳐 겹친다.
                if (Mathf.Sign(start) != Mathf.Sign(end)) return true;
                if (Mathf.Min(Mathf.Abs(start), Mathf.Abs(end)) < gap) return true;
            }
            return false;
        }

        /// <summary>
        /// 글이 지나갈 높이를 고른다. 고르게 맞추기가 켜져 있으면, 지나는 거리가 짧아 금방 사라지는 높이를 그만큼 더 자주 고른다.
        /// baseSize(지름 비율 글 크기), halfWidthPerSize(글 크기 1당 반폭), _heightRange, _evenDensity를 사용하며,
        /// 검은자위 중심에서 잰 높이(지름 비율, -0.5 ~ 0.5)를 반환한다.
        /// </summary>
        private float PickHeight(float baseSize, float halfWidthPerSize)
        {
            float low = _heightRange.x - 0.5f;
            float high = _heightRange.y - 0.5f;
            float y = Random.Range(low, high);
            if (!_evenDensity) return y;

            // 범위에서 중심과 가장 먼 높이가 가장 빨리 지나가므로, 그 거리에 대한 비로 받아들인다.
            float farthest = Mathf.Max(Mathf.Abs(low), Mathf.Abs(high));
            float shortest = ReachAt(farthest, baseSize, halfWidthPerSize);
            for (int i = 0; i < HEIGHT_TRIES; i++)
            {
                if (Random.value * ReachAt(y, baseSize, halfWidthPerSize) <= shortest) return y;
                y = Random.Range(low, high);
            }
            return y;
        }

        /// <summary>
        /// 높이 y에서 글이 원 밖에서 원 밖까지 지나가는 거리의 절반을 구한다.
        /// y, baseSize, halfWidthPerSize, 높이별 글 크기 배율을 사용하며, 지름 비율 거리를 반환한다.
        /// </summary>
        private float ReachAt(float y, float baseSize, float halfWidthPerSize)
        {
            return HalfChord(y) + halfWidthPerSize * baseSize * SizeScaleAt(y);
        }

        /// <summary>
        /// 높이 y에서의 글 크기 배율을 구한다. 원이 좁은 높이일수록 _edgeSizeScale 쪽으로 작아진다.
        /// y와 _edgeSizeScale을 사용하며, 배율을 반환한다.
        /// </summary>
        private float SizeScaleAt(float y)
        {
            return Mathf.Lerp(_edgeSizeScale, 1f, HalfChord(y) / 0.5f);
        }

        /// <summary>
        /// 지름 1인 원에서 중심으로부터 높이 y인 가로줄의 반 길이를 구한다.
        /// y를 사용하며, 반 길이를 반환한다.
        /// </summary>
        private static float HalfChord(float y)
        {
            return Mathf.Sqrt(Mathf.Max(0f, 0.25f - y * y));
        }

        /// <summary>
        /// 지나가는 글 하나를 옮기고 투명도를 정한다.
        /// drifter, dt, open(눈이 뜬 정도와 대화 중 흐림을 곱한 배율), _fadeTime을 사용하며, 글 칸의 자리와 투명도를 바꾸고 반대쪽을 지나면 글 칸을 끈다.
        /// </summary>
        private void Tick(Drifter drifter, float dt, float open)
        {
            drifter.Age += dt;
            drifter.X += drifter.Speed * dt;
            if (drifter.Age >= drifter.Lifetime)
            {
                drifter.Active = false;
                drifter.Label.gameObject.SetActive(false);
                return;
            }

            float fadeIn = drifter.Age / _fadeTime;
            float fadeOut = (drifter.Lifetime - drifter.Age) / _fadeTime;
            float t = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
            drifter.Label.alpha = drifter.Alpha * Mathf.SmoothStep(0f, 1f, t) * open;
            Place(drifter);
        }

        /// <summary>
        /// 이번 프레임에 누른 자리에 지나가는 글이 있으면 그 글을 맞은 상태로 만든다.
        /// 마우스 자리, 화면 틀, 검은자위 원, 글 칸마다의 글 범위를 사용하며, 맞은 글 하나의 상태를 바꾼다.
        /// 검은자위 밖이나 화면 틀 밖을 누르면 아무것도 하지 않는다.
        /// </summary>
        private void HandleClick()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || _talk.BlocksClick) return;

            Vector2 screen = mouse.position.ReadValue();
            if (!CameraAspectFit.InFrame(screen)) return;

            Camera uiCamera = _rootCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, uiCamera, out Vector2 inArea);
            if (inArea.magnitude > _diameter * 0.5f) return;

            // 나중 칸이 위에 그려지므로 뒤에서부터 찾는다.
            for (int i = _drifters.Length - 1; i >= 0; i--)
            {
                Drifter drifter = _drifters[i];
                if (!drifter.Active || drifter.Hitting || drifter.Dissolving || drifter.Collecting) continue;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(drifter.Label.rectTransform, screen, uiCamera, out Vector2 local);
                Bounds bounds = drifter.Label.textBounds;
                if (local.x < bounds.min.x || local.x > bounds.max.x || local.y < bounds.min.y || local.y > bounds.max.y) continue;

                Hit(drifter, local.x);
                return;
            }
        }

        /// <summary>
        /// 누른 글을 노랗게 바꾸고 위로 밀려 올라가기 시작하게 한다. 이때부터 글은 검은자위 밖 흰자위 위에도 보인다.
        /// drifter, originX(누른 자리, 글 칸 기준 가로 좌표), _hitColor를 사용하며, 글 칸의 색과 마스크 적용, drifter의 맞은 상태를 바꾼다.
        /// </summary>
        private void Hit(Drifter drifter, float originX)
        {
            drifter.Hitting = true;
            drifter.HitAge = 0f;
            drifter.HitStartY = drifter.Y;
            drifter.OriginX = originX;
            drifter.Label.color = _hitColor;
            drifter.Label.maskable = false;
        }

        /// <summary>
        /// 맞은 글을 흘려보내며 위로 밀어 올리고 조금 키운다. 다 올라가면 주요 기억 문장은 모으기를, 일반 글은 가루로 부수기를 시작한다.
        /// drifter, dt, _hitRise, _hitScale, _hitDuration을 사용하며, 글 칸의 자리와 크기 배율을 바꾼다.
        /// </summary>
        private void TickHit(Drifter drifter, float dt)
        {
            drifter.HitAge += dt;
            drifter.X += drifter.Speed * dt;

            // 처음에 빠르게 밀려 올라가고 끝에서 멈추듯 느려진다.
            float t = Mathf.Clamp01(drifter.HitAge / _hitDuration);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            drifter.Y = drifter.HitStartY + _hitRise * drifter.SizeRatio * ease;

            RectTransform rt = drifter.Label.rectTransform;
            rt.localScale = Vector3.one * Mathf.Lerp(1f, _hitScale, ease);
            rt.anchoredPosition = new Vector2(drifter.X, drifter.Y) * _diameter;

            if (t >= 1f)
            {
                drifter.Hitting = false;
                if (drifter.KeyIndex >= 0) StartCollect(drifter);
                else Dissolve(drifter, drifter.OriginX);
            }
        }

        /// <summary>
        /// 주요 기억 문장을 주요 기억 칸으로 날려 보내기 시작한다.
        /// drifter의 지금 자리와 크기 배율을 사용하며, drifter의 모으기 상태를 정한다.
        /// </summary>
        private void StartCollect(Drifter drifter)
        {
            RectTransform rt = drifter.Label.rectTransform;
            drifter.Collecting = true;
            drifter.CollectAge = 0f;
            drifter.CollectFrom = rt.anchoredPosition;
            drifter.CollectFromScale = rt.localScale.x;
        }

        /// <summary>
        /// 주요 기억 문장을 주요 기억 칸의 다음 줄로 옮기며 그 줄의 글 크기로 맞춘다. 닿으면 그 주요 기억을 칸에 넘긴다.
        /// drifter, dt, _collectDuration, _memoryPanel의 다음 줄을 사용하며, 글 칸의 자리와 크기, 투명도를 바꾸고
        /// 다 닿으면 글 칸을 끄고 _collected와 주요 기억 칸을 바꾼다.
        /// </summary>
        private void TickCollect(Drifter drifter, float dt)
        {
            TMP_Text label = drifter.Label;
            RectTransform rt = label.rectTransform;
            TMP_Text entry = _memoryPanel.NextEntry;

            drifter.CollectAge += dt;
            float t = Mathf.Clamp01(drifter.CollectAge / _collectDuration);
            float ease = t * t * (3f - 2f * t);

            // 글 칸은 마스크 칸 가운데에 앵커를 두므로 줄의 중심을 마스크 칸 기준 자리로 바꾼다.
            RectTransform slot = entry.rectTransform;
            Vector2 target = _area.InverseTransformPoint(slot.TransformPoint(slot.rect.center));
            rt.anchoredPosition = Vector2.Lerp(drifter.CollectFrom, target, ease);

            float targetScale = entry.fontSize * slot.lossyScale.x / (label.fontSize * _area.lossyScale.x);
            rt.localScale = Vector3.one * Mathf.Lerp(drifter.CollectFromScale, targetScale, ease);

            if (t >= 1f)
            {
                _collected[drifter.KeyIndex] = true;
                _memoryPanel.Add(_keyMemories[drifter.KeyIndex]);
                drifter.Active = false;
                drifter.Collecting = false;
                label.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 글 하나를 누른 자리부터 가루로 부수기 시작한다.
        /// drifter와 originX(누른 자리, 글 칸 기준 가로 좌표), _dust의 부서지는 속도를 사용하며,
        /// drifter의 부서짐 상태를 정하고 _dust에 가루를 만든다.
        /// </summary>
        private void Dissolve(Drifter drifter, float originX)
        {
            TMP_Text label = drifter.Label;
            label.ForceMeshUpdate();

            float far = 0f;
            TMP_TextInfo info = label.textInfo;
            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;
                far = Mathf.Max(far, Mathf.Abs(CharCenterX(ch) - originX));
            }

            drifter.Dissolving = true;
            drifter.DissolveAge = 0f;
            drifter.OriginX = originX;
            drifter.DissolveDuration = far / (_dust.WaveSpeed * label.fontSize);
            _dust.Burst(label, originX, new Vector2(drifter.Speed * _diameter, 0f));
        }

        /// <summary>
        /// 부서지는 글을 계속 흘려보내며, 부서짐이 지나간 글자를 지운다.
        /// drifter, dt, _dust의 부서지는 속도를 사용하며, 글 칸의 자리와 글자 정점 색을 바꾸고 다 부서지면 글 칸을 끈다.
        /// </summary>
        private void TickDissolve(Drifter drifter, float dt)
        {
            TMP_Text label = drifter.Label;
            drifter.DissolveAge += dt;
            drifter.X += drifter.Speed * dt;
            if (drifter.DissolveAge > drifter.DissolveDuration)
            {
                drifter.Active = false;
                drifter.Dissolving = false;
                label.gameObject.SetActive(false);
                return;
            }

            // 글 크기와 투명도를 건드리면 글 메시가 다시 만들어지므로 자리만 옮긴다.
            label.rectTransform.anchoredPosition = new Vector2(drifter.X, drifter.Y) * _diameter;

            float reach = drifter.DissolveAge * _dust.WaveSpeed * label.fontSize;
            TMP_TextInfo info = label.textInfo;
            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible || Mathf.Abs(CharCenterX(ch) - drifter.OriginX) > reach) continue;

                Color32[] colors = info.meshInfo[ch.materialReferenceIndex].colors32;
                for (int v = 0; v < 4; v++) colors[ch.vertexIndex + v].a = 0;
            }
            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 글자 하나의 가로 중심을 구한다.
        /// ch의 왼쪽 아래와 오른쪽 위 자리를 사용하며, 글 칸 기준 가로 좌표를 반환한다.
        /// </summary>
        private static float CharCenterX(TMP_CharacterInfo ch)
        {
            return (ch.bottomLeft.x + ch.topRight.x) * 0.5f;
        }

        /// <summary>
        /// 지름 비율로 잰 자리와 크기를 지금 검은자위 크기에 맞춰 글 칸에 적용한다.
        /// drifter의 X, Y, SizeRatio와 _diameter를 사용하며, 글 칸의 자리와 글 크기를 바꾼다.
        /// </summary>
        private void Place(Drifter drifter)
        {
            drifter.Label.fontSize = drifter.SizeRatio * _diameter;
            drifter.Label.rectTransform.anchoredPosition = new Vector2(drifter.X, drifter.Y) * _diameter;
        }

        /// <summary>
        /// 지금 쉬고 있는 글 칸을 찾는다.
        /// _drifters를 사용하며, 쉬는 칸을 반환하고 없으면 null을 반환한다.
        /// </summary>
        private Drifter FindIdle()
        {
            for (int i = 0; i < _drifters.Length; i++)
            {
                if (!_drifters[i].Active) return _drifters[i];
            }
            return null;
        }

        /// <summary>
        /// 아직 모으지 않았고 지금 화면에 떠 있지 않은 주요 기억 문장 하나를 무작위로 고른다.
        /// _keyMemories, _collected, _drifters를 사용하며, 고른 번호를 반환하고 없으면 -1을 반환한다.
        /// </summary>
        private int PickKeyIndex()
        {
            int pick = -1;
            int seen = 0;
            for (int k = 0; k < _keyMemories.Length; k++)
            {
                if (_collected[k] || IsKeyOnScreen(k)) continue;
                // 후보를 하나씩 보며 같은 확률로 고른다.
                seen++;
                if (Random.Range(0, seen) == 0) pick = k;
            }
            return pick;
        }

        /// <summary>
        /// 주요 기억 문장 하나가 지금 떠 있는지 본다.
        /// key와 _drifters를 사용하며, 떠 있으면 참을 반환한다.
        /// </summary>
        private bool IsKeyOnScreen(int key)
        {
            for (int i = 0; i < _drifters.Length; i++)
            {
                if (_drifters[i].Active && _drifters[i].KeyIndex == key) return true;
            }
            return false;
        }

        /// <summary>
        /// 바로 앞에 나온 글과 다른 문구 번호를 무작위로 고른다.
        /// _thoughts 길이와 _lastIndex를 사용하며, 고른 번호를 반환하고 _lastIndex에 저장한다.
        /// </summary>
        private int PickIndex()
        {
            int index = Random.Range(0, _thoughts.Length);
            if (_thoughts.Length > 1 && index == _lastIndex)
                index = (index + Random.Range(1, _thoughts.Length)) % _thoughts.Length;
            _lastIndex = index;
            return index;
        }
    }
}
