using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공으로 들어가는 입구 길의 그림. 동공 쪽에서 새어 나온 빛이 바깥으로 갈수록 길의 색으로 옅어진다.
    /// 길은 가운데가 끊겨 있다가 점을 얻은 만큼 이어지고, 다 이어지면 빛이 동공 쪽으로 흘러 들어간다.
    /// </summary>
    [Serializable]
    public class IrisStrokeEntrance
    {
        [Header("새어 나오는 빛")]
        [SerializeField] private Color _lightColor = new Color(0.86f, 0.93f, 1f, 1f);
        [Tooltip("빛이 길의 색으로 다 옅어지는 자리 (입구 길의 길이에 대한 비율)")]
        [SerializeField, Range(0.01f, 1f)] private float _spill = 0.9f;

        [Header("흘러 들어가는 빛")]
        [Tooltip("점을 모두 얻은 뒤 빛이 바깥에서 동공까지 한 번 흐르는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _flowSeconds = 1.3f;
        [Tooltip("흐르는 빛의 꼬리 길이 (입구 길의 길이에 대한 비율)")]
        [SerializeField, Range(0.05f, 1f)] private float _flowLength = 0.6f;
        [SerializeField, Min(0.01f)] private float _flowWidth = 0.13f;

        private readonly List<Gate> _gates = new List<Gate>();
        private Color _trackColor;
        private float _flowTime;

        /// <summary>
        /// 앞 판의 입구를 잊는다.
        /// 길의 색 trackColor를 사용하며, _gates와 _flowTime을 비우고 _trackColor를 정한다.
        /// </summary>
        public void Clear(Color trackColor)
        {
            _gates.Clear();
            _trackColor = trackColor;
            _flowTime = 0f;
        }

        /// <summary>
        /// 입구 길 하나를 더한다.
        /// 길이 닿는 갈림길 spot, 동공 가장자리의 자리 edge, 갈림길의 자리 outside, 안쪽 토막 inner, 바깥쪽 토막 outer, 흐르는 빛 flow를 사용하며, _gates에 더한다.
        /// </summary>
        public void Add(int spot, Vector2 edge, Vector2 outside, LineRenderer inner, LineRenderer outer, LineRenderer flow)
        {
            flow.widthMultiplier = _flowWidth;
            _gates.Add(new Gate(spot, edge, outside, inner, outer, flow));
        }

        /// <summary>
        /// 모든 입구 길을 그린다. 거리는 동공에서 잰 것으로, 입구 길의 길이에 대한 비율이다.
        /// 지난 시간 seconds, 끊긴 곳의 안쪽 끝 gapFrom과 바깥쪽 끝 gapTo, 빛이 흘러야 하는지 flows, 갈림길마다 길이 나타난 정도를 알려 주는 appeared를 사용하며, 길의 모양과 색, _flowTime을 바꾼다.
        /// </summary>
        public void Paint(float seconds, float gapFrom, float gapTo, bool flows, Func<int, float> appeared)
        {
            _flowTime = flows ? Mathf.Repeat(_flowTime + seconds / _flowSeconds, 1f) : 0f;
            // 꼬리까지 동공에 다 들어가도록 길의 길이보다 꼬리만큼 더 흐른다.
            float head = 1f - (1f + _flowLength) * _flowTime;
            foreach (Gate gate in _gates)
            {
                float amount = appeared(gate.Spot);
                SetPart(gate, gate.Inner, 0f, Mathf.Min(amount, gapFrom));
                SetPart(gate, gate.Outer, gapTo, amount);

                float from = Mathf.Clamp01(head);
                float to = Mathf.Clamp01(head + _flowLength);
                gate.Flow.enabled = flows && to > from;
                if (!gate.Flow.enabled) continue;
                SetLine(gate, gate.Flow, from, to);
                gate.Flow.startColor = FlowColor(head, from);
                gate.Flow.endColor = FlowColor(head, to);
            }
        }

        /// <summary>
        /// 입구 길의 한 토막을 빛이 새어 나온 색으로 그린다. 길이가 없으면 숨긴다.
        /// gate, 그릴 선 line, 토막의 안쪽 끝 from과 바깥쪽 끝 to를 사용하며, line의 모양과 색, 보이는지를 바꾼다.
        /// </summary>
        private void SetPart(Gate gate, LineRenderer line, float from, float to)
        {
            line.enabled = to > from;
            if (!line.enabled) return;
            SetLine(gate, line, from, to);
            line.startColor = Color.Lerp(_lightColor, _trackColor, from / _spill);
            line.endColor = Color.Lerp(_lightColor, _trackColor, to / _spill);
        }

        /// <summary>
        /// 흐르는 빛의 한 자리의 색을 구한다. 동공 쪽 앞머리가 가장 밝고 꼬리로 갈수록 투명해진다.
        /// 앞머리의 자리 head와 색을 구할 자리 at을 사용하며, 색을 반환한다.
        /// </summary>
        private Color FlowColor(float head, float at)
        {
            Color color = Color.white;
            color.a = 1f - Mathf.Clamp01((at - head) / _flowLength);
            return color;
        }

        /// <summary>
        /// 입구 길 위의 두 자리를 곧게 잇는다.
        /// gate의 양 끝 자리와 from, to를 사용하며, line의 점을 바꾼다.
        /// </summary>
        private static void SetLine(Gate gate, LineRenderer line, float from, float to)
        {
            line.positionCount = 2;
            line.SetPosition(0, Vector2.Lerp(gate.Edge, gate.Outside, from));
            line.SetPosition(1, Vector2.Lerp(gate.Edge, gate.Outside, to));
        }

        /// <summary>
        /// 입구 길 하나. 닿는 갈림길, 양 끝의 자리, 두 토막과 흐르는 빛의 그림을 기억한다.
        /// </summary>
        private class Gate
        {
            public int Spot { get; }
            public Vector2 Edge { get; }
            public Vector2 Outside { get; }
            public LineRenderer Inner { get; }
            public LineRenderer Outer { get; }
            public LineRenderer Flow { get; }

            /// <summary>
            /// 입구 길 하나를 만든다.
            /// spot, edge, outside, inner, outer, flow를 사용하며, 같은 이름의 값을 정한다.
            /// </summary>
            public Gate(int spot, Vector2 edge, Vector2 outside, LineRenderer inner, LineRenderer outer, LineRenderer flow)
            {
                Spot = spot;
                Edge = edge;
                Outside = outside;
                Inner = inner;
                Outer = outer;
                Flow = flow;
            }
        }
    }
}
