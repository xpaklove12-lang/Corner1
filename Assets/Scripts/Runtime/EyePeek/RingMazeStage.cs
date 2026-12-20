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

        [Header("상담에 따른 길 변화")]
        [Tooltip("켜지면 대체 판의 길만 사용한다. 입구별 기억은 원래 판을 따른다.")]
        [SerializeField] private string _openWhen;
        [SerializeField] private RingMazeStage _openPath;

        public RingMemoryFork MemoryFork => _memoryFork;

        /// <summary>이 스테이지의 배치</summary>
        public RingMazeLayout Layout => _layout;

        /// <summary>
        /// 현재 상담 플래그와 이 판의 조건을 비교해 사용할 길을 반환한다.
        /// 에디터 미리보기와 대체 판이 없는 경우에는 원래 배치를 반환한다.
        /// </summary>
        public RingMazeLayout ResolveLayout()
        {
            bool open = Application.isPlaying && _openPath != null && !string.IsNullOrEmpty(_openWhen) && Flags.IsOn(_openWhen);
            return open ? _openPath.Layout : _layout;
        }
    }
}
