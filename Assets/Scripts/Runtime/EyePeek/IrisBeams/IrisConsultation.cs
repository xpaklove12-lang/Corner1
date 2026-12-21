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
        [SerializeField] private IrisTalkPortrait _portrait = new IrisTalkPortrait();

        void OnDisable() => _portrait.Restore();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>바로 가기로 건너뛴 count개 기억을 대본과 view에서 읽어 실제 상담의 조각으로 복원한다.</summary>
        internal void RestoreMemories(int count, IrisView view) =>
            _reader.Restore(count, DialogueScript.Get(_dialogueCsv), view);
#endif

        /// <summary>stage의 조각을 total과 view에 맞게 보여 주고, 열람을 마치면 질문과 답변 및 합류 장면을 진행한다.</summary>
        internal IEnumerator Read(int stage, int total, IrisView view)
        {
            DialogueScript script = DialogueScript.Get(_dialogueCsv);
            DialogueScript.Node memory = script.FindTrigger($"iris:{stage + 1}");
            if (stage == 0) ConsultationMemories.Clear();
            yield return _reader.Collect(memory.SituationLines, total, view);

            _portrait.Show(view.Maze, script, memory.SituationLines[0]);
            DialogueScript.Choice answer = null;
            _dialogue.Ask("", Strings.Scene(_question), memory.Choices.ConvertAll(c => c.Text),
                index => answer = memory.Choices[index]);
            while (answer == null) yield return null;
            _portrait.EndChoice();

            if (!string.IsNullOrEmpty(answer.Response))
            {
                foreach (string line in answer.Response.Split('\n'))
                {
                    bool player = script.IsThought(line);
                    yield return Say(Strings.Scene(player ? _playerName : _guestName), line, player);
                }
            }

            DialogueScript.Node followUp = script.Find(answer.Goto);
            yield return ReadLines(followUp, view);
            _portrait.Restore();
        }

        /// <summary>눈물이 맺힐 때 달튼의 대본에서 구슬을 발견하는 장면을 찾아 상담사가 두 줄을 읽는 동안 기다린다.</summary>
        internal IEnumerator NoticePrism() => ReadLines(DialogueScript.Get(_dialogueCsv).FindTrigger("iris:prism"));

        /// <summary>굴절 벽이 보이는 순간 대사 원본에서 해당 장면을 찾아 주인공의 독백을 보여 준다.</summary>
        internal IEnumerator NoticeBend() => ReadLines(DialogueScript.Get(_dialogueCsv).FindTrigger("iris:bend"));

        /// <summary>node의 대사를 순서대로 표시한다. 마지막 고백 뒤 독백에서는 view에 파동을 일으키고 읽기가 끝나면 창을 닫는다.</summary>
        private IEnumerator ReadLines(DialogueScript.Node node, IrisView view = null)
        {
            if (node != null)
            {
                for (int i = 0; i < node.SituationLines.Count; i++)
                {
                    bool surge = node.Trigger == "iris:confession" && i == node.SituationLines.Count - 1;
                    if (surge) _portrait.Restore();
                    yield return Say(node.Speaker, node.SituationLines[i], surge: surge ? view : null);
                }
            }
            _dialogue.Close();
        }

        /// <summary>화자와 글을 대화창에 넘긴다. 지정한 눈의 파동과 해당 줄의 읽기가 모두 끝날 때까지 기다린다.</summary>
        private IEnumerator Say(string speaker, string text, bool player = false, IrisView surge = null)
        {
            _portrait.FollowLine(text);
            _dialogue.Say(speaker, text, player);
            if (surge != null) yield return surge.Pulse();
            while (_dialogue.IsOpen) yield return null;
        }

        /// <summary>마지막 상담 대화가 끝나면 연결된 전환을 통해 책상 화면으로 돌아간다.</summary>
        internal void Finish() => _sceneFlow.Finish();
    }
}
