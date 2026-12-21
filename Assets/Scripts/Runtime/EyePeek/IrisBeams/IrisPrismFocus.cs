using System;
using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>눈물이나 굴절 노드의 실제 위치를 따라 월드 카메라만 당겼다가 독백 직전의 구도로 복귀한다.</summary>
    [Serializable]
    internal sealed class IrisPrismFocus
    {
        [Header("노드 관찰")]
        [SerializeField, Min(1f)] private float _zoom = 4.2f;
        [Tooltip("화면 아래에서 위로 잰 노드의 높이. 0.5면 정중앙이다.")]
        [SerializeField, Range(0f, 1f)] private float _height = 0.61f;
        [SerializeField, Min(0.05f)] private float _inSeconds = 0.7f;
        [SerializeField, Min(0.05f)] private float _outSeconds = 0.55f;

        private Camera _camera;
        private Vector3 _position;
        private Vector3 _offset;
        private float _size;

        /// <summary>camera의 구도를 저장하고 월드 좌표 point의 노드까지 다가가서 확대 상태를 유지한다.</summary>
        internal IEnumerator Approach(Camera camera, Vector3 point)
        {
            if (camera == null) yield break;
            _camera = camera;
            _position = camera.transform.position;
            _size = camera.orthographicSize;
            _offset = Vector3.ProjectOnPlane(point - _position, camera.transform.forward);
            yield return Move(0f, 1f, _inSeconds);
        }

        /// <summary>독백을 마치면 저장한 카메라를 복귀 시간에 맞춰 원래 위치와 크기로 돌려놓는다.</summary>
        internal IEnumerator Return()
        {
            if (_camera == null) yield break;
            yield return Move(1f, 0f, _outSeconds);
            Restore();
        }

        /// <summary>seconds 동안 from에서 to까지 배율과 화면 속 노드의 위치를 함께 보간해 월드 카메라에 반영한다.</summary>
        private IEnumerator Move(float from, float to, float seconds)
        {
            for (float elapsed = 0f; _camera != null; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(from, to, elapsed / seconds);
                float zoom = Mathf.Pow(_zoom, t);
                float size = _size / zoom;
                Vector3 lift = _camera.transform.up * ((2f * _height - 1f) * size * t);
                _camera.orthographicSize = size;
                _camera.transform.position = _position + _offset * (1f - (1f - t) / zoom) - lift;
                if (elapsed >= seconds) yield break;
                yield return null;
            }
        }

        /// <summary>복귀가 끝나거나 화면이 닫히면 저장한 카메라 구도를 정확히 복원하고 참조를 비운다.</summary>
        internal void Restore()
        {
            if (_camera == null) return;
            _camera.transform.position = _position;
            _camera.orthographicSize = _size;
            _camera = null;
        }
    }
}
