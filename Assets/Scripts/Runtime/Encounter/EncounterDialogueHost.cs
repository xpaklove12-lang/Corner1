using UnityEngine.Localization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 만남의 상태를 대화 화면에 넘긴다. 모드와 장면에 맞춰 상황 글, 대화 칸 글, 선택지, 공통 선택지를 고르고, 고른 선택지를 대화 진행에 넘긴다.
    /// 디렉터가 IDialogueHost로 대화 화면에 내보이며, 에디트 모드 미리보기에서도 같은 값을 쓴다.
    /// </summary>
    public class EncounterDialogueHost
    {
        private readonly EyeMazeDirector _director;
        // 책상 화면의 필드 글 상자에서 넘어온 지금 줄과 말하는 사람. 줄이 비어 있으면 만남 내용을 보인다.
        private string _fieldLine = "";
        private string _fieldSpeaker = "";

        /// <summary>
        /// 상태를 읽을 디렉터를 받아 만든다.
        /// director를 사용하며, 읽을 대상을 정한다.
        /// </summary>
        public EncounterDialogueHost(EyeMazeDirector director) => _director = director;

        /// <summary>
        /// 대화 칸에 보일 책상 화면의 필드 줄을 정한다.
        /// line과 speaker를 사용하며, _fieldLine과 _fieldSpeaker를 바꾼다.
        /// </summary>
        public void SetFieldLine(string line, string speaker)
        {
            _fieldLine = line ?? "";
            _fieldSpeaker = speaker ?? "";
        }

        /// <summary>
        /// 책상 화면의 필드 줄 하나만 대화 칸에 채운다. 상담 대화의 넘겨 읽는 줄과 같은 모양이 되게 선택지와 상황 글은 비운다.
        /// view, _fieldLine, _fieldSpeaker를 사용하며, view의 대화 칸 칸들을 바꾼다.
        /// </summary>
        private void FillFieldLine(DialogueView view)
        {
            bool spoken = _fieldSpeaker.Length > 0;
            // 말하는 사람이 있는 줄은 대화 칸이 말로 알아보도록 큰따옴표로 감싼다.
            view.Message = spoken && !ClientSession.IsSpokenLine(_fieldLine) ? $"\"{_fieldLine}\"" : _fieldLine;
            view.SpeakerName = _fieldSpeaker;
            view.ReadingResponse = true;
            view.DeskScreen = true;
            view.DeskTalk = true;
        }

        /// <summary>
        /// 이번 프레임의 대화 화면 내용을 채운다. 엔딩, 심연, 들여다보기, 대화 장면마다 상황 글을 고르고, 미로 안 대화에서 대화 칸이 비면 장면 글을 대화 칸에 보인다.
        /// view와 디렉터의 모드, 장면, 대화 칸 글, 손님, 조합과 문 앞 대화 상태를 사용하며, view의 칸들을 바꾼다.
        /// </summary>
        public void FillView(DialogueView view)
        {
            if (_fieldLine.Length > 0)
            {
                FillFieldLine(view);
                return;
            }
            EyeMazeDirector d = _director;
            Person p = d.Person;
            // 눈 화면용 인물이 없는 책상 씬에서는 상담 케이스의 이름을 쓴다.
            string personName = p != null ? p.DisplayName : d.Client.ActiveCase != null ? d.Client.ActiveCase.PersonName : "";

            DialogueScript.Node node = d.Dialogue.CurrentNode;
            string sit;
            if (d.CurrentMode == EyeMazeDirector.Mode.Ending)
            {
                EndingDef e = d.Ending.CurrentEnding;
                sit = e != null && !string.IsNullOrEmpty(e.Situation) ? e.Situation : (d.EndingSituation.IsEmpty ? "" : d.EndingSituation.GetLocalizedString(personName));
            }
            else sit = node != null ? node.Situation : d.Client.IdleSituation;
            view.Situation = sit;
            view.IdleSituation = node == null && sit == d.Client.IdleSituation;
            // 책상 화면의 시작 대화와 엔딩은 장면 글을 대화 칸에 보이므로 가운데 창을 띄우지 않는다.
            bool deskTalk = d.SituationInDialogue && (d.CurrentMode == EyeMazeDirector.Mode.Talk || d.CurrentMode == EyeMazeDirector.Mode.Ending);
            view.PopupSituation = !deskTalk;

            // 선택지 결과를 한 줄씩 넘기는 동안에는 선택지를 숨긴다.
            if (d.CurrentMode == EyeMazeDirector.Mode.Talk && !d.Dialogue.IsReadingResponse) view.Choices = d.Dialogue.CurrentChoices();
            view.ShowCommonChoice = d.Dialogue.CanReturnToStart;
            if (view.ShowCommonChoice) view.CommonChoiceText = d.Dialogue.ReturnText;
            view.Message = d.Messages.Text;
            view.ReadingResponse = d.Dialogue.IsReadingResponse;
            view.DeskScreen = d.SituationInDialogue;
            view.DeskTalk = deskTalk;
            view.SpeakerName = d.Client.SpeakerName;
            view.ChoiceKey = node != null ? node.Id : "";
            view.SpaceChooses = d.CurrentMode == EyeMazeDirector.Mode.Talk && !d.Dialogue.TalkKeysBlocked;
        }

        /// <summary>
        /// 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
        /// text와 지금 손님을 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        public string Personalize(string text) => _director.Client.Personalize(text);

        /// <summary>
        /// 선택지 끝의 구슬 아이콘 무늬를 단서 플래그로 정한다. 지금은 구슬을 붙이는 선택지가 없다.
        /// orb와 flag를 사용하며, orb의 무늬를 바꾼다.
        /// </summary>
        public void PaintOrb(KeyGraphic orb, string flag) => orb.Seed = KeyGraphic.SeedOf(flag);

        /// <summary>
        /// 대화 칸이 다 올라왔는지와 선택지가 다 나타났는지를 대화 칸 글과 대화 진행에 알린다.
        /// boxRaised, choicesReady를 사용하며, 대화 칸 상태와 숫자키를 받을지를 바꾼다.
        /// </summary>
        public void ReportView(bool boxRaised, bool choicesReady)
        {
            _director.Messages.BoxRaised = boxRaised;
            _director.Dialogue.SetChoicesReady(choicesReady);
        }
    }
}
