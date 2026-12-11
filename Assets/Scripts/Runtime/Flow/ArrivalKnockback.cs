using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 앞 씬에서 밀려나듯 넘어온 씬의 첫 화면 반동. 앞 씬이 덮어 둔 번쩍임이 걷히는 동안 책상 화면 카메라가 조금 당겨진 채 흔들리다가 원래 구도로 물러나며 자리 잡는다.
    /// 게임 흐름이 Begin으로 시작하고, 책상 화면 카메라를 템플릿에 맞춘 뒤 매 프레임 Apply를 부른다. 번쩍임은 Cover로 읽어 화면 전환 그림에 칠한다. 설정값은 게임 흐름의 Inspector에 보인다.
    /// </summary>
    [Serializable]
    public class ArrivalKnockback
    {
        [Tooltip("첫 화면의 시야각 배율. 1보다 작을수록 가까이 당겨진 채 시작해 뒤로 물러난다")]
        [SerializeField, Range(0.5f, 1f)] private float _startZoom = 0.88f;
        [Tooltip("원래 구도로 자리 잡기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _seconds = 0.5f;
        [Tooltip("처음 흔들리는 각도(도). 점점 줄어든다")]
        [SerializeField, Min(0f)] private float _shakeDegrees = 1.2f;
        [Tooltip("흔들리는 빠르기")]
        [SerializeField, Min(0f)] private float _shakeSpeed = 35f;
        [Tooltip("첫 화면을 덮은 번쩍임의 색. 앞 씬이 넘어가며 덮은 번쩍임과 같은 색으로 둔다")]
        [SerializeField] private Color _coverColor = Color.white;
        [Tooltip("첫 화면을 덮은 번쩍임이 다 걷히기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _coverSeconds = 0.3f;

        // 반동이 시작된 뒤 지난 시간(음수면 반동하지 않음)
        private float _t = -1f;

        /// <summary>지금 화면을 덮는 번쩍임. 알파가 덮는 정도다</summary>
        public Color Cover
        {
            get
            {
                Color cover = _coverColor;
                // 처음에는 다 덮고 있다가 끝에서 빨리 걷힌다.
                float p = _t < 0f ? 1f : Mathf.Clamp01(_t / _coverSeconds);
                cover.a = 1f - p * p;
                return cover;
            }
        }

        /// <summary>
        /// 첫 화면 반동을 시작한다.
        /// 입력값은 없으며, _t를 바꾼다.
        /// </summary>
        public void Begin()
        {
            _t = 0f;
        }

        /// <summary>
        /// 반동 중이면 시간을 보내고, 카메라가 있으면 원근 카메라의 시야각을 당겼다가 풀고 카메라를 살짝 돌려 흔든다. 반동과 번쩍임이 다 끝나면 반동을 끝낸다.
        /// cam(템플릿에 맞춘 책상 화면 카메라. null이면 시간만 보낸다), dt와 반동 설정을 사용하며, 카메라의 시야각과 회전, _t를 바꾼다.
        /// </summary>
        public void Apply(Camera cam, float dt)
        {
            if (_t < 0f) return;
            _t += dt;
            if (_t >= _seconds && _t >= _coverSeconds)
            {
                _t = -1f;
                return;
            }
            if (cam == null) return;
            float p = Mathf.Clamp01(_t / _seconds);
            float ease = 1f - (1f - p) * (1f - p) * (1f - p);
            float zoom = Mathf.Lerp(_startZoom, 1f, ease);
            float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * zoom;
            cam.fieldOfView = 2f * Mathf.Atan(tanHalf) * Mathf.Rad2Deg;
            float shake = _shakeDegrees * (1f - p);
            float pitch = (Mathf.PerlinNoise(_t * _shakeSpeed, 0.3f) - 0.5f) * 2f * shake;
            float yaw = (Mathf.PerlinNoise(0.7f, _t * _shakeSpeed) - 0.5f) * 2f * shake;
            cam.transform.rotation *= Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
