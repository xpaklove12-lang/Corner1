using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 달리는 빛이 점을 지날 때 그 점에서 동공으로 쏘는 얇은 빛줄기들. 동공에 닿은 뒤에는 옅게 남아 꽂혀 있다가, 동공이 깨지기 직전에 함께 밝아진다.
    /// 언제 쏘고 언제 깨지는지는 IrisStrokeLight가 정한다.
    /// </summary>
    [Serializable]
    public class IrisStrokeBeams
    {
        private const int ROUND_VERTICES = 6;

        [Tooltip("점에서 동공까지 날아가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flightSeconds = 0.12f;
        [Tooltip("동공에 닿은 뒤 옅어지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _settleSeconds = 0.35f;
        [Tooltip("날아갈 때와 동공이 깨지기 직전의 색")]
        [SerializeField] private Color _hotColor = new Color(1f, 0.97f, 0.88f, 1f);
        [Tooltip("동공에 꽂혀 남아 있을 때의 색")]
        [SerializeField] private Color _settledColor = new Color(1f, 0.88f, 0.62f, 0.45f);
        [SerializeField, Min(0.005f)] private float _width = 0.04f;
        [Tooltip("줄기 둘레로 번지는 빛")]
        [SerializeField] private IrisStrokeGlow _glow = new IrisStrokeGlow();
        [Tooltip("날아가는 동안 길의 Sorting Order에 더하는 값. 그은 선과 달리는 빛보다 위여야 보인다")]
        [SerializeField] private int _flightOffset = 6;
        [Tooltip("꽂힌 뒤 길의 Sorting Order에 더하는 값. 그은 선 아래에 깔리게 한다")]
        [SerializeField] private int _settledOffset = 1;

        private readonly List<Beam> _beams = new List<Beam>();
        private Transform _drawing;
        private Material _material;
        private int _order;

        /// <summary>
        /// 번지는 빛을 그릴 오브젝트를 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent, 줄기의 재질 material, 길의 Sorting Order인 order를 사용하며, _glow를 준비한다.
        /// </summary>
        public void Prepare(Transform parent, Material material, int order)
        {
            _material = material;
            _order = order;
            _glow.Prepare(parent, order + _settledOffset);
        }

        /// <summary>
        /// 앞 판의 줄기를 잊는다.
        /// 새 판의 그림을 담는 drawing을 사용하며, _beams를 비운다.
        /// </summary>
        public void Build(Transform drawing)
        {
            _drawing = drawing;
            _beams.Clear();
        }

        /// <summary>
        /// 번지는 빛을 비운다. 그림이 깨질 때 부른다.
        /// 입력값은 없으며, _glow를 비운다. 줄기는 그림과 함께 흩어진다.
        /// </summary>
        public void Clear() => _glow.Clear();

        /// <summary>
        /// 번지는 빛을 그리던 모양을 지운다. 씬을 떠날 때 부른다.
        /// 입력값은 없으며, _glow의 모양을 없앤다.
        /// </summary>
        public void Release() => _glow.Release();

        /// <summary>
        /// 빛줄기 하나를 쏜다.
        /// 출발할 자리 from과 닿을 자리 to를 사용하며, _beams에 더한다.
        /// </summary>
        public void Shoot(Vector2 from, Vector2 to)
        {
            var go = new GameObject("빛줄기");
            go.transform.SetParent(_drawing, false);
            go.layer = _drawing.gameObject.layer;
            LineRenderer line = Shapes.Ensure(go, _material, ROUND_VERTICES);
            line.widthMultiplier = _width;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, from);
            _beams.Add(new Beam(line, from, to));
        }

        /// <summary>
        /// 쏜 줄기가 동공에 닿았는지 확인한다.
        /// 쏜 순서 index를 사용하며, 닿았으면 true를 반환한다.
        /// </summary>
        public bool HasLanded(int index) => _beams[index].Time >= _flightSeconds;

        /// <summary>
        /// 줄기를 나아가게 하고 그린다.
        /// 지난 시간 seconds와 동공이 깨지기 직전인지 isFlaring을 사용하며, 줄기의 모양과 색, 번지는 빛을 바꾼다.
        /// </summary>
        public void Tick(float seconds, bool isFlaring)
        {
            _glow.Begin();
            foreach (Beam beam in _beams)
            {
                beam.Time += seconds;
                float flight = Mathf.Clamp01(beam.Time / _flightSeconds);
                float heat = isFlaring ? 1f : 1f - Mathf.Clamp01((beam.Time - _flightSeconds) / _settleSeconds);
                beam.Line.SetPosition(1, Vector2.Lerp(beam.From, beam.To, flight));
                beam.Line.sortingOrder = _order + (heat > 0f ? _flightOffset : _settledOffset);
                Shapes.SetColor(beam.Line, Color.Lerp(_settledColor, _hotColor, heat));
                _glow.Add(beam.Line, heat, heat);
            }
            _glow.End();
        }

        /// <summary>
        /// 쏜 빛줄기 하나. 그림과 두 끝의 자리, 쏜 뒤의 시간을 기억한다.
        /// </summary>
        private class Beam
        {
            public LineRenderer Line { get; }
            public Vector2 From { get; }
            public Vector2 To { get; }
            /// <summary>쏜 뒤 지난 시간(초)</summary>
            public float Time { get; set; }

            /// <summary>
            /// 막 쏜 줄기를 만든다.
            /// line, from, to를 사용하며, 같은 이름의 값을 정한다.
            /// </summary>
            public Beam(LineRenderer line, Vector2 from, Vector2 to)
            {
                Line = line;
                From = from;
                To = to;
            }
        }
    }
}
