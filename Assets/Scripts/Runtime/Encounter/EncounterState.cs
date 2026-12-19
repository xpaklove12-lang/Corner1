using System;
using System.Collections.Generic;

using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남 한 번의 진행 상태. 지금 모드, 지금 장면과 지나온 장면, 대화 칸 글을 담는다.
    /// 디렉터에 직렬화해 두어 에디트 모드의 디렉터 인스펙터 조작도 되돌릴 수 있다. 판정은 EncounterJudge가 한다.
    /// </summary>
    [Serializable]
    public class EncounterState
    {
        [SerializeField] private Mode _mode = Mode.Talk;
        [Tooltip("지금 대화 장면 id (대화 CSV의 node)")]
        [SerializeField] private string _currentNodeId;
        [Tooltip("지나온 장면 id들. '다른 질문을 해볼까요?'를 고르면 하나씩 되돌아간다")]
        [SerializeField] private List<string> _nodeHistory = new List<string>();
        [SerializeField, TextArea(2, 5)] private string _message;

        /// <summary>대화와 엔딩 가운데 지금 모드</summary>
        public Mode Mode { get => _mode; set => _mode = value; }

        /// <summary>지금 대화 장면 id</summary>
        public string CurrentNodeId { get => _currentNodeId; set => _currentNodeId = value; }

        /// <summary>지나온 장면 id들</summary>
        public List<string> NodeHistory => _nodeHistory;

        /// <summary>대화 칸 글</summary>
        public string Message { get => _message; set => _message = value; }

        /// <summary>시작 대화가 다음 씬으로 넘어가기를 요청했는지</summary>
        public bool NextSceneRequested { get; set; }

        /// <summary>책상 화면을 쓰는 씬인지. GameFlow가 시작할 때 알린다</summary>
        public bool DeskView { get; set; }

        /// <summary>시작 대화의 장면 상황 글을 대화 칸에 띄울지. 책상 화면의 시작 대화 동안 켜진다</summary>
        public bool SituationInDialogue { get; set; }

        /// <summary>상담을 처음부터 다시 시작한 횟수</summary>
        public int ResetCount { get; set; }

        /// <summary>지난 프레임에 글자가 찍히는 중이었는지</summary>
        public bool TypingPrev { get; set; }
    }
}
