using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 미끄러짐 미로의 판. 고리(0 = 가장 바깥)와 칸(0 = 12시에서 시작해 시계 방향)으로 벽을 정하고,
    /// 한 방향으로 미끄러졌을 때 멈추는 자리를 계산한다. 그림과 입력은 다른 컴포넌트가 맡는다.
    /// </summary>
    public class SlideBoard : MonoBehaviour
    {
        /// <summary>미끄러지는 방향</summary>
        public enum Move { In, Out, Clockwise, CounterClockwise }

        /// <summary>고리 하나의 벽</summary>
        [Serializable]
        public class Ring
        {
            [Tooltip("칸막이가 있는 선 번호. 선 n은 n-1번 칸과 n번 칸 사이이고, 칸이 12개면 시계 숫자와 같다(0 = 12시)")]
            [SerializeField] private int[] _dividers = new int[0];
            [Tooltip("이 고리와 바로 안쪽 고리 사이에 둥근 벽이 있는 칸 번호. 칸이 12개면 칸이 시작하는 시계 숫자다(0 = 12시~1시). 가장 안쪽 고리에서는 쓰지 않는다")]
            [SerializeField] private int[] _innerWalls = new int[0];

            public int[] Dividers => _dividers;
            public int[] InnerWalls => _innerWalls;
        }

        [Header("모양")]
        [Tooltip("고리 하나의 칸 수")]
        [SerializeField, Min(4)] private int _sectors = 12;
        [Tooltip("가장 바깥 고리의 바깥 반지름 (로컬 단위)")]
        [SerializeField] private float _outerRadius = 3f;
        [Tooltip("가장 안쪽 고리의 안쪽 반지름. 이 안이 동공이다")]
        [SerializeField] private float _innerRadius = 0.9f;

        [Header("벽")]
        [Tooltip("바깥 고리부터 차례로. 고리마다 칸막이가 최소 하나 있어야 고리를 따라 돌다 멈춘다")]
        [SerializeField] private Ring[] _rings = new Ring[0];

        [Header("시작과 출구")]
        [Tooltip("시작 고리 (0 = 가장 바깥)")]
        [SerializeField, Min(0)] private int _startRing;
        [Tooltip("시작 칸 (0 = 12시~1시 칸)")]
        [SerializeField, Min(0)] private int _startSector;
        [Tooltip("가장 안쪽 고리에서 동공으로 열린 칸")]
        [SerializeField, Min(0)] private int _exitSector;

        public int Rings => _rings.Length;
        public int Sectors => _sectors;
        public float OuterRadius => _outerRadius;
        public float InnerRadius => _innerRadius;
        public float RingWidth => (_outerRadius - _innerRadius) / Mathf.Max(1, _rings.Length);
        public float SectorDeg => 360f / _sectors;
        public int StartRing => _startRing;
        public int StartSector => _startSector;
        public int ExitSector => _exitSector;

        void OnValidate()
        {
            _innerRadius = Mathf.Clamp(_innerRadius, 0f, _outerRadius);
            for (int r = 0; r < _rings.Length; r++)
                if (_rings[r] != null && _rings[r].Dividers.Length == 0)
                    Debug.LogWarning($"미끄러짐 미로: {r}번 고리에 칸막이가 없어 고리를 따라 돌면 멈추지 않는다.", this);
        }

        /// <summary>
        /// 칸 번호를 0 ~ 칸 수-1 범위로 감는다.
        /// sector를 사용하며, 감긴 칸 번호를 반환한다.
        /// </summary>
        public int Wrap(int sector) => ((sector % _sectors) + _sectors) % _sectors;

        /// <summary>
        /// 고리 안의 선에 칸막이가 있는지 확인한다.
        /// ring과 line(line-1번 칸과 line번 칸 사이)을 사용하며, 칸막이가 있으면 true를 반환한다.
        /// </summary>
        public bool HasDivider(int ring, int line) => Array.IndexOf(_rings[ring].Dividers, Wrap(line)) >= 0;

        /// <summary>
        /// 칸의 안쪽 둘레가 막혀 있는지 확인한다. 가장 안쪽 고리는 출구 칸만 동공으로 열려 있다.
        /// ring, sector를 사용하며, 막혀 있으면 true를 반환한다.
        /// </summary>
        public bool HasInnerWall(int ring, int sector)
        {
            int s = Wrap(sector);
            if (ring >= _rings.Length - 1) return s != Wrap(_exitSector);
            return Array.IndexOf(_rings[ring].InnerWalls, s) >= 0;
        }

        /// <summary>
        /// 화면에서 누른 방향과 가장 가까운 미끄러짐 방향을 고른다. 칸 가운데에서 네 방향(바깥, 반시계, 안쪽, 시계)은 90도씩 떨어져 있으므로,
        /// 누른 방향에서 시계 방향으로 45도 미만, 반시계 방향으로 45도 이하인 방향을 고른다. 정확히 대각선인 칸에서는 반시계 쪽으로 기운 방향이 골라진다.
        /// ring, sector와 screenDeg(누른 방향, 반시계 방향 각도, 0 = 오른쪽), 판의 회전을 사용하며, 고른 방향을 반환한다.
        /// </summary>
        public Move MoveToward(int ring, int sector, float screenDeg)
        {
            float outward = LineAngle(sector + 0.5f) + transform.eulerAngles.z;
            Move[] moves = { Move.Out, Move.CounterClockwise, Move.In, Move.Clockwise };
            for (int i = 0; i < moves.Length; i++)
            {
                float delta = Mathf.DeltaAngle(screenDeg, outward + 90f * i);
                if (delta > -45f && delta <= 45f) return moves[i];
            }
            return Move.Out;
        }

        /// <summary>
        /// 칸에서 한 방향으로 벽에 막힐 때까지 미끄러진 자리를 계산한다. 고리를 한 바퀴 돌아도 칸막이가 없으면 움직이지 않는다.
        /// ring, sector, move를 사용하며, 멈춘 자리를 toRing, toSector로 내보내고 동공으로 빠지면 exit를 true로 한다. 한 칸이라도 움직였으면 true를 반환한다.
        /// </summary>
        public bool TrySlide(int ring, int sector, Move move, out int toRing, out int toSector, out bool exit)
        {
            toRing = ring;
            toSector = Wrap(sector);
            exit = false;
            switch (move)
            {
                case Move.In:
                    while (!HasInnerWall(toRing, toSector))
                    {
                        if (toRing == _rings.Length - 1) { exit = true; return true; }
                        toRing++;
                    }
                    break;
                case Move.Out:
                    while (toRing > 0 && !HasInnerWall(toRing - 1, toSector)) toRing--;
                    break;
                case Move.Clockwise:
                    for (int i = 0; i < _sectors && !HasDivider(toRing, toSector + 1); i++) toSector = Wrap(toSector + 1);
                    if (!HasDivider(toRing, toSector + 1)) toSector = Wrap(sector);
                    break;
                case Move.CounterClockwise:
                    for (int i = 0; i < _sectors && !HasDivider(toRing, toSector); i++) toSector = Wrap(toSector - 1);
                    if (!HasDivider(toRing, toSector)) toSector = Wrap(sector);
                    break;
            }
            return toRing != ring || toSector != Wrap(sector);
        }

        /// <summary>
        /// 고리 번호(소수 가능)의 가운데 반지름을 계산한다. 고리 번호가 커지면 동공 쪽으로 들어가고 0 밑으로는 내려가지 않는다.
        /// ring을 사용하며, 로컬 반지름을 반환한다.
        /// </summary>
        public float RingMid(float ring) => Mathf.Max(0f, _outerRadius - (ring + 0.5f) * RingWidth);

        /// <summary>
        /// 고리의 안쪽 반지름을 계산한다.
        /// ring을 사용하며, 로컬 반지름을 반환한다.
        /// </summary>
        public float RingInner(int ring) => _outerRadius - (ring + 1) * RingWidth;

        /// <summary>
        /// 고리의 바깥 반지름을 계산한다.
        /// ring을 사용하며, 로컬 반지름을 반환한다.
        /// </summary>
        public float RingOuter(int ring) => _outerRadius - ring * RingWidth;

        /// <summary>
        /// 칸 사이 선의 각도를 계산한다. 선 0은 12시이고 번호가 커지면 시계 방향으로 돈다.
        /// line(소수 가능)을 사용하며, 반시계 방향 각도(도, 0 = 오른쪽)를 반환한다.
        /// </summary>
        public float LineAngle(float line) => 90f - line * SectorDeg;

        /// <summary>
        /// 고리와 칸 번호(소수 가능)가 가리키는 칸 가운데의 로컬 좌표를 계산한다.
        /// ring, sector를 사용하며, 판 기준 로컬 좌표를 반환한다.
        /// </summary>
        public Vector3 LocalPoint(float ring, float sector) => Shapes.Polar(RingMid(ring), LineAngle(sector + 0.5f));
    }
}
