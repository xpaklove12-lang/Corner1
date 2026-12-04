using System;
using System.Collections.Generic;

using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 만남 한 번의 진행 상태. 지금 모드, 미로 단계, 심연, 파편 읽기, 지금 장면과 지나온 장면, 대화 칸 글을 담는다.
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
        [SerializeField] private bool _inAbyss;

        /// <summary>대화, 들여다보기, 엔딩 가운데 지금 모드</summary>
        public Mode Mode { get => _mode; set => _mode = value; }

        /// <summary>지금 대화 장면 id</summary>
        public string CurrentNodeId { get => _currentNodeId; set => _currentNodeId = value; }

        /// <summary>지나온 장면 id들</summary>
        public List<string> NodeHistory => _nodeHistory;

        /// <summary>대화 칸 글</summary>
        public string Message { get => _message; set => _message = value; }

        /// <summary>미로를 지나 동공 안(심연)에 들어와 있는지</summary>
        public bool InAbyss { get => _inAbyss; set => _inAbyss = value; }

        /// <summary>시작 대화가 끝나 미로 스테이지에 들어와 있는지</summary>
        public bool MazeStage { get; set; }

        /// <summary>주운 파편을 읽는 중인지</summary>
        public bool Reading { get; set; }

        /// <summary>파편을 읽기 시작한 뒤 지난 시간</summary>
        public float ReadT { get; set; }

        /// <summary>시작 대화가 다음 씬으로 넘어가기를 요청했는지</summary>
        public bool NextSceneRequested { get; set; }

        /// <summary>책상 화면을 쓰는 씬인지. GameFlow가 시작할 때 알린다</summary>
        public bool DeskView { get; set; }

        /// <summary>시작 대화의 장면 상황 글을 대화 칸에 띄울지. 책상 화면의 시작 대화 동안 켜진다</summary>
        public bool SituationInDialogue { get; set; }

        /// <summary>켜져 있으면 들여다보는 동안 깜빡임 시간을 세지 않는다</summary>
        public bool BlinkPaused { get; set; }

        /// <summary>단서 칸을 키로 다루는 중이라 시선을 움직이지 않는지</summary>
        public bool PanelBrowsing { get; set; }

        /// <summary>상담을 처음부터 다시 시작한 횟수</summary>
        public int ResetCount { get; set; }

        /// <summary>미로 안에서 R로 다시 시작하는 중인지. 책상 화면이어도 인사 대신 미로로 바로 들어가게 한다</summary>
        public bool RestartToMaze { get; set; }

        /// <summary>지난 프레임에 글자가 찍히는 중이었는지</summary>
        public bool TypingPrev { get; set; }

        /// <summary>눈을 들여다보는 중인지</summary>
        public bool Gazing => _mode == Mode.Gaze;
    }
}
