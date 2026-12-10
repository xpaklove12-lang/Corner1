namespace EyeMaze
{
    /// <summary>
    /// 대화 화면(대화 칸, 이름 칸, 선택지, 상황 창)이 보일 내용을 묻고 고른 것을 알리는 곳.
    /// 상담의 디렉터와 눈 실험의 대화가 각자 구현하고, 대화 화면은 어느 쪽인지 모른 채 이것만 본다.
    /// </summary>
    public interface IDialogueHost
    {
        /// <summary>대화 화면이 입력을 받아도 되는지</summary>
        bool AcceptInput { get; }

        /// <summary>
        /// 이번 프레임에 대화 화면에 보일 내용을 채운다.
        /// view를 받아 그 칸들을 바꾼다.
        /// </summary>
        void FillView(DialogueView view);

        /// <summary>
        /// 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
        /// text를 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        string Personalize(string text);

        /// <summary>
        /// 선택지 글 끝의 구슬 아이콘에 그 단서의 무늬, 깨짐, 몫, 색을 칠한다.
        /// orb와 flag(답이 쓰는 단서)를 사용하며, orb의 모양을 바꾼다.
        /// </summary>
        void PaintOrb(KeyGraphic orb, string flag);

        /// <summary>
        /// 화면 번호 index의 선택지를 고른다.
        /// index를 사용하며, 대화 진행 상태를 바꾼다.
        /// </summary>
        void ChooseOption(int index);

        /// <summary>
        /// 공통 선택지를 고른다.
        /// 입력값은 없으며, 대화 진행 상태를 바꾼다.
        /// </summary>
        void ChooseCommonChoice();

        /// <summary>
        /// Play 중 매 프레임 대화 칸이 다 올라왔는지와 선택지가 모두 다 나타났는지를 알린다.
        /// boxRaised(보일 글이 없거나 판이 다 올라옴), choicesReady를 사용하며, 대화 진행 쪽의 기다림 상태를 바꾼다.
        /// </summary>
        void ReportView(bool boxRaised, bool choicesReady);
    }
}
