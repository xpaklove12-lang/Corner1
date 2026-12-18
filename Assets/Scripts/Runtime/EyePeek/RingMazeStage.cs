using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 스테이지 하나의 배치를 담는 에셋. 링 미로의 스테이지 목록에 순서대로 놓아 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/링 미로 스테이지", fileName = "RingMazeStage")]
    public class RingMazeStage : ScriptableObject
    {
        [Header("미로")]
        [Tooltip("층, 뚫린 칸, 벽, 노드, 워프홀, 시작 노드와 시작 회전")]
        [SerializeField] private RingMazeLayout _layout = new RingMazeLayout();
        [SerializeField] private RingMemoryFork _memoryFork = new RingMemoryFork();

        public RingMemoryFork MemoryFork => _memoryFork;

        /// <summary>이 스테이지의 배치</summary>
        public RingMazeLayout Layout => _layout;
    }
}
