using System;

using UnityEngine;

namespace EyeMaze
{
    // 층 맞추기 퍼즐 그림의 선 데이터. 퍼즐 컴포넌트에 저장된다.
    public partial class RingPuzzle
    {
        public enum LineKind { Radial, Arc, Line }
        public enum LineTone { White, Black }

        /// <summary>퍼즐 그림의 선 하나. 한 층에 속하고 그 층과 함께 돈다.</summary>
        [Serializable]
        public class Segment
        {
            [Tooltip("이 선이 있는 층 (0이 바깥)")]
            [SerializeField] private int _layer;
            [Tooltip("Radial: 중심에서 바깥으로 뻗는 선 / Arc: 원호 / Line: 두 점을 잇는 곧은 선")]
            [SerializeField] private LineKind _kind;
            [Tooltip("White: 일정한 두께의 선 / Black: Radial이면 바깥으로 갈수록 넓어지는 건반 모양, Arc면 검은 선")]
            [SerializeField] private LineTone _tone;
            [Tooltip("Radial: 선의 각도 / Arc: 시작 각도 / Line: 첫 점의 각도 (도, 반시계)")]
            [SerializeField] private float _angle;
            [Tooltip("Arc: 끝 각도 / Line: 둘째 점의 각도 (도). Radial에서는 쓰지 않는다")]
            [SerializeField] private float _angleEnd;
            [Tooltip("Radial: 안쪽 끝 / Arc: 반지름 / Line: 첫 점의 반지름 (퍼즐 반지름에 대한 비율 0~1)")]
            [SerializeField] private float _radiusFrom;
            [Tooltip("Radial: 바깥 끝 / Line: 둘째 점의 반지름 (비율 0~1). Arc에서는 쓰지 않는다")]
            [SerializeField] private float _radiusTo;

            public int Layer => _layer;
            public LineKind Kind => _kind;
            public LineTone Tone => _tone;
            public float Angle => _angle;
            public float AngleEnd => _angleEnd;
            public float RadiusFrom => _radiusFrom;
            public float RadiusTo => _radiusTo;

            /// <summary>
            /// 선 하나를 만든다.
            /// layer, kind, tone, angle, angleEnd, radiusFrom, radiusTo를 사용하며, 각 필드를 채운다.
            /// </summary>
            public Segment(int layer, LineKind kind, LineTone tone, float angle, float angleEnd, float radiusFrom, float radiusTo)
            {
                _layer = layer;
                _kind = kind;
                _tone = tone;
                _angle = angle;
                _angleEnd = angleEnd;
                _radiusFrom = radiusFrom;
                _radiusTo = radiusTo;
            }
        }
    }
}
