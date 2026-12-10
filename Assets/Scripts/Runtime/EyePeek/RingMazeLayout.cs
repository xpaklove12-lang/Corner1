using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>노드에서 날아가는 방향. 안쪽, 바깥쪽은 층 경계를 넘고, 시계, 반시계는 같은 층 안을 돈다.</summary>
    public enum RingFlyDirection { Inward, Outward, Clockwise, CounterClockwise }

    /// <summary>노드 종류. Rotating은 자기 층과 함께 돌고, Fixed는 화면에 고정된다.</summary>
    public enum RingNodeKind { Rotating, Fixed }

    /// <summary>
    /// 링 미로 한 스테이지의 배치. 층(0이 가장 바깥), 층마다 뚫린 칸과 벽, 노드, 워프홀 쌍, 시작 노드를 담는다. 노드는 32개까지 둔다.
    /// 칸 번호는 맨 위에서 시작해 시계 방향으로 센다. 뚫린 칸, 벽, 워프홀은 층 기준이다.
    /// </summary>
    [Serializable]
    public class RingMazeLayout
    {
        [Tooltip("한 층을 나누는 칸 수")]
        [SerializeField, Range(4, 24)] private int _sectors = 8;
        [Tooltip("층 목록. 0번이 가장 바깥(위층) 층이다")]
        [SerializeField] private RingLayer[] _rings = new RingLayer[0];
        [Tooltip("노드 목록")]
        [SerializeField] private RingNode[] _nodes = new RingNode[0];
        [Tooltip("워프홀 쌍 목록. 한쪽에 날아 들어가면 짝 구멍에서 나와 같은 방향으로 계속 난다")]
        [SerializeField] private RingWarp[] _warps = new RingWarp[0];
        [Tooltip("플레이어가 처음 붙어 있는 노드 번호")]
        [SerializeField, Min(0)] private int _startNode;

        public int Sectors => _sectors;
        public int RingCount => _rings.Length;
        public int NodeCount => _nodes.Length;
        public int WarpCount => _warps.Length;
        public int StartNode => _startNode;

        /// <summary>
        /// 층 번호로 층 배치를 찾는다.
        /// ring을 사용하며, 그 층의 RingLayer를 반환한다.
        /// </summary>
        public RingLayer Ring(int ring) => _rings[ring];

        /// <summary>
        /// 노드 번호로 노드를 찾는다.
        /// index를 사용하며, 그 RingNode를 반환한다.
        /// </summary>
        public RingNode Node(int index) => _nodes[index];

        /// <summary>
        /// 번호로 워프홀 쌍을 찾는다.
        /// index를 사용하며, 그 RingWarp를 반환한다.
        /// </summary>
        public RingWarp Warp(int index) => _warps[index];

        /// <summary>
        /// 칸 번호를 0 ~ 칸 수-1 범위로 감는다.
        /// sector를 사용하며, 감은 칸 번호를 반환한다.
        /// </summary>
        public int Wrap(int sector) => ((sector % _sectors) + _sectors) % _sectors;
    }

    /// <summary>층 하나의 배치. 안쪽 경계에서 뚫린 칸, 칸 사이 벽, 시작 회전을 담는다.</summary>
    [Serializable]
    public class RingLayer
    {
        [Tooltip("이 층 안쪽 경계에서 뚫린 칸. 이 칸으로만 안쪽 층과 오간다. 비우면 막힌 층이 된다. 가장 안쪽 층은 동공을 감싸는 경계라 돌지 않으며, 칸을 화면 기준으로 센다")]
        [SerializeField] private int[] _gaps = new int[0];
        [Tooltip("벽이 있는 칸 경계(층 기준). 값 s는 칸 s와 시계 방향 다음 칸 사이의 벽이다")]
        [SerializeField] private int[] _walls = new int[0];
        [Tooltip("시작할 때 이 층이 시계 방향으로 돌아가 있는 칸 수")]
        [SerializeField] private int _startTurn;

        public int[] Gaps => _gaps;
        public int[] Walls => _walls;
        public int StartTurn => _startTurn;

        /// <summary>
        /// 안쪽 경계의 칸이 뚫려 있는지 확인한다.
        /// 층 기준 sector를 사용하며, 뚫렸으면 true를 반환한다.
        /// </summary>
        public bool HasGap(int sector) => Array.IndexOf(_gaps, sector) >= 0;

        /// <summary>
        /// 칸 sector와 시계 방향 다음 칸 사이에 벽이 있는지 확인한다.
        /// 층 기준 sector를 사용하며, 벽이 있으면 true를 반환한다.
        /// </summary>
        public bool HasWall(int sector) => Array.IndexOf(_walls, sector) >= 0;
    }

    /// <summary>노드 하나. 종류, 놓인 층과 칸, 날아가는 방향, 한 번 떠나면 사라지는지를 담는다.</summary>
    [Serializable]
    public class RingNode
    {
        [Tooltip("Rotating: 층과 함께 돈다 / Fixed: 화면에 고정")]
        [SerializeField] private RingNodeKind _kind;
        [Tooltip("노드가 놓인 층 (0이 가장 바깥)")]
        [SerializeField, Min(0)] private int _ring;
        [Tooltip("노드가 놓인 칸. 회전 노드는 층 기준, 고정 노드는 화면 기준이다")]
        [SerializeField, Min(0)] private int _sector;
        [Tooltip("스페이스를 누르면 날아가는 방향")]
        [SerializeField] private RingFlyDirection _direction;
        [Tooltip("켜면 이 노드에서 한 번 날아가 다른 노드나 동공에 닿으면 노드가 사라진다. 사라진 자리는 빈 칸처럼 지나간다. 벽에 막혀 돌아오면 남는다")]
        [SerializeField] private bool _oneShot;

        public RingNodeKind Kind => _kind;
        public bool OneShot => _oneShot;
        public int Ring => _ring;
        public int Sector => _sector;
        public RingFlyDirection Direction => _direction;
    }

    /// <summary>워프홀 한 쌍. 두 구멍은 각자 놓인 층과 함께 돈다.</summary>
    [Serializable]
    public class RingWarp
    {
        [Tooltip("첫 구멍이 놓인 층")]
        [SerializeField, Min(0)] private int _ringA;
        [Tooltip("첫 구멍이 놓인 칸(층 기준)")]
        [SerializeField, Min(0)] private int _sectorA;
        [Tooltip("짝 구멍이 놓인 층")]
        [SerializeField, Min(0)] private int _ringB;
        [Tooltip("짝 구멍이 놓인 칸(층 기준)")]
        [SerializeField, Min(0)] private int _sectorB;

        public int RingA => _ringA;
        public int SectorA => _sectorA;
        public int RingB => _ringB;
        public int SectorB => _sectorB;
    }
}
