using System;
using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 내담자가 들켰다고 느껴 동요하는 눈. 홍채가 붉게 물들며 눈이 살짝씩 흔들리고, 말을 켜 두었으면 눈 안에 부정적인 말이 하나씩 붉게 생겨나 떨며 쌓인다.
    /// Begin으로 시작하고 Stop으로 말을 숨기며 홍채 색과 흔든 자리를 되돌린다. 글 칸은 씬에 둔 UI를 참조만 한다.
    /// </summary>
    public class EyePanic : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("동요 문구(@panic)를 읽는 Game 공통 표와 문서 이름. 비우면 아래 인스펙터의 말을 쓴다")]
        [SerializeField, InspectorName("대사 문서")] private GameDataTable _dialogueCsv;
        [Tooltip("눈 안의 자리와 크기를 알려 주는 링 미로")]
        [SerializeField] private RingMaze _maze;
        [Tooltip("눈을 비추는 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("홍채를 붉게 물들일 눈 그림")]
        [SerializeField] private EyeVisual _eye;
        [Tooltip("함께 흔들 오브젝트들. 눈 그림과 링 미로처럼 겹쳐 보이는 것을 모두 넣어야 어긋나지 않는다")]
        [SerializeField] private Transform[] _shakeTargets;
        [Tooltip("부정적인 말을 보이는 글 칸들. 이 수만큼 말이 쌓인다")]
        [SerializeField] private TMP_Text[] _labels;

        [Header("말")]
        [Tooltip("동요하는 동안 부정적인 말을 띄울지. 끄면 홍채 물듦과 흔들림만 보인다")]
        [SerializeField] private bool _showWords;
        [Tooltip("눈 안에 생겨나는 부정적인 말. 차례로 쓰고, 모자라면 처음부터 다시 쓴다")]
        [SerializeField, SceneText] private string[] _words = { "들켰어", "어쩌지?", "다 끝이야", "안 돼", "왜 알았지?", "숨겨야 해", "들키면 안 됐는데", "아니야", "다 망쳤어", "그만해", "도망쳐", "어떡해" };
        [Tooltip("말의 색")]
        [SerializeField] private Color _wordColor = new Color(1f, 0.2f, 0.18f, 0.95f);
        [Tooltip("다음 말이 생겨나기까지의 간격(초)")]
        [SerializeField, Min(0.01f)] private float _spawnInterval = 0.12f;
        [Tooltip("말이 생겨나며 커지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.18f;
        [Tooltip("말이 생겨날 때 잠깐 커지는 배율")]
        [SerializeField, Min(1f)] private float _popScale = 1.6f;
        [Tooltip("말이 놓이는 안쪽 반지름 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _innerRadius = 0.2f;
        [Tooltip("말이 놓이는 바깥 반지름 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _outerRadius = 0.95f;
        [Tooltip("말 크기의 최소와 최대 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField] private Vector2 _wordSize = new Vector2(0.06f, 0.11f);
        [Tooltip("말이 기우는 최대 각도(도)")]
        [SerializeField, Range(0f, 45f)] private float _wordTilt = 15f;
        [Tooltip("말이 떠는 폭 (미로 바깥 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _wordShake = 0.012f;
        [Tooltip("말의 진하기가 깜빡이는 폭 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _wordFlicker = 0.35f;

        [Header("눈")]
        [Tooltip("홍채를 물들이는 색. 알파가 물드는 정도다")]
        [SerializeField] private Color _irisTint = new Color(0.85f, 0.08f, 0.08f, 0.75f);
        [Tooltip("홍채가 다 물들기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _tintSeconds = 0.8f;
        [Tooltip("눈이 흔들리는 폭(월드 단위)")]
        [SerializeField, Min(0f)] private float _shakeAmount = 0.015f;
        [Tooltip("눈이 흔들리는 빠르기")]
        [SerializeField, Min(0f)] private float _shakeSpeed = 9f;

        private RectTransform _root;
        private Canvas _canvas;
        // 동요가 시작된 뒤 지난 시간(음수면 동요하지 않음)과 생겨난 말 수
        private float _t = -1f;
        private int _spawned;
        // 말 칸마다 생겨난 시각, 자리(미로 바깥 반지름에 대한 비율), 크기, 기울기
        private float[] _bornAt;
        private Vector2[] _spots;
        private float[] _sizes;
        private float[] _tilts;
        // 동요 전의 홍채 색과 흔들 오브젝트들의 자리
        private Color _savedTint;
        private Vector3[] _basePositions;
        // 이번 동요에서 쓰는 말 목록 (CSV 우선, 없으면 인스펙터 _words)
        private string[] _activeWords;

        /// <summary>동요하는 중인지</summary>
        public bool IsActive => _t >= 0f;

        void Awake()
        {
            _root = (RectTransform)_labels[0].rectTransform.parent;
            _canvas = _root.GetComponentInParent<Canvas>();
            _bornAt = new float[_labels.Length];
            _spots = new Vector2[_labels.Length];
            _sizes = new float[_labels.Length];
            _tilts = new float[_labels.Length];
            _basePositions = new Vector3[_shakeTargets.Length];
            foreach (TMP_Text label in _labels) label.enabled = false;
        }

        void LateUpdate()
        {
            if (!IsActive) return;
            _t += Time.deltaTime;
            while (_showWords && _spawned < _labels.Length && _t >= _spawned * _spawnInterval) Spawn(_spawned++);
            _eye.EmotionTint = Color.Lerp(_savedTint, _irisTint, Mathf.SmoothStep(0f, 1f, _t / _tintSeconds));
            Shake();
            PlaceWords();
        }

        /// <summary>
        /// 동요를 시작한다. 이미 동요하는 중이면 아무것도 하지 않는다.
        /// 지금 홍채 색과 흔들 오브젝트들의 자리를 기억하며, _t, _spawned, 말 칸을 바꾼다.
        /// </summary>
        public void Begin()
        {
            if (IsActive) return;
            _activeWords = LoadWords();
            _savedTint = _eye.EmotionTint;
            for (int i = 0; i < _shakeTargets.Length; i++) _basePositions[i] = _shakeTargets[i].localPosition;
            _t = 0f;
            _spawned = 0;
        }

        /// <summary>
        /// 동요에 쓸 말 목록을 구한다. 대사 CSV의 @panic 줄이 있으면 그 줄들을 쓰고, 없으면 인스펙터의 _words를 쓴다.
        /// _dialogueCsv와 _words를 사용하며, 말 배열을 반환한다.
        /// </summary>
        private string[] LoadWords()
        {
            if (_dialogueCsv?.IsAssigned == true)
            {
                string raw = EndingScript.Get(_dialogueCsv)?.Text(EndingScript.Panic);
                if (!string.IsNullOrEmpty(raw))
                {
                    var list = new List<string>();
                    foreach (string line in raw.Split('\n'))
                    {
                        string trimmed = line.Trim();
                        if (trimmed.Length > 0) list.Add(trimmed);
                    }
                    if (list.Count > 0) return list.ToArray();
                }
            }
            return _words != null && _words.Length > 0 ? _words : Array.Empty<string>();
        }

        /// <summary>
        /// 동요를 멈춘다. 말을 숨기고 홍채 색과 흔든 오브젝트들의 자리를 동요 전으로 되돌린다. 동요하는 중이 아니면 아무것도 하지 않는다.
        /// 기억해 둔 홍채 색과 자리를 사용하며, _t, 말 칸의 보이는지, 홍채 색, 흔들 오브젝트들의 자리를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (!IsActive) return;
            _t = -1f;
            foreach (TMP_Text label in _labels) label.enabled = false;
            _eye.EmotionTint = _savedTint;
            for (int i = 0; i < _shakeTargets.Length; i++) _shakeTargets[i].localPosition = _basePositions[i];
        }

        /// <summary>
        /// 말 칸 하나에 다음 말을 정하고, 눈 안의 빈 듯한 자리와 크기, 기울기를 고른다.
        /// index, _words, 반지름과 크기 설정을 사용하며, 그 칸의 글과 _bornAt, _spots, _sizes, _tilts를 바꾼다.
        /// </summary>
        private void Spawn(int index)
        {
            TMP_Text label = _labels[index];
            string[] words = _activeWords != null && _activeWords.Length > 0 ? _activeWords : _words;
            label.text = words != null && words.Length > 0 ? Strings.Scene(words[index % words.Length]) : "";
            // 원을 나눠 차례로 돌아가며 놓아, 말이 한쪽에 몰리지 않게 한다.
            float angle = index * 137.5f + UnityEngine.Random.Range(-20f, 20f);
            float radius = Mathf.Lerp(_innerRadius, _outerRadius, Mathf.Sqrt(UnityEngine.Random.value));
            _spots[index] = Shapes.Polar(radius, angle);
            _sizes[index] = UnityEngine.Random.Range(_wordSize.x, _wordSize.y);
            _tilts[index] = UnityEngine.Random.Range(-_wordTilt, _wordTilt);
            _bornAt[index] = _t;
            label.enabled = true;
        }

        /// <summary>
        /// 생겨난 말들을 눈 안 자리에 놓고 떨게 하며, 생겨날 때 커졌다 돌아오고 진하기가 깜빡이게 한다.
        /// 미로의 자리와 바깥 반지름, 말 칸마다 정한 자리와 크기, 말 설정을 사용하며, 말 칸의 자리, 크기, 기울기, 색을 바꾼다.
        /// </summary>
        private void PlaceWords()
        {
            Transform maze = _maze.transform;
            Vector2 pupil = ToCanvas(maze.position);
            float unit = Vector2.Distance(pupil, ToCanvas(maze.position + maze.TransformVector(Vector3.right * _maze.MazeOuterRadius)));
            for (int i = 0; i < _spawned; i++)
            {
                TMP_Text label = _labels[i];
                float age = _t - _bornAt[i];
                float pop = Mathf.Clamp01(age / _popSeconds);
                Vector2 jitter = new Vector2(Mathf.PerlinNoise(_t * 20f, i * 3.7f) - 0.5f, Mathf.PerlinNoise(i * 6.1f, _t * 20f) - 0.5f) * 2f * _wordShake * unit;
                label.rectTransform.anchoredPosition = pupil + _spots[i] * unit + jitter;
                label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _tilts[i]);
                label.rectTransform.localScale = Vector3.one * Mathf.Lerp(_popScale, 1f, 1f - (1f - pop) * (1f - pop));
                label.fontSize = _sizes[i] * unit;
                Color color = _wordColor;
                color.a *= pop * (1f - _wordFlicker * Mathf.PerlinNoise(_t * 6f, i * 2.3f));
                label.color = color;
            }
        }

        /// <summary>
        /// 흔들 오브젝트들을 기억해 둔 자리에서 같은 만큼 살짝씩 흔든다. 같은 만큼 옮겨 눈 그림과 미로가 어긋나지 않는다.
        /// _t, _shakeAmount, _shakeSpeed, 기억해 둔 자리를 사용하며, 흔들 오브젝트들의 자리를 바꾼다.
        /// </summary>
        private void Shake()
        {
            float grow = Mathf.SmoothStep(0f, 1f, _t / _tintSeconds);
            Vector3 offset = new Vector3(Mathf.PerlinNoise(_t * _shakeSpeed, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, _t * _shakeSpeed) - 0.5f, 0f) * 2f * _shakeAmount * grow;
            for (int i = 0; i < _shakeTargets.Length; i++) _shakeTargets[i].localPosition = _basePositions[i] + offset;
        }

        /// <summary>
        /// 월드 좌표를 글 칸들이 놓인 캔버스의 가운데 기준 자리로 바꾼다.
        /// world, _worldCamera, 캔버스 카메라를 사용하며, 캔버스 좌표를 반환한다.
        /// </summary>
        private Vector2 ToCanvas(Vector3 world)
        {
            Vector2 screen = _worldCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _canvas.worldCamera, out Vector2 local);
            return local - _root.rect.center;
        }
    }
}
