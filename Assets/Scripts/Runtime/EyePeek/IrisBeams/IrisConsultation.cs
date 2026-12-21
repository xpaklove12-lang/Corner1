using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>한 판에서 드러난 속마음을 읽고 질문에 대한 답과 공통 대화까지 이어 준다.</summary>
    public sealed class IrisConsultation : MonoBehaviour
    {
        [Header("빛 퍼즐 상담")]
        [SerializeField] private TextAsset _dialogueCsv;
        [SerializeField] private FragmentDialogue _dialogue;
        [SerializeField] private PeekSceneFlow _sceneFlow;
        [SerializeField, SceneText] private string _guestName = "달튼";
        [SerializeField, SceneText] private string _playerName = "상담사";
        [SerializeField, SceneText] private string _question = "달튼에게 뭐라고 할까?";
        [SerializeField] private IrisMemoryReader _reader = new IrisMemoryReader();

        /// <summary>stage의 조각을 total과 view에 맞게 보여 주고, 열람을 마치면 질문과 답변 및 합류 장면을 진행한다.</summary>
        internal IEnumerator Read(int stage, int total, IrisView view)
        {
            DialogueScript script = DialogueScript.Get(_dialogueCsv);
            DialogueScript.Node memory = script.FindTrigger($"iris:{stage + 1}");
            if (stage == 0) ConsultationMemories.Clear();
            yield return _reader.Collect(memory.SituationLines, total, view);

            DialogueScript.Choice answer = null;
            _dialogue.Ask("", Strings.Scene(_question), memory.Choices.ConvertAll(c => c.Text),
                index => answer = memory.Choices[index]);
            while (answer == null) yield return null;

            if (!string.IsNullOrEmpty(answer.Response))
            {
                foreach (string line in answer.Response.Split('\n'))
                {
                    bool player = script.IsThought(line);
                    yield return Say(Strings.Scene(player ? _playerName : _guestName), line, player);
                }
            }

            DialogueScript.Node followUp = script.Find(answer.Goto);
            yield return ReadLines(followUp);
        }

        /// <summary>굴절 벽이 보이는 순간 대사 원본에서 해당 장면을 찾아 주인공의 독백을 보여 준다.</summary>
        internal IEnumerator NoticeBend() => ReadLines(DialogueScript.Get(_dialogueCsv).FindTrigger("iris:bend"));

        /// <summary>node의 줄을 순서대로 읽고 마지막 줄을 넘겼을 때 대화창을 닫는다.</summary>
        private IEnumerator ReadLines(DialogueScript.Node node)
        {
            if (node != null)
                foreach (string line in node.SituationLines)
                    yield return Say(node.Speaker, line);
            _dialogue.Close();
        }

        /// <summary>speaker와 text, 주인공 발화 여부를 대화창에 넘기고 해당 줄을 다 읽을 때까지 기다린다.</summary>
        private IEnumerator Say(string speaker, string text, bool player = false)
        {
            _dialogue.Say(speaker, text, player);
            while (_dialogue.IsOpen) yield return null;
        }

        /// <summary>마지막 상담 대화가 끝나면 연결된 전환을 통해 책상 화면으로 돌아간다.</summary>
        internal void Finish() => _sceneFlow.Finish();
    }
}
