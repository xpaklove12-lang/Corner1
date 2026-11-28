using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 묶음(홍채 바탕, 테두리, 미로, 동공)을 흰자 안에서 천천히 떠돌게 한다.
    /// Play를 시작할 때 놓인 자리가 홍채 자리이고, 떠돌기는 그 자리를 기준으로 움직인다.
    /// 홍채 중심은 흰자 윤곽 안에 머물고, 눈을 깜빡이는 동안에는 멈춘다.
    /// </summary>
    public class IrisDrift : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeVisual _eye;

        [Header("떠돌기")]
        [Tooltip("켜면 홍채가 홍채 자리 주변을 천천히 떠돈다")]
        [SerializeField] private bool _driftEnabled;
        [Tooltip("홍채 자리에서 좌우, 위아래로 떠도는 최대 거리")]
        [SerializeField] private Vector2 _driftRange = new Vector2(1f, 0.6f);
        [Tooltip("떠도는 빠르기. 작을수록 느리게 움직인다")]
        [SerializeField, Min(0f)] private float _driftSpeed = 0.15f;
        [Tooltip("눈마다 다른 움직임을 내는 잡음 시작값")]
        [SerializeField] private float _noiseSeed;

        private Vector3 _restPosition;
        private float _driftTime;

        public bool DriftEnabled { get => _driftEnabled; set => _driftEnabled = value; }

        void OnEnable()
        {
            _restPosition = transform.localPosition;
            _driftTime = 0f;
        }

        void OnDisable()
        {
            transform.localPosition = _restPosition;
        }

        void Update()
        {
            if (!_driftEnabled)
            {
                if (transform.localPosition != _restPosition) transform.localPosition = _restPosition;
                return;
            }
            // 깜빡이는 동안에는 떠돌기 시간을 세지 않아 그 자리에 멈춘다.
            if (_eye.Closed <= 0f) _driftTime += Time.deltaTime * _driftSpeed;
            transform.localPosition = ClampInsideSclera(_restPosition + DriftOffset(_driftTime));
        }

        /// <summary>
        /// 떠돌기 시간에 맞는 홍채 자리로부터의 거리를 Perlin 잡음으로 계산한다.
        /// time, _driftRange, _noiseSeed를 사용하며, 눈 기준 로컬 오프셋을 반환한다.
        /// </summary>
        private Vector3 DriftOffset(float time)
        {
            float x = Mathf.PerlinNoise(_noiseSeed + time, 0.37f) * 2f - 1f;
            float y = Mathf.PerlinNoise(0.71f, _noiseSeed + time) * 2f - 1f;
            return new Vector3(x * _driftRange.x, y * _driftRange.y, 0f);
        }

        /// <summary>
        /// 홍채 중심이 흰자 윤곽 밖으로 나가지 않게 맞춘다.
        /// position(눈 기준 로컬)과 _eye의 흰자 윤곽을 사용하며, 맞춘 위치를 반환한다.
        /// </summary>
        private Vector3 ClampInsideSclera(Vector3 position)
        {
            float halfWidth = _eye.ScleraWidth * 0.5f;
            position.x = Mathf.Clamp(position.x, -halfWidth, halfWidth);
            float edge = _eye.EdgeHalfHeight(position.x);
            position.y = Mathf.Clamp(position.y, -edge, edge);
            return position;
        }
    }
}
