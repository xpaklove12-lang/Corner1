using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 씬 전체 바람 방향, 세기, 돌풍, 거리 감쇠를 환경 바람 셰이더의 전역 값으로 넘긴다.
    /// 바람 방향은 이 오브젝트의 앞 방향이다.
    /// </summary>
    [ExecuteAlways]
    public class EnvironmentWindSettings : MonoBehaviour
    {
        private static readonly int WIND_DIRECTION_ID = Shader.PropertyToID("_EnvironmentWindDirection");
        private static readonly int WIND_GUST_ID = Shader.PropertyToID("_EnvironmentWindGust");
        private static readonly int WIND_FADE_ID = Shader.PropertyToID("_EnvironmentWindFade");

        [Header("바람")]
        [SerializeField, Range(0f, 2f)] private float _strength = 1f;

        [Header("돌풍")]
        [SerializeField, Range(0f, 1f)] private float _gustStrength = 0.3f;
        [SerializeField, Range(0f, 2f)] private float _gustFrequency = 0.2f;

        [Header("거리 감쇠")]
        [SerializeField, Min(0f)] private float _fadeStartDistance = 20f;
        [SerializeField, Min(0f)] private float _fadeEndDistance = 40f;

        void Update()
        {
            ApplyGlobals();
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(WIND_DIRECTION_ID, Vector4.zero);
        }

        void OnDrawGizmos()
        {
            Vector3 origin = transform.position;
            Vector3 tip = origin + transform.forward * 2f;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, tip);
            Gizmos.DrawLine(tip, tip - Quaternion.AngleAxis(25f, transform.up) * transform.forward * 0.5f);
            Gizmos.DrawLine(tip, tip - Quaternion.AngleAxis(-25f, transform.up) * transform.forward * 0.5f);
        }

        /// <summary>
        /// 바람 방향(transform.forward), _strength, 돌풍 값, 감쇠 거리를 셰이더 전역 값에 넣는다.
        /// _EnvironmentWindDirection, _EnvironmentWindGust, _EnvironmentWindFade 전역 값을 변경한다.
        /// </summary>
        private void ApplyGlobals()
        {
            Vector3 direction = transform.forward;
            Shader.SetGlobalVector(WIND_DIRECTION_ID, new Vector4(direction.x, direction.y, direction.z, _strength));
            Shader.SetGlobalVector(WIND_GUST_ID, new Vector4(_gustStrength, _gustFrequency, 0f, 0f));
            Shader.SetGlobalVector(WIND_FADE_ID, new Vector4(_fadeStartDistance, _fadeEndDistance, 0f, 0f));
        }
    }
}
