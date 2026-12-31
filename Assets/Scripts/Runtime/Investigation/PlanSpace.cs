using System;

using UnityEngine;

namespace EyeMaze
{
    internal enum DoorSide { North, East, South, West }
    internal enum StructureKind { Stairs, Lift, Tanks, Utility }

    /// <summary>복도에서 보이는 부속 공간의 종류와 위치, 열리는 쪽을 기록한다.</summary>
    [Serializable]
    internal sealed class PlanStructure
    {
        [SerializeField] private StructureKind _kind;
        [SerializeField] private RectInt _bounds;
        [SerializeField] private DoorSide _door;

        internal StructureKind Kind => _kind;
        internal PlanSpace Space => new PlanSpace(_bounds, _door);
    }

    /// <summary>출입문이 위에 오도록 본 방 내부 좌표와 실제 도면 좌표 사이를 변환한다.</summary>
    internal readonly struct PlanSpace
    {
        private readonly RectInt _room;
        private readonly DoorSide _door;

        internal int Width => Sideways ? _room.height : _room.width;
        internal int Depth => Sideways ? _room.width : _room.height;
        internal RectInt Bounds => _room;
        private bool Sideways => _door == DoorSide.East || _door == DoorSide.West;

        /// <summary>평면도의 방 room과 출구 방향 door를 기준으로 좌표계를 설정한다.</summary>
        internal PlanSpace(RectInt room, DoorSide door)
        {
            _room = room;
            _door = door;
        }

        /// <summary>출구를 바라볼 때 왼쪽 위에서 x, y만큼 떨어진 점의 도면 좌표를 반환한다.</summary>
        internal Vector2Int Point(int x, int y) => _door switch
        {
            DoorSide.East => new Vector2Int(_room.xMax - y, _room.y + x),
            DoorSide.South => new Vector2Int(_room.xMax - x, _room.yMax - y),
            DoorSide.West => new Vector2Int(_room.x + y, _room.yMax - x),
            _ => new Vector2Int(_room.x + x, _room.y + y)
        };

        /// <summary>로컬 사각형의 왼쪽 위 x, y와 크기 w, h를 회전해 지도에서 차지하는 영역을 반환한다.</summary>
        internal RectInt Area(int x, int y, int w, int h)
        {
            Vector2Int a = Point(x, y);
            Vector2Int b = Point(x + w, y + h);
            return new RectInt(Vector2Int.Min(a, b), Vector2Int.Max(a, b) - Vector2Int.Min(a, b));
        }
    }
}
