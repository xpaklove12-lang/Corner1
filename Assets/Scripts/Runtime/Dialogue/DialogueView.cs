using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 대화 화면이 이번 프레임에 보일 내용. IDialogueHost.FillView가 채우고 DialogueUI가 읽는다.
    /// 글은 이름 채우기 전의 원래 글이다.
    /// </summary>
    public class DialogueView
    {
        /// <summary>상황 글</summary>
        public string Situation;
        /// <summary>상황 글이 바뀌면 가운데 상황 창으로 띄울지</summary>
        public bool PopupSituation;
        /// <summary>상황 글이 기다릴 때의 글인지. 이 글로 상황 창이 열리면 그 줄의 소리를 낸다.</summary>
        public bool IdleSituation;
        /// <summary>대화 칸 글</summary>
        public string Message;
        /// <summary>대화 칸 글이 넘겨 가며 읽는 대답 줄인지. 이때는 공통 선택지가 있어도 넘김 표시를 보인다.</summary>
        public bool ReadingResponse;
        /// <summary>대화 칸 글이 파편 조사 글이라 따옴표가 있어도 서술로 보는지</summary>
        public bool InvestigationLine;
        /// <summary>책상 화면이라 판을 책상 화면 자리에 두고 아래에서 올리는지</summary>
        public bool DeskScreen;
        /// <summary>책상 화면의 대화나 엔딩 중이라 주인공 줄을 기울이고 대화 칸 내리기를 받는지</summary>
        public bool DeskTalk;
        /// <summary>보일 선택지</summary>
        public IReadOnlyList<DialogueRunner.ChoiceView> Choices = Array.Empty<DialogueRunner.ChoiceView>();
        /// <summary>선택지 끝에 공통 선택지를 보일지</summary>
        public bool ShowCommonChoice;
        /// <summary>공통 선택지 글</summary>
        public string CommonChoiceText;
        /// <summary>이름 칸에 쓸 말하는 사람의 원래 이름</summary>
        public string SpeakerName;
        /// <summary>선택지 목록이 바뀌었는지 알기 위한 구분 키. 보이는 버튼 수와 함께 보며, 바뀌면 커서가 첫 줄로 간다.</summary>
        public string ChoiceKey;
        /// <summary>선택지 커서가 있을 때 Space로 고른 선택지를 누를지</summary>
        public bool SpaceChooses;

        /// <summary>
        /// 모든 칸을 비운다. 구현이 채우지 않은 칸이 지난 프레임 값으로 남지 않게 FillView 전에 부른다.
        /// 입력값은 없으며, 모든 칸을 기본값으로 바꾼다.
        /// </summary>
        public void Clear()
        {
            Situation = "";
            PopupSituation = false;
            IdleSituation = false;
            Message = "";
            ReadingResponse = false;
            InvestigationLine = false;
            DeskScreen = false;
            DeskTalk = false;
            Choices = Array.Empty<DialogueRunner.ChoiceView>();
            ShowCommonChoice = false;
            CommonChoiceText = "";
            SpeakerName = "";
            ChoiceKey = "";
            SpaceChooses = false;
        }
    }
}
