using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기억 하나를 담은 책. 꽂힌 자리, 바라볼 때 나온 자리, 손에 든 자리를 오간다.
    /// </summary>
    public class MemoryBook : MonoBehaviour
    {
        [Header("기억")]
        [Tooltip("Flags.csv의 파편 id. 제목과 글을 여기서 읽는다")]
        [SerializeField] private string _flag;

        [Header("움직임")]
        [Tooltip("바라볼 때 빠져나오는 거리(월드 기준)")]
        [SerializeField] private Vector3 _hoverOffset = new Vector3(0.25f, 0f, 0f);
        [SerializeField] private float _moveSpeed = 8f;
        [Tooltip("책장을 정면으로 보는 방향. 책을 들 때 이 방향에서 본 모습을 유지한다")]
        [SerializeField] private Vector3 _shelfViewAngles = new Vector3(0f, -90f, 0f);

        [Header("외곽선")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private Color _unreadColor = new Color(1f, 0.65f, 0.05f);
        [SerializeField] private Color _readColor = new Color(0.8f, 0.08f, 0.05f);
        [SerializeField] private Color _selectedColor = new Color(1f, 0.8f, 0.1f);
        [Tooltip("외곽선 굵기(월드 거리)")]
        [SerializeField] private float _outlineWidth = 0.025f;
        [SerializeField] private float _selectedWidth = 0.065f;
        [Tooltip("이 높이(월드 Y) 아래의 외곽선은 선반에 가린 것으로 보고 그리지 않는다")]
        [SerializeField] private float _shelfHeight = -100000f;
        [Tooltip("이 높이(월드 Y) 위의 외곽선은 위 선반에 가린 것으로 보고 그리지 않는다")]
        [SerializeField] private float _upperShelfHeight = 100000f;
        [Tooltip("선반 앞면의 월드 X")]
        [SerializeField] private float _shelfFrontX;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private MaterialPropertyBlock _block;
        // 모델의 기준점에서 보이는 모양 가운데까지의 거리
        private Vector3 _localCenter;
        private Transform _holdPoint;
        private bool _hovered;

        public string Flag => _flag;
        public bool IsRead => Flags.IsOn(_flag);
        public bool IsSelected { get; private set; }

        /// <summary>
        /// 조합에 쓸 책으로 고르거나 뺀다.
        /// selected를 사용하며, IsSelected를 바꾼다.
        /// </summary>
        public void SetSelected(bool selected) => IsSelected = selected;

        /// <summary>
        /// 바라보는 상태를 바꾼다.
        /// hovered를 사용하며, 책이 향할 자리를 바꾼다.
        /// </summary>
        public void SetHovered(bool hovered) => _hovered = hovered;

        /// <summary>
        /// 책을 눈앞으로 가져오거나 제자리에 꽂는다.
        /// holdPoint(null이면 제자리)를 사용하며, 책이 향할 자리를 바꾼다.
        /// </summary>
        public void Hold(Transform holdPoint) => _holdPoint = holdPoint;

        void Start()
        {
            _homePosition = transform.localPosition;
            _homeRotation = transform.localRotation;
            Mesh mesh = _renderer.GetComponent<MeshFilter>().sharedMesh;
            _block = new MaterialPropertyBlock();
            _block.SetVector("_Center", mesh.bounds.center);
            // 같은 모양을 외곽선 재질로 한 번 더 그린다.
            var materials = new List<Material>(_renderer.sharedMaterials) { _outlineMaterial };
            _renderer.sharedMaterials = materials.ToArray();
            _localCenter = transform.InverseTransformPoint(_renderer.bounds.center);
        }

        void Update()
        {
            float t = 1f - Mathf.Exp(-_moveSpeed * Time.deltaTime);
            Vector3 position = transform.parent.TransformPoint(_homePosition);
            Quaternion rotation = transform.parent.rotation * _homeRotation;
            if (_holdPoint != null)
            {
                rotation = _holdPoint.rotation * Quaternion.Inverse(Quaternion.Euler(_shelfViewAngles)) * rotation;
                position = _holdPoint.position - rotation * Vector3.Scale(transform.lossyScale, _localCenter);
            }
            else if (_hovered) position += _hoverOffset;
            transform.position = Vector3.Lerp(transform.position, position, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, t);

            _block.SetFloat("_ClipY", _shelfHeight);
            _block.SetFloat("_ClipTop", _upperShelfHeight);
            _block.SetFloat("_FrontX", _shelfFrontX);
            _block.SetColor("_Color", IsSelected ? _selectedColor : IsRead ? _readColor : _unreadColor);
            _block.SetFloat("_Width", IsSelected ? _selectedWidth : _outlineWidth);
            _renderer.SetPropertyBlock(_block, _renderer.sharedMaterials.Length - 1);
        }
    }
}
