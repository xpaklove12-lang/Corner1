using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기억 조각 세트를 합친 뒤 내담자와 나누는 대화. 대화 CSV의 장면에서 시작해 상황 글과 선택지를 보이고, 고른 선택지의 반응 줄을 한 줄씩 보인 뒤 다음 장면으로 간다.
    /// 다음 장면이 없으면 끝난다. 엔딩이 걸린 선택지(실패)는 반응을 보인 뒤 같은 장면으로 돌아온다.
    /// 대화하는 동안 그 세트 조각들의 마음의 목소리가 눈 둘레를 계속 떠다닌다. 글과 선택지는 FragmentDialogue를 거쳐 공통 대화 화면에 보인다.
    /// </summary>
    public class ClientTalk : MonoBehaviour
    {
        private enum Phase { Idle, Choosing, Reply }

        [Header("연결")]
        [Tooltip("장면, 선택지, 반응 줄을 읽는 대화 CSV")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("상황 글, 선택지, 반응 줄을 공통 대화 화면에 넘기는 대화")]
        [SerializeField] private FragmentDialogue _dialogue;
        [Tooltip("대화하는 동안 속마음을 띄우는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;

        [Header("글")]
        [Tooltip("큰따옴표로 시작하는 줄(내담자의 말)의 이름 칸과 대화 기록에 쓸 이름")]
        [SerializeField, SceneText] private string _clientName = "나디아";

        private DialogueScript _script;
        private Phase _phase = Phase.Idle;
        private DialogueScript.Node _node;
        private DialogueScript.Choice _choice;
        // 지금 보이는 선택지와 그 글, 반응 줄, 보이는 반응 줄 번호
        private readonly List<DialogueScript.Choice> _shown = new List<DialogueScript.Choice>();
        private readonly List<string> _shownTexts = new List<string>();
        private string[] _lines = new string[0];
        private int _line;

        /// <summary>대화가 진행 중인지</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        void Awake()
        {
            _script = DialogueScript.Get(_dialogueCsv);
        }

        void Update()
        {
            // 반응 줄을 넘기면 다음 줄을 쓴다. 선택지는 FragmentDialogue가 고른 번호로 Choose를 부른다.
            if (_phase == Phase.Reply && !_dialogue.IsOpen) NextLine();
        }

        /// <summary>
        /// 장면 id에서 대화를 시작하고, 함께 띄울 조각들의 마음의 목소리를 꺼낸다. 장면이 없으면 아무것도 하지 않는다.
        /// sceneId, voiceFlags(속마음을 띄울 조각 플래그들)와 대화 CSV를 사용하며, _phase, _node, 마음의 목소리, 대화 화면을 바꾼다.
        /// </summary>
        public void Play(string sceneId, IReadOnlyList<string> voiceFlags)
        {
            DialogueScript.Node node = _script.Find(sceneId);
            if (node == null) return;
            _voice.BeginChorus(voiceFlags);
            Enter(node);
        }

        /// <summary>
        /// 대화를 바로 멈추고 대화 칸, 선택지, 마음의 목소리를 숨긴다. 진행 중이 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, _phase, 대화 칸, 선택지, 마음의 목소리를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            _dialogue.HideNow();
            _voice.EndChorus(true);
        }

        /// <summary>
        /// 장면에 들어가 상황 글과 선택지를 대화 화면에 보인다. 선택지는 상황 글이 다 나온 뒤에 나타난다.
        /// node와 그 선택지를 사용하며, _node, _shown, _shownTexts, _phase, 대화 화면을 바꾼다.
        /// </summary>
        private void Enter(DialogueScript.Node node)
        {
            _node = node;
            _shown.Clear();
            _shownTexts.Clear();
            foreach (DialogueScript.Choice choice in node.Choices)
            {
                _shown.Add(choice);
                _shownTexts.Add(choice.Text);
            }
            _dialogue.Ask(Strings.Scene(_clientName), node.Situation, _shownTexts, Choose);
            _phase = Phase.Choosing;
        }

        /// <summary>
        /// 고른 선택지의 반응 줄을 처음부터 보인다. 반응 줄이 없으면 바로 다음으로 간다.
        /// index와 _shown을 사용하며, _choice, _lines, _line, _phase를 바꾼다.
        /// </summary>
        private void Choose(int index)
        {
            if (_phase != Phase.Choosing || index < 0 || index >= _shown.Count) return;
            _choice = _shown[index];
            _lines = string.IsNullOrEmpty(_choice.Response) ? new string[0] : _choice.Response.Split('\n');
            _line = -1;
            _phase = Phase.Reply;
            NextLine();
        }

        /// <summary>
        /// 다음 반응 줄을 대화 화면에 쓴다. 큰따옴표로 시작하는 줄은 대화 화면이 내담자의 말로 이름 칸과 함께 보인다. 줄을 다 보이면 다음 장면으로 간다.
        /// _lines, _line, _clientName을 사용하며, _line과 대화 화면을 바꾼다.
        /// </summary>
        private void NextLine()
        {
            _line++;
            if (_line >= _lines.Length)
            {
                FinishChoice();
                return;
            }
            _dialogue.Say(Strings.Scene(_clientName), _lines[_line]);
        }

        /// <summary>
        /// 고른 선택지의 반응을 다 보인 뒤 갈 곳을 정한다. 엔딩이 걸린 선택지는 같은 장면으로 돌아오고, 다음 장면이 있으면 그 장면으로, 없으면 대화를 끝낸다.
        /// _choice, _node, 대화 CSV를 사용하며, _phase, 대화 화면, 마음의 목소리를 바꾼다.
        /// </summary>
        private void FinishChoice()
        {
            if (!string.IsNullOrEmpty(_choice.Ending))
            {
                Enter(_node);
                return;
            }
            DialogueScript.Node next = _script.Find(_choice.Goto);
            if (next != null)
            {
                Enter(next);
                return;
            }
            _phase = Phase.Idle;
            _dialogue.Close();
            _voice.EndChorus(false);
        }
    }
}
