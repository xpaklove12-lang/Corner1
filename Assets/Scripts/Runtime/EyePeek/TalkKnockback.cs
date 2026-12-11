using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 내담자와의 대화가 실패로 끝났을 때 화면이 움찔하며 뒤로 밀려나듯 멀어지고, 끝 무렵 번쩍임이 화면을 다 덮은 순간 미리 불러 둔 다음 씬으로 바로 넘어가는 연출.
    /// 대화가 Begin으로 시작하고 매 프레임 Tick을 부른다. 설정값은 대화 컴포넌트의 Inspector에 보인다.
    /// </summary>
    [Serializable]
    public class TalkKnockback
    {
        [Tooltip("밀려나며 멀어지고 흔들릴 눈 화면 카메라 (직교)")]
        [SerializeField] private Camera _camera;
        [Tooltip("다 밀려나기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _seconds = 0.4f;
        [Tooltip("다 밀려났을 때의 카메라 크기 배율. 클수록 멀리 밀려난다. 다음 씬 첫 화면의 내담자 크기와 맞춘다")]
        [SerializeField, Min(1f)] private float _zoomOut = 1.43f;
        [Tooltip("다 밀려났을 때 카메라가 옮겨 가 있는 거리(월드 단위). 다음 씬 첫 화면의 내담자 얼굴 높이와 맞춘다")]
        [SerializeField] private Vector2 _endShift = new Vector2(0f, -0.43f);
        [Tooltip("처음 흔들리는 폭 (카메라 크기에 대한 비율). 점점 줄어든다")]
        [SerializeField, Min(0f)] private float _shakeAmount = 0.05f;
        [Tooltip("흔들리는 빠르기")]
        [SerializeField, Min(0f)] private float _shakeSpeed = 40f;
        [Tooltip("씬이 바뀌는 순간을 덮는 번쩍임의 색. 다음 씬의 첫 화면 번쩍임과 같은 색으로 둔다")]
        [SerializeField] private Color _coverColor = Color.white;
        [Tooltip("밀려나는 끝 무렵 번쩍임이 화면을 다 덮기까지의 시간(초). 다 덮은 뒤에 씬이 바뀐다")]
        [SerializeField, Min(0.01f)] private float _coverSeconds = 0.08f;

        // 밀려나기 시작한 뒤 지난 시간(음수면 밀려나지 않음), 시작할 때의 카메라 크기와 자리, 씬을 바꿨는지
        private float _t = -1f;
        private float _baseSize;
        private Vector3 _basePosition;
        private bool _activated;

        /// <summary>
        /// 밀려나기 시작한다. 지금 카메라 크기와 자리를 기준으로 삼는다.
        /// _camera를 사용하며, _t, 기준 크기와 자리, _activated를 바꾼다.
        /// </summary>
        public void Begin()
        {
            _baseSize = _camera.orthographicSize;
            _basePosition = _camera.transform.position;
            _t = 0f;
            _activated = false;
        }

        /// <summary>
        /// 밀려나는 중이면 카메라를 멀어지게 하고 흔들며, 끝 무렵에는 번쩍임으로 화면을 덮는다. 시간이 다 되고 미리 불러 둔 씬이 준비되면 그 씬으로 바꾼다.
        /// dt, transition(미리 불러 둔 씬을 가진 씬 전환), overlay(번쩍임을 칠할 화면 전환 그림)와 밀려남 설정(배율, 옮겨 갈 거리)을 사용하며, 카메라 크기와 자리, 화면 전환 그림의 색, 씬 활성화를 바꾼다.
        /// </summary>
        public void Tick(float dt, SceneTransition transition, Image overlay)
        {
            if (_t < 0f) return;
            // 씬 흐름이 화면 전환 그림을 매 프레임 다시 칠하므로, 씬이 실제로 바뀔 때까지 번쩍임을 계속 덮는다.
            if (_activated)
            {
                overlay.color = _coverColor;
                return;
            }
            _t += dt;
            float p = Mathf.Clamp01(_t / _seconds);
            // 처음에 크게 밀리고 끝에서 느려지게 한다.
            float ease = 1f - (1f - p) * (1f - p) * (1f - p);
            float size = _baseSize * Mathf.Lerp(1f, _zoomOut, ease);
            _camera.orthographicSize = size;
            float shake = _shakeAmount * size * (1f - p);
            Vector3 offset = new Vector3(Mathf.PerlinNoise(_t * _shakeSpeed, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, _t * _shakeSpeed) - 0.5f, 0f) * 2f * shake;
            _camera.transform.position = _basePosition + (Vector3)(_endShift * ease) + offset;
            // 씬이 바뀌는 프레임에는 번쩍임이 화면을 다 덮고 있어야 컷이 보이지 않는다.
            Color cover = _coverColor;
            cover.a = Mathf.Clamp01((_t - (_seconds - _coverSeconds)) / _coverSeconds);
            overlay.color = cover;
            if (p < 1f || !transition.PreloadReady) return;
            _activated = true;
            transition.ActivatePreload();
        }
    }
}
