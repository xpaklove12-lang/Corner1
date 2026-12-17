using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 한붓그리기 스테이지 하나의 배치를 담는 에셋. 동그란 길의 수, 칸 수, 시작점, 동공 입구, 지나야 할 점, 끊긴 길, 반대편 선이 있는지를 담는다.
    /// 칸 번호는 맨 위에서 시작해 시계 방향으로 센다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/홍채 한붓그리기 스테이지", fileName = "IrisStrokeStage")]
    public class IrisStrokeStage : ScriptableObject
    {
        [Header("크기")]
        [Tooltip("동그란 길의 수. 0번이 가장 바깥이다")]
        [SerializeField, Range(1, 6)] private int _rings = 3;
        [Tooltip("한 바퀴를 나누는 칸 수")]
        [SerializeField, Range(3, 16)] private int _sectors = 8;

        [Header("규칙")]
        [Tooltip("켜면 중심을 사이에 둔 반대편에도 선이 똑같이 생긴다. 두 선은 서로 닿을 수 없고, 점은 어느 선이 지나도 된다. 칸 수는 짝수여야 하고, 동공 입구는 서로 반대편에 짝으로 둔다")]
        [SerializeField] private bool _mirrored;

        [Header("자리")]
        [Tooltip("시작점이 놓인 칸. 시작점은 늘 가장 바깥 길에 있다")]
        [SerializeField, Min(0)] private int _startSector;
        [Tooltip("가장 안쪽 길에서 동공으로 들어가는 칸")]
        [SerializeField] private int[] _pupilEntrances = new int[0];
        [Tooltip("모두 지나야 동공이 열리는 점")]
        [SerializeField] private IrisStrokeSpot[] _points = new IrisStrokeSpot[0];

        [Header("끊긴 길")]
        [Tooltip("이 자리에서 시계 방향 다음 칸으로 가는 길이 없다")]
        [SerializeField] private IrisStrokeSpot[] _brokenArcs = new IrisStrokeSpot[0];
        [Tooltip("이 자리에서 한 층 안쪽으로 가는 길이 없다")]
        [SerializeField] private IrisStrokeSpot[] _brokenSpokes = new IrisStrokeSpot[0];

        public int Rings => _rings;
        public int Sectors => _sectors;
        public bool Mirrored => _mirrored;
        public int StartSector => _startSector;
        public int[] PupilEntrances => _pupilEntrances;
        public IrisStrokeSpot[] Points => _points;
        public IrisStrokeSpot[] BrokenArcs => _brokenArcs;
        public IrisStrokeSpot[] BrokenSpokes => _brokenSpokes;

        void OnValidate()
        {
            // 칸 수가 홀수면 정반대 칸이 없다.
            if (_mirrored && _sectors % 2 == 1) _sectors++;
        }
    }

    /// <summary>홍채 위 갈림길 하나의 자리. 층(0이 가장 바깥)과 칸을 담는다.</summary>
    [Serializable]
    public struct IrisStrokeSpot
    {
        [Tooltip("층 (0이 가장 바깥)")]
        [SerializeField, Min(0)] private int _ring;
        [Tooltip("칸 (맨 위가 0, 시계 방향)")]
        [SerializeField, Min(0)] private int _sector;

        public int Ring => _ring;
        public int Sector => _sector;
    }
}
