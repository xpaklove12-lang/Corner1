using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>동공에서 밀려나오는 고리 벽을 틈으로 피하며 안으로 들어간다.</summary>
    public class EyeTunnel : MonoBehaviour
    {
        private const int ARC_SEGMENTS = 72;

        [Header("벽")]
        [SerializeField] private LineRenderer[] _walls;
        [SerializeField] private float _pupilRadius = 0.35f;
        [SerializeField] private float _outerRadius = 3.1f;
        [Tooltip("벽이 동공에서 바깥까지 가는 데 걸리는 시간")]
        [SerializeField] private float _travelSeconds = 5f;
        [Tooltip("벽과 벽 사이의 시간")]
        [SerializeField] private float _spawnSeconds = 1.6f;
        [Tooltip("틈의 각도")]
        [SerializeField, Range(20f, 180f)] private float _gapDegrees = 75f;
        [Tooltip("앞 벽의 틈에서 다음 틈이 벗어날 수 있는 최대 각도")]
        [SerializeField, Range(0f, 180f)] private float _gapShiftDegrees = 130f;
        [Tooltip("가운데에서 가장자리로 갈수록 벽이 빨라지는 정도. 1이면 같은 속도")]
        [SerializeField, Range(1f, 3f)] private float _perspective = 1.7f;
        [SerializeField] private float _wallWidth = 0.14f;
        [SerializeField] private Color _wallColor = new Color(0.85f, 0.8f, 0.75f, 1f);

        [Header("시선 점")]
        [SerializeField] private Transform _gaze;
        [SerializeField] private float _turnDegreesPerSecond = 160f;

        [Header("들어가기")]
        [Tooltip("시선 점이 출발하는 동공에서의 거리. 밀려도 이보다 뒤로 가지 않는다")]
        [SerializeField] private float _startRadius = 2.6f;
        [Tooltip("이 거리까지 들어오면 성공")]
        [SerializeField] private float _goalRadius = 0.7f;
        [Tooltip("저절로 안쪽으로 가는 빠르기")]
        [SerializeField] private float _approachPerSecond = 0.08f;

        [Header("깊이")]
        [SerializeField] private LineRenderer _background;
        [SerializeField] private Color _shallowColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color _deepColor = new Color(0f, 0f, 0f, 0.8f);
        [SerializeField] private LineRenderer _pupil;
        [Tooltip("성공 거리 앞까지 들어왔을 때의 동공 반지름")]
        [SerializeField] private float _deepPupilRadius = 0.55f;
        [SerializeField] private float _arriveSeconds = 1.5f;

        [Header("밀림")]
        [Tooltip("벽에 닿았을 때 바깥으로 밀리는 거리")]
        [SerializeField] private float _pushDistance = 0.35f;
        [Tooltip("밀리는 데 걸리는 시간. 이 동안 붉어지고 흔들린다")]
        [SerializeField] private float _pushSeconds = 0.35f;
        [SerializeField] private float _shakeAmount = 0.08f;
        [SerializeField] private Color _hitColor = new Color(0.9f, 0.2f, 0.2f, 1f);

        // 벽마다 동공(0)에서 바깥(1)까지 간 정도와 틈의 가운데 각도. 진행도가 음수면 아직 나오지 않은 벽이다.
        private float[] _progress;
        private float[] _gapAngles;
        private bool[] _judged;
        private Vector3 _origin;
        private float _gazeAngle = 270f;
        private float _lastGap = 270f;
        private float _spawnTimer;
        private float _pushTimer;
        private float _arrive;
        private float _gazeRadius;
        // 마지막으로 닿은 벽. 밀리는 동안 이 벽만 붉게 그린다.
        private int _hitWall = -1;

        void Awake()
        {
            _progress = new float[_walls.Length];
            _gapAngles = new float[_walls.Length];
            _judged = new bool[_walls.Length];
            _origin = transform.localPosition;
            Restart();
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
            if (_gazeRadius <= _goalRadius) Arrive();
            else
            {
                Turn(kb);
                Approach();
                MoveWalls();
                ShowDepth();
            }
            _gaze.localPosition = Shapes.Polar(_gazeRadius, _gazeAngle);
        }

        /// <summary>
        /// 좌우 키로 시선 점을 동공 둘레에서 돌린다. 화면 아래쪽에서 오른쪽 키가 오른쪽으로 간다.
        /// kb를 사용하며, _gazeAngle을 바꾼다.
        /// </summary>
        private void Turn(Keyboard kb)
        {
            if (kb == null) return;
            float input = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input += 1f;
            _gazeAngle = Mathf.Repeat(_gazeAngle + input * _turnDegreesPerSecond * Time.deltaTime, 360f);
        }

        /// <summary>
        /// 시선 점을 안쪽으로 보낸다. 벽에 닿은 직후에는 바깥으로 민다.
        /// 지난 시간을 사용하며, _gazeRadius와 _pushTimer, 흔들림을 바꾼다.
        /// </summary>
        private void Approach()
        {
            bool pushed = _pushTimer > 0f;
            _pushTimer = Mathf.Max(0f, _pushTimer - Time.deltaTime);
            float move = pushed ? _pushDistance / _pushSeconds : -_approachPerSecond;
            _gazeRadius = Mathf.Min(_startRadius, _gazeRadius + move * Time.deltaTime);

            Vector2 shake = pushed ? Random.insideUnitCircle * _shakeAmount : Vector2.zero;
            transform.localPosition = _origin + (Vector3)shake;
        }

        /// <summary>
        /// 벽을 새로 내보내고 바깥으로 민다.
        /// 지난 시간을 사용하며, 벽의 진행도와 모양을 바꾼다.
        /// </summary>
        private void MoveWalls()
        {
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f) Spawn();

            for (int i = 0; i < _walls.Length; i++)
            {
                if (_progress[i] < 0f) continue;
                _progress[i] += Time.deltaTime / _travelSeconds;
                if (_progress[i] > 1f)
                {
                    Hide(i);
                    continue;
                }
                float radius = RadiusAt(_progress[i]);
                if (!_judged[i] && radius >= _gazeRadius) Judge(i);
                Draw(i, radius, i == _hitWall && _pushTimer > 0f);
            }
        }

        /// <summary>
        /// 쉬고 있는 벽 하나를 동공에서 내보낸다.
        /// 앞 벽의 틈 각도를 사용하며, 벽의 진행도와 틈, 다음 생성 시각을 바꾼다.
        /// </summary>
        private void Spawn()
        {
            for (int i = 0; i < _walls.Length; i++)
            {
                if (_progress[i] >= 0f) continue;
                _lastGap = Mathf.Repeat(_lastGap + Random.Range(-_gapShiftDegrees, _gapShiftDegrees), 360f);
                _gapAngles[i] = _lastGap;
                _progress[i] = 0f;
                _judged[i] = false;
                _spawnTimer = _spawnSeconds;
                _walls[i].enabled = true;
                return;
            }
        }

        /// <summary>
        /// 벽이 시선 점을 지날 때 틈에 있었는지 본다.
        /// 벽 번호 index와 시선 각도를 사용하며, 닿았으면 밀림을 시작한다.
        /// </summary>
        private void Judge(int index)
        {
            _judged[index] = true;
            if (Mathf.Abs(Mathf.DeltaAngle(_gazeAngle, _gapAngles[index])) <= _gapDegrees * 0.5f) return;
            _hitWall = index;
            _pushTimer = _pushSeconds;
        }

        /// <summary>
        /// 진행도를 화면의 반지름으로 바꾼다.
        /// progress를 사용하며, 동공과 바깥 사이의 반지름을 반환한다.
        /// </summary>
        private float RadiusAt(float progress) => Mathf.Lerp(_pupilRadius, _outerRadius, Mathf.Pow(progress, _perspective));

        /// <summary>
        /// 틈이 있는 고리 하나를 그린다. 동공 가까이에서는 가늘고 옅다.
        /// 벽 번호 index, radius, pushed를 사용하며, 그 벽의 점과 굵기, 색을 바꾼다.
        /// </summary>
        private void Draw(int index, float radius, bool pushed)
        {
            LineRenderer wall = _walls[index];
            float near = Mathf.InverseLerp(_pupilRadius, _outerRadius, radius);
            float start = _gapAngles[index] + _gapDegrees * 0.5f;
            Shapes.SetArc(wall, radius, start, start + 360f - _gapDegrees, ARC_SEGMENTS);
            wall.widthMultiplier = _wallWidth * Mathf.Lerp(0.3f, 1.4f, near);
            Color color = pushed ? _hitColor : _wallColor;
            // 지나간 벽과 막 나온 벽은 옅게 해 다가오는 벽이 눈에 띄게 한다.
            color.a *= Mathf.Clamp01(near * 5f + 0.15f) * (_judged[index] && !pushed ? 0.3f : 1f);
            Shapes.SetColor(wall, color);
        }

        /// <summary>
        /// 벽 하나를 치운다.
        /// 벽 번호 index를 사용하며, 진행도를 -1로 하고 선을 끈다.
        /// </summary>
        private void Hide(int index)
        {
            _progress[index] = -1f;
            _walls[index].enabled = false;
        }

        /// <summary>
        /// 들어온 거리를 홍채 어둠과 동공 크기에 반영한다.
        /// _gazeRadius를 사용하며, 바탕색과 동공 크기를 바꾼다.
        /// </summary>
        private void ShowDepth()
        {
            float depth = Mathf.InverseLerp(_startRadius, _goalRadius, _gazeRadius);
            Shapes.SetColor(_background, Color.Lerp(_shallowColor, _deepColor, depth));
            Shapes.SetBlob(_pupil, Mathf.Lerp(_pupilRadius, _deepPupilRadius, depth) * 2f);
        }

        /// <summary>
        /// 벽을 치우고 동공이 눈을 채우게 한다.
        /// 지난 시간을 사용하며, _arrive와 동공 크기를 바꾼다.
        /// </summary>
        private void Arrive()
        {
            if (_arrive == 0f)
            {
                for (int i = 0; i < _walls.Length; i++) Hide(i);
                transform.localPosition = _origin;
                _gaze.gameObject.SetActive(false);
            }
            _arrive = Mathf.Min(1f, _arrive + Time.deltaTime / _arriveSeconds);
            Shapes.SetBlob(_pupil, Mathf.Lerp(_deepPupilRadius, _outerRadius, Mathf.SmoothStep(0f, 1f, _arrive)) * 2f);
        }

        /// <summary>
        /// 처음 상태로 되돌린다.
        /// 입력값은 없으며, 벽과 시선 위치, 홍채 어둠, 동공 크기를 초기화한다.
        /// </summary>
        private void Restart()
        {
            for (int i = 0; i < _walls.Length; i++) Hide(i);
            _gazeRadius = _startRadius;
            _hitWall = -1;
            _spawnTimer = 0f;
            _pushTimer = 0f;
            _arrive = 0f;
            _gazeAngle = 270f;
            _lastGap = 270f;
            transform.localPosition = _origin;
            _gaze.gameObject.SetActive(true);
            _gaze.localPosition = Shapes.Polar(_gazeRadius, _gazeAngle);
            ShowDepth();
        }
    }
}
