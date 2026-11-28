using System;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 흰자에 고정된 미로를 비추는 둥근 홍채 창. 홍채 바탕과 테두리를 그리고, Play 중에는 시선(플레이어)을 따라간다.
    /// 시선이 가운데 원 안에 있으면 움직이지 않고, 벗어나면 원 경계에 오도록 부드럽게 따라간다.
    /// 고정점(동공)을 언제나 품도록 고정점에서 멀어지는 거리를 제한하고, 중심은 흰자 윤곽 안에 머문다.
    /// </summary>
    [ExecuteAlways]
    public class IrisWindow : MonoBehaviour
    {
        private const int DISC_SORTING_ORDER = -4;
        private const int OUTER_WALL_SORTING_ORDER = 5;
        private const int OUTER_WALL_SEGMENTS = 180;
        private const int RIM_SORTING_ORDER = -2;

        [Header("연결")]
        [SerializeField] private EyeVisual _eye;
        [SerializeField] private GazeCursor _gaze;
        [Tooltip("홍채가 언제나 품어야 하는 고정점(동공)")]
        [SerializeField] private Transform _anchor;
        [SerializeField] private LineRenderer _disc;
        [SerializeField] private LineRenderer _rim;

        [Header("모양")]
        [Tooltip("홍채 창의 반지름")]
        [SerializeField, Min(0.1f)] private float _radius = 1.7f;
        [SerializeField] private Color _color = Color.black;
        [SerializeField] private Color _rimColor = Color.black;
        [SerializeField] private float _rimWidth = 0.12f;

        [Header("미로 바깥 벽")]
        [Tooltip("미로 가장 바깥 테두리를 다른 벽과 같은 모양으로 그리는 선. 미로 오브젝트 아래에 두어 고정한다")]
        [SerializeField, FormerlySerializedAs("_outsideFill")] private LineRenderer _outerWall;
        [SerializeField] private IrisMaze _maze;

        [Header("따라가기")]
        [Tooltip("켜면 홍채가 시선을 따라간다")]
        [SerializeField] private bool _followEnabled;
        [Tooltip("홍채 가운데에서 이 거리 안에 시선이 있으면 움직이지 않는다")]
        [SerializeField, Min(0f)] private float _deadRadius = 0.5f;
        [Tooltip("고정점이 홍채 가장자리에서 이만큼 안쪽에 남도록 한다. 동공 반지름 정도로 둔다")]
        [SerializeField, Min(0f)] private float _anchorMargin = 0.6f;
        [Tooltip("목표 위치까지 따라가는 데 걸리는 대략의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _followTime = 0.3f;

        [NonSerialized] private int _drawnKey = int.MinValue;
        private Vector3 _restPosition;
        private Vector3 _velocity;

        public bool FollowEnabled { get => _followEnabled; set => _followEnabled = value; }
        public float Radius => _radius;

        void OnEnable()
        {
            _drawnKey = int.MinValue;
            if (!Application.isPlaying) return;
            _restPosition = transform.localPosition;
            _velocity = Vector3.zero;
        }

        void OnDisable()
        {
            if (Application.isPlaying) transform.localPosition = _restPosition;
        }

        void OnValidate() { _drawnKey = int.MinValue; }

        void Update()
        {
            Draw();
            if (!Application.isPlaying) return;
            Vector3 target = _followEnabled ? TargetPosition() : _restPosition;
            transform.localPosition = Vector3.SmoothDamp(transform.localPosition, target, ref _velocity, _followTime);
        }

        /// <summary>
        /// 홍채 바탕(꽉 찬 원), 테두리(원 선), 미로 바깥 벽(미로 가장 바깥 테두리)을 그린다. 값이 바뀌었을 때만 다시 그린다.
        /// _radius, 색, _rimWidth, _maze의 모양과 벽 색, 두께를 사용하며, _disc, _rim, _outerWall의 점과 색을 바꾼다.
        /// </summary>
        private void Draw()
        {
            int key = HashCode.Combine(_radius, _color, _rimColor, _rimWidth, _maze.GeometryKey, _maze.WallColor, _maze.WallWidthNow);
            if (key == _drawnKey) return;
            _drawnKey = key;

            Shapes.SetBlob(_disc, _radius * 2f);
            Shapes.SetColor(_disc, _color);
            _disc.sortingOrder = DISC_SORTING_ORDER;

            Shapes.SetCircle(_rim, _radius, 72);
            _rim.widthMultiplier = _rimWidth;
            Shapes.SetColor(_rim, _rimColor);
            _rim.sortingOrder = RIM_SORTING_ORDER;

            // 미로 가장 바깥 테두리에는 벽 오브젝트가 없으므로 한 바퀴 벽을 따로 그린다.
            Shapes.SetPoints(_outerWall, _maze.ArcPoints(_maze.OuterRadius, 0f, 360f, OUTER_WALL_SEGMENTS), false);
            _outerWall.widthMultiplier = _maze.WallWidthNow;
            Shapes.SetColor(_outerWall, _maze.WallColor);
            _outerWall.sortingOrder = OUTER_WALL_SORTING_ORDER;
        }

        /// <summary>
        /// 시선이 가운데 원 경계에 오도록 하는 홍채의 목표 위치를 계산하고, 고정점을 품는 거리와 흰자 윤곽 안으로 맞춘다.
        /// _gaze와 _anchor의 위치, _deadRadius, _radius, _anchorMargin, _eye의 흰자 윤곽을 사용하며, 부모 기준 로컬 위치를 반환한다.
        /// </summary>
        private Vector3 TargetPosition()
        {
            Vector3 current = transform.localPosition;
            Vector3 gaze = transform.parent.InverseTransformPoint(_gaze.transform.position);
            Vector2 delta = gaze - current;
            float distance = delta.magnitude;
            // 가운데 원을 넘친 만큼만 옮긴다.
            Vector3 target = distance > _deadRadius ? current + (Vector3)(delta * (1f - _deadRadius / distance)) : current;
            // 고정점이 홍채 밖으로 벗어나지 않는 거리까지만 간다.
            Vector3 anchor = transform.parent.InverseTransformPoint(_anchor.position);
            Vector2 fromAnchor = target - anchor;
            float reach = Mathf.Max(0f, _radius - _anchorMargin);
            if (fromAnchor.magnitude > reach) target = anchor + (Vector3)(fromAnchor.normalized * reach);

            // 중심이 흰자 윤곽 밖으로 나가지 않게 한다. 윤곽은 눈 기준이므로 눈 위치를 빼고 비교한다.
            Vector3 eyeOffset = _eye.transform.localPosition;
            float halfWidth = _eye.ScleraWidth * 0.5f;
            float x = Mathf.Clamp(target.x - eyeOffset.x, -halfWidth, halfWidth);
            float edge = _eye.EdgeHalfHeight(x);
            float y = Mathf.Clamp(target.y - eyeOffset.y, -edge, edge);
            return new Vector3(x + eyeOffset.x, y + eyeOffset.y, target.z);
        }
    }
}
