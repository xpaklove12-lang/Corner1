using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 속의 선과 빛을 따로 찍는 카메라. 찍은 그림은 DotLayer 셰이더가 굵은 도트로 바꿔 렌즈 위에 보인다.
    /// 정한 오브젝트들을 이 카메라만 보는 층으로 옮기고, 눈을 비추는 카메라와 같은 곳을 찍는다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)]
    public class DotLayerCamera : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("눈을 비추는 카메라. 흔들려도 같은 곳을 찍도록 자리와 크기를 따라간다")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("도트로 바꿔 보일 오브젝트들. 자식까지 함께 옮긴다. 나중에 만드는 그림은 부모의 층을 따른다")]
        [SerializeField] private Transform[] _drawings = new Transform[0];
        [Tooltip("위 오브젝트들의 자식이지만 도트로 바꾸지 않고 원래 층에 둘 오브젝트들. 홍채만 어둡게 덮는 바탕처럼 선 밑에 깔리는 그림")]
        [SerializeField] private Transform[] _exceptions = new Transform[0];

        [Header("층")]
        [Tooltip("이 카메라만 보는 Layer 번호. 이 카메라의 Culling Mask에는 넣고, 다른 카메라에서는 뺀다")]
        [SerializeField, Range(0, 31)] private int _layer = 1;

        private Camera _camera;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            foreach (Transform drawing in _drawings) MoveToLayer(drawing);
        }

        void LateUpdate()
        {
            Transform source = _worldCamera.transform;
            transform.SetPositionAndRotation(source.position, source.rotation);
            _camera.orthographicSize = _worldCamera.orthographicSize;
        }

        /// <summary>
        /// 오브젝트와 그 자식들을 이 카메라만 보는 층으로 옮긴다. 예외로 둔 오브젝트는 자식까지 건너뛴다.
        /// part와 _exceptions, _layer를 사용하며, 옮긴 오브젝트의 layer를 바꾼다.
        /// </summary>
        private void MoveToLayer(Transform part)
        {
            if (Array.IndexOf(_exceptions, part) >= 0) return;
            part.gameObject.layer = _layer;
            foreach (Transform child in part) MoveToLayer(child);
        }
    }
}
