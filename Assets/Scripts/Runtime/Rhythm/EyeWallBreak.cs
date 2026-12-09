using System.Collections;

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 눈이 다 그려진 뒤 벽을 한 번 클릭해 깨고, 카메라가 마음 모양으로 다가간 다음 이어질 일을 부른다.
    /// 다 그려지기 전에는 클릭해도 깨지지 않는다.
    /// </summary>
    public class EyeWallBreak : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("깨질 벽. 깨지면 꺼진다")]
        [SerializeField] private GameObject _wall;
        [Tooltip("카메라가 다가갈 마음 모양의 가운데")]
        [SerializeField] private Transform _heartCenter;
        [SerializeField] private Camera _camera;

        [Header("다가가기")]
        [Tooltip("다가가는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _zoomSeconds = 2f;
        [Tooltip("다 다가갔을 때 마음 모양 앞 거리. 원근 카메라에서 쓴다")]
        [SerializeField, Min(0.1f)] private float _stopDistance = 2f;
        [Tooltip("다 다가갔을 때 카메라 크기. 직교 카메라에서 쓴다")]
        [SerializeField, Min(0.1f)] private float _stopOrthoSize = 1.5f;

        [Header("시작")]
        [Tooltip("켜면 문양이 다 그려지는 즉시 클릭 없이 다가가기를 시작한다")]
        [SerializeField] private bool _autoStart = true;

        [Header("이벤트")]
        [Tooltip("벽이 깨질 때 부른다")]
        [SerializeField] private UnityEvent _broken = new UnityEvent();
        [Tooltip("다가가기가 끝나면 부른다. 다음 대화로 잇는다")]
        [SerializeField] private UnityEvent _arrived = new UnityEvent();

        private bool _ready;
        private bool _done;

        /// <summary>
        /// 문양이 다 그려졌을 때 부른다. 자동 시작이면 바로 다가가기를 시작하고, 아니면 이 뒤부터 클릭으로 벽을 깰 수 있다.
        /// 입력값은 없으며, 깰 수 있는 상태로 바꾸거나 다가가기를 시작한다.
        /// </summary>
        public void AllowBreak()
        {
            _ready = true;
            if (!_autoStart || _done) return;
            _done = true;
            StartCoroutine(BreakRoutine());
        }

        private void Update()
        {
            if (!_ready || _done) return;
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            _done = true;
            StartCoroutine(BreakRoutine());
        }

        /// <summary>
        /// 벽을 깨고 카메라를 마음 모양으로 옮긴 뒤 도착을 알린다.
        /// 입력값은 없으며, 벽과 카메라 위치, 카메라 크기를 바꾼다.
        /// </summary>
        private IEnumerator BreakRoutine()
        {
            if (_wall != null) _wall.SetActive(false);
            _broken.Invoke();
            if (_camera != null && _heartCenter != null)
            {
                Transform cam = _camera.transform;
                Vector3 startPos = cam.position;
                Vector3 endPos = _heartCenter.position - cam.forward * _stopDistance;
                float startSize = _camera.orthographicSize;
                for (float t = 0f; t < _zoomSeconds; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / _zoomSeconds);
                    cam.position = Vector3.Lerp(startPos, endPos, k);
                    if (_camera.orthographic) _camera.orthographicSize = Mathf.Lerp(startSize, _stopOrthoSize, k);
                    yield return null;
                }
                cam.position = endPos;
                if (_camera.orthographic) _camera.orthographicSize = _stopOrthoSize;
            }
            _arrived.Invoke();
        }
    }
}
