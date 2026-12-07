using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 심장부 테스트 씬에서 미로를 거치지 않고 심장부 대면을 바로 시작한다. R로 처음부터 하면 다시 시작한다.
    /// </summary>
    public class HeartTestStarter : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private HeartCore _heartCore;

        // 이미 대면을 시작해 둔 판의 다시 하기 횟수
        private int _startedCount = -1;

        void LateUpdate()
        {
            if (_startedCount == _director.ResetCount || !_director.AcceptInput) return;
            // 씬을 바로 실행하면 시작 대화에 있으므로 먼저 미로 상태로 넘긴다.
            if (!_director.MazeStage) _director.Explorer.StartMazeNow();
            if (_director.CurrentMode != EyeMazeDirector.Mode.Gaze) return;
            _startedCount = _director.ResetCount;
            _heartCore.TryBegin();
        }
    }
}
