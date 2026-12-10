using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 조각 세트를 합친 뒤 내담자와 나누는 대화. 대화 CSV의 장면에서 시작해 상황 글과 선택지를 보이고, 고른 선택지의 반응 줄을 한 줄씩 보인 뒤 다음 장면으로 간다.
    /// 다음 장면이 없으면 끝난다. 엔딩이 걸린 선택지(실패)는 반응을 보인 뒤 같은 장면으로 돌아온다.
    /// 대화하는 동안 그 세트 조각들의 마음의 목소리가 눈 둘레를 계속 떠다닌다. 대화창과 선택지 창은 씬에 둔 UI를 참조만 한다.
    /// </summary>
    public class ClientTalk : MonoBehaviour
    {
        private enum Phase { Idle, Situation, Choosing, Reply }

        [Header("연결")]
        [Tooltip("장면, 선택지, 반응 줄을 읽는 대화 CSV")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("상황 글과 반응 줄을 보이는 아래 대화창")]
        [SerializeField] private FragmentDialogue _dialogue;
        [Tooltip("대화하는 동안 속마음을 띄우는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("선택지 창")]
        [SerializeField] private GameObject _choiceWindow;
        [Tooltip("선택지 버튼. 위에서부터 차례로 쓴다")]
        [SerializeField] private Button[] _choiceButtons;
        [Tooltip("선택지 버튼마다의 글")]
        [SerializeField] private Text[] _choiceLabels;

        [Header("글")]
        [Tooltip("큰따옴표로 시작하는 반응 줄(내담자의 말)에 붙일 이름")]
        [SerializeField, SceneText] private string _clientName = "나디아";

        private DialogueScript _script;
        private Phase _phase = Phase.Idle;
        private DialogueScript.Node _node;
        private DialogueScript.Choice _choice;
        // 지금 보이는 선택지와 반응 줄, 보이는 반응 줄 번호
        private readonly List<DialogueScript.Choice> _shown = new List<DialogueScript.Choice>();
        private string[] _lines = new string[0];
        private int _line;

        /// <summary>대화가 진행 중인지</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        void Awake()
        {
            _script = DialogueScript.Get(_dialogueCsv);
            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                int index = i;
                _choiceButtons[i].onClick.AddListener(() => Choose(index));
            }
            _choiceWindow.SetActive(false);
        }

        void Update()
        {
            switch (_phase)
            {
                case Phase.Situation:
                    // 상황 글이 다 나오면 선택지를 보인다.
                    if (!_dialogue.IsTyping) ShowChoices();
                    break;
                case Phase.Choosing:
                    ReadNumberKeys();
                    break;
                case Phase.Reply:
                    if (!_dialogue.IsOpen) NextLine();
                    break;
            }
        }

        /// <summary>
        /// 장면 id에서 대화를 시작하고, 함께 띄울 조각들의 마음의 목소리를 꺼낸다. 장면이 없으면 아무것도 하지 않는다.
        /// sceneId, voiceFlags(속마음을 띄울 조각 플래그들)와 대화 CSV를 사용하며, _phase, _node, 마음의 목소리, 대화창을 바꾼다.
        /// </summary>
        public void Play(string sceneId, IReadOnlyList<string> voiceFlags)
        {
            DialogueScript.Node node = _script.Find(sceneId);
            if (node == null) return;
            _voice.BeginChorus(voiceFlags);
            Enter(node);
        }

        /// <summary>
        /// 대화를 바로 멈추고 대화창, 선택지 창, 마음의 목소리를 숨긴다. 진행 중이 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, _phase, 대화창, 선택지 창, 마음의 목소리를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            _choiceWindow.SetActive(false);
            _dialogue.HideNow();
            _voice.EndChorus(true);
        }

        /// <summary>
        /// 장면에 들어가 상황 글을 대화창에 쓴다. 글이 다 나오면 선택지를 보인다.
        /// node를 사용하며, _node, _phase, 대화창을 바꾼다.
        /// </summary>
        private void Enter(DialogueScript.Node node)
        {
            _node = node;
            _choiceWindow.SetActive(false);
            _dialogue.Say(null, node.Situation, false);
            _phase = Phase.Situation;
        }

        /// <summary>
        /// 지금 장면의 선택지를 버튼에 채워 선택지 창을 보이고 첫 버튼을 고른다. 버튼보다 많은 선택지는 보이지 않는다.
        /// _node의 선택지, _choiceButtons, _choiceLabels를 사용하며, _shown, 버튼의 보이는지와 글, 선택지 창, EventSystem의 선택, _phase를 바꾼다.
        /// </summary>
        private void ShowChoices()
        {
            _shown.Clear();
            foreach (DialogueScript.Choice choice in _node.Choices)
            {
                if (_shown.Count < _choiceButtons.Length) _shown.Add(choice);
            }
            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                bool used = i < _shown.Count;
                _choiceButtons[i].gameObject.SetActive(used);
                if (used) _choiceLabels[i].text = $"{i + 1}. {_shown[i].Text}";
            }
            _choiceWindow.SetActive(true);
            if (EventSystem.current != null && _shown.Count > 0) EventSystem.current.SetSelectedGameObject(_choiceButtons[0].gameObject);
            _phase = Phase.Choosing;
        }

        /// <summary>
        /// 숫자 키 1~4로 그 번호의 선택지를 고른다.
        /// Keyboard.current와 _shown을 사용하며, 눌린 번호가 있으면 그 선택지를 고른다.
        /// </summary>
        private void ReadNumberKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int i = 0; i < keys.Length && i < _shown.Count; i++)
            {
                if (kb[keys[i]].wasPressedThisFrame)
                {
                    Choose(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 선택지 하나를 골라 선택지 창을 닫고 반응 줄을 처음부터 보인다. 반응 줄이 없으면 바로 다음으로 간다.
        /// index와 _shown을 사용하며, _choice, _lines, _line, _phase, 선택지 창을 바꾼다.
        /// </summary>
        private void Choose(int index)
        {
            if (_phase != Phase.Choosing || index < 0 || index >= _shown.Count) return;
            _choice = _shown[index];
            _choiceWindow.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            _lines = string.IsNullOrEmpty(_choice.Response) ? new string[0] : _choice.Response.Split('\n');
            _line = -1;
            _phase = Phase.Reply;
            NextLine();
        }

        /// <summary>
        /// 다음 반응 줄을 대화창에 쓴다. 큰따옴표로 시작하는 줄은 내담자의 말이라 이름을 붙이고 따옴표를 뗀다. 줄을 다 보이면 다음 장면으로 간다.
        /// _lines, _line, _clientName을 사용하며, _line과 대화창을 바꾼다.
        /// </summary>
        private void NextLine()
        {
            _line++;
            if (_line >= _lines.Length)
            {
                FinishChoice();
                return;
            }
            string line = _lines[_line];
            bool spoken = ClientSession.IsSpokenLine(line);
            _dialogue.Say(spoken ? Strings.Scene(_clientName) : null, spoken ? DialogueUI.Unquote(line) : line, true);
        }

        /// <summary>
        /// 고른 선택지의 반응을 다 보인 뒤 갈 곳을 정한다. 엔딩이 걸린 선택지는 같은 장면으로 돌아오고, 다음 장면이 있으면 그 장면으로, 없으면 대화를 끝낸다.
        /// _choice, _node, 대화 CSV를 사용하며, _phase, 대화창, 마음의 목소리를 바꾼다.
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
