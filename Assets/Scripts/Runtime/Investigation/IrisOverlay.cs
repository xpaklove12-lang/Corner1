using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>증거 사진 위의 한 이미지에 고리와 빛 경로를 그린다.</summary>
    public sealed class IrisOverlay : BaseMeshEffect, IPointerClickHandler, IScrollHandler
    {
        [Header("관측 영역")]
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField, Range(.1f, 1f)] private float _maxWidthFraction = 1f;

        [Header("삼각 유리 프리즘")]
        [SerializeField, Range(0.05f, 0.12f)] private float _prismRadius = 0.092f;

        [Header("색깔 렌즈")]
        [Tooltip("유리구슬 모양 렌즈의 반지름")]
        [SerializeField, Min(0.01f)] private float _marbleRadius = 0.064f;
        [Tooltip("눈 가운데에 놓이는 반반 렌즈의 반지름")]
        [SerializeField, Range(0.05f, 0.25f)] private float _coreRadius = 0.095f;

        [Header("전자 광선")]
        [SerializeField, Range(0.003f, 0.016f)] private float _beamWidth = 0.005f;
        [SerializeField, Min(0.1f)] private float _pulseSpeed = 0.34f;
        [SerializeField, Range(0f, 0.14f)] private float _contactRadius = 0.061f;
        [SerializeField, Range(0f, 1f)] private float _beamIntensity = 0.67f;
        [Tooltip("표적에 닿지 않은 빛의 진하기. 닿은 빛을 1로 본다.")]
        [SerializeField, Range(0.1f, 1f)] private float _missIntensity = 0.75f;
        [Tooltip("표적에 닿은 빛의 굵기. 닿지 않은 빛을 1로 본다.")]
        [SerializeField, Range(1f, 4f)] private float _hitWidth = 1.8f;
        private float _nextPulse;

        [Header("풀린 뒤 번지는 민트색")]
        [Tooltip("표적에서 발사점까지 민트색이 번지는 시간(초). 빛이 모이기 전에 보여 주는 시간보다 짧게 둔다.")]
        [SerializeField, Min(0.05f)] private float _mintSeconds = 0.45f;

        [Header("풀린 뒤 모이는 빛")]
        [SerializeField] private IrisGather _gather = new IrisGather();

        private IrisDial _dial;
        private readonly IrisPainter _painter = new IrisPainter();

        /// <summary>현재 표시 영역과 최대 가로 비율에서 홍채, 광선, 드래그에 함께 쓸 반지름을 구한다.</summary>
        internal float Radius
        {
            get
            {
                Rect bounds = graphic.rectTransform.rect;
                return Mathf.Min(bounds.width * _maxWidthFraction, bounds.height) * .5f;
            }
        }

        /// <summary>맞춘 빛이 동공으로 움직이기 시작했는지</summary>
        internal bool Gathering => _dial != null && _gather.Started(_dial);
        internal float GatherSeconds => _gather.Seconds;
        /// <summary>판이 풀린 뒤 퍼즐이 모두 사라지기까지의 시간(초)</summary>
        internal float GatherEnd => _gather.EndsAt;

        /// <summary>dial의 최신 선택, 경로, 표적 상태로 그림을 다시 요청한다.</summary>
        internal void Show(IrisDial dial)
        {
            _dial = dial;
            graphic.SetVerticesDirty();
        }

        /// <summary>장비에 연결된 렌즈만 클릭 위치 data를 현재 판독에 전달한다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (_puzzle && _puzzle.isActiveAndEnabled) _puzzle.OnPointerClick(data);
        }

        /// <summary>월드 렌즈에서 받은 휠 방향 data로 현재 고리를 돌린다.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (_puzzle && _puzzle.isActiveAndEnabled) _puzzle.OnScroll(data);
        }

        void Update()
        {
            if (_dial == null || graphic.canvas == null) return;
            // 민트색이 번지거나 빛이 모이는 동안에는 움직임이 끊기지 않게 매 프레임 그린다.
            bool spreading = _dial.SolvedAge >= 0f && _dial.SolvedAge <= _mintSeconds;
            if (Time.unscaledTime < _nextPulse && !spreading && !_gather.Moving(_dial)) return;
            _nextPulse = Time.unscaledTime + 1f / 30f;
            graphic.SetVerticesDirty();
        }

        /// <summary>현재 판의 고리와 광선 경로로 전달받은 mesh의 정점과 삼각형을 갱신한다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            mesh.Clear();
            if (_dial == null || _gather.Done(_dial)) return;
            _painter.PrismRadius = _prismRadius;
            _painter.MarbleRadius = _marbleRadius;
            _painter.CoreRadius = _coreRadius;
            _painter.BeamWidth = _beamWidth;
            _painter.PulseSpeed = _pulseSpeed;
            _painter.ContactRadius = _contactRadius;
            _painter.BeamIntensity = _beamIntensity;
            _painter.MissIntensity = _missIntensity;
            _painter.HitWidth = _hitWidth;
            _painter.MintSeconds = _mintSeconds;
            _painter.Begin(mesh, Radius, Time.unscaledTime);
            _painter.Draw(_dial, _dial.Selected);
            _gather.Draw(mesh, _dial, Radius);
        }
    }
}
