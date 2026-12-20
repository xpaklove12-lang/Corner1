using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 조각 세트를 합친 뒤 내담자와 나누는 대화. 대화 CSV의 장면에서 시작해 상황 글과 선택지를 보이고, 고른 선택지의 반응 줄을 한 줄씩 보인 뒤 다음 장면으로 간다.
    /// 다음 장면이 없으면 끝난다. 엔딩이 걸린 선택지(실패)를 고르면 그 순간 속마음이 깨지고 눈이 동요하며, 반응과 그 엔딩 줄을 보인 뒤 원래 상담처럼 이번 상담을 실패로 적고, 이 씬과 대화를 시작할 때의 상태, 이어 할 세트를 기억한 뒤 화면이 움찔하며 뒤로 밀려나고 어두운 화면 없이 실패 씬으로 넘어간다. 다시 하면 그 세트의 결론 뒤 이 대화부터 한다. 게임오버 창은 실패 씬에서 기록을 다 쓴 뒤 뜬다.
    /// 심정 글을 켜 두면 대화하는 동안 지금 내담자의 심정(정해 두지 않았으면 그 세트 조각들의 마음의 목소리)이 눈 둘레를 계속 떠다닌다. 장면마다 심정이 다르면 다음 장면으로 넘어갈 때 떠 있던 심정 글자가 제자리에서 부서지고 새 심정 글자로 바뀐다. 글과 선택지는 FragmentDialogue를 거쳐 공통 대화 화면에 보인다.
    /// </summary>
    public class ClientTalk : MonoBehaviour
    {
        private enum Phase { Idle, Situation, Choosing, Reply, Ending, Leaving }

        [Header("연결")]
        [Tooltip("장면, 선택지, 반응 줄을 읽는 대화 CSV")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("상황 글, 선택지, 반응 줄을 공통 대화 화면에 넘기는 대화")]
        [SerializeField] private FragmentDialogue _dialogue;
        [Tooltip("대화하는 동안 속마음을 띄우는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("실패 선택지를 골랐을 때 동요하는 눈")]
        [SerializeField] private EyePanic _panic;

        [Header("실패")]
        [Tooltip("실패로 적을 내담자의 상담 기록")]
        [SerializeField] private HologramProfile _clientProfile;
        [Tooltip("실패 씬을 미리 불러 두었다가 바로 바꾸는 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("실패 엔딩 뒤에 불러올 실패 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _failScene = "FacilityFail";
        [Tooltip("넘어가는 순간을 덮는 번쩍임을 칠할 공통 UI의 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;
        [Tooltip("실패 엔딩 뒤 화면이 뒤로 밀려나며 실패 씬으로 넘어가는 연출")]
        [SerializeField] private TalkKnockback _knockback = new TalkKnockback();

        [Header("글")]
        [Tooltip("큰따옴표로 시작하는 줄(내담자의 말)의 이름 칸과 대화 기록에 쓸 이름")]
        [SerializeField, SceneText] private string _clientName = "나디아";
        [Tooltip("대화하는 동안 내담자의 심정 글을 화면에 떠다니게 할지. 끄면 내담자 그림과 대화 칸만 보인다")]
        [SerializeField] private bool _showThoughts;

        private DialogueScript _script;
        private Phase _phase = Phase.Idle;
        private DialogueScript.Node _node;
        private DialogueScript.Choice _choice;
        // 지금 보이는 선택지와 그 글, 반응 줄, 보이는 반응 줄 번호
        private readonly List<DialogueScript.Choice> _shown = new List<DialogueScript.Choice>();
        private readonly List<string> _shownTexts = new List<string>();
        private string[] _lines = new string[0];
        private int _line;
        // 실패 엔딩에서 내담자의 첫 말(큰따옴표로 시작하는 줄)의 번호. 없으면 -1이다
        private int _speechLine = -1;
        // 실패 씬에서 이 씬을 다시 할 때 되돌릴, 이 대화를 시작할 때의 플래그와 상담 기록, 이어 할 조합 차례
        private HashSet<string> _entryFlags;
        private HologramRecords.State _entryRecords;
        private int _retryStep = -1;
        // 장면 id로 그 장면의 심정을 찾는 곳과 지금 떠다니는 심정
        private Func<string, IReadOnlyList<string>> _thoughtsOf;
        private IReadOnlyList<string> _thoughts;

        /// <summary>이번 대화에서 마지막으로 선택한 답의 표정. 지정 전에는 기본 그림을 유지한다.</summary>
        public ClientEmotion? Expression { get; private set; }
        /// <summary>대화가 진행 중인지</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        /// <summary>실패 엔딩에서 내담자가 말을 꺼냈는지. 그 뒤의 줄과 실패 씬으로 넘어가는 동안에도 그대로 true다</summary>
        public bool HasSpokenInEnding => _phase == Phase.Leaving || (_phase == Phase.Ending && _speechLine >= 0 && _line >= _speechLine);

        void Awake()
        {
            _script = DialogueScript.Get(_dialogueCsv);
        }

        void Update()
        {
            // 상황 글 앞 줄, 반응 줄, 엔딩 줄을 넘기면 다음 줄을 쓴다. 선택지는 FragmentDialogue가 고른 번호로 Choose를 부른다.
            if ((_phase == Phase.Situation || _phase == Phase.Reply || _phase == Phase.Ending) && !_dialogue.IsOpen) NextLine();
        }

        void LateUpdate()
        {
            // 실패 씬을 미리 불러 두는 동안 화면이 뒤로 밀려나고, 준비되면 바로 넘어간다.
            // 씬 흐름이 화면 전환 그림을 칠한 뒤에 번쩍임을 칠하려고 LateUpdate에서 한다.
            if (_phase == Phase.Leaving) _knockback.Tick(Time.deltaTime, _transition, _fadeOverlay);
        }

        /// <summary>
        /// 장면 id에서 대화를 시작하고, 심정 글을 켜 두었으면 눈 둘레에 그 장면의 내담자 심정을 띄운다. 심정이 없으면 합친 조각들의 마음의 목소리를 띄운다. 장면이 없으면 아무것도 하지 않는다.
        /// 실패해 다시 할 때 되돌릴 지금의 플래그와 상담 기록, 이어 할 조합 차례를 적어 둔다.
        /// sceneId, voiceFlags(합친 조각 플래그들), thoughtsOf(장면 id로 그 장면의 심정 문구들을 찾는 곳), retryStep(이 대화 앞의 조합 차례), _showThoughts와 대화 CSV를 사용하며, _phase, _node, 다시 할 때의 상태, 심정, 마음의 목소리, 대화 화면을 바꾼다.
        /// </summary>
        public void Play(string sceneId, IReadOnlyList<string> voiceFlags, Func<string, IReadOnlyList<string>> thoughtsOf, int retryStep)
        {
            DialogueScript.Node node = _script.Find(sceneId);
            if (node == null) return;
            Expression = null;
            _entryFlags = Flags.Snapshot();
            _entryRecords = HologramRecords.Snapshot();
            _retryStep = retryStep;
            _thoughtsOf = thoughtsOf;
            _thoughts = thoughtsOf(node.Id);
            if (_showThoughts)
            {
                if (_thoughts.Count > 0) _voice.BeginChorusLines(_thoughts);
                else _voice.BeginChorus(voiceFlags);
            }
            Enter(node);
        }

        /// <summary>
        /// 대화를 바로 멈추고 대화 칸, 선택지, 마음의 목소리, 눈의 동요를 숨긴다. 진행 중이 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, _phase, 대화 칸, 선택지, 마음의 목소리, 눈의 동요를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            _dialogue.HideNow();
            _voice.EndChorus(true);
            _panic.Stop();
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
                if (!Flags.AllSet(choice.Need)) continue;
                _shown.Add(choice);
                _shownTexts.Add(choice.Text);
            }
            if (_shown.Count == 0)
            {
                Debug.LogError($"[ClientTalk] {node.Id}에서 고를 수 있는 질문이 없습니다.", this);
                _phase = Phase.Idle;
                _dialogue.Close();
                _voice.EndChorus(false);
                return;
            }
            if (node.SituationLines.Count > 1)
            {
                _lines = new string[node.SituationLines.Count - 1];
                for (int i = 0; i < _lines.Length; i++) _lines[i] = node.SituationLines[i];
                _line = -1;
                _phase = Phase.Situation;
                NextLine();
                return;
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
            if (_choice.Emotion.HasValue) Expression = _choice.Emotion;
            // 실패 선택지는 고른 순간 들킨 것이라 속마음이 깨지고 눈이 동요한다.
            if (!string.IsNullOrEmpty(_choice.Ending))
            {
                _voice.ShatterChorus();
                _panic.Begin();
            }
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
                if (_phase == Phase.Situation)
                {
                    _dialogue.Ask(Strings.Scene(_clientName), _node.Situation, _shownTexts, Choose);
                    _phase = Phase.Choosing;
                }
                else if (_phase == Phase.Ending) ProceedAfterFail();
                else FinishChoice();
                return;
            }
            _dialogue.Say(Strings.Scene(_clientName), _lines[_line]);
        }

        /// <summary>
        /// 고른 선택지의 반응을 다 보인 뒤 갈 곳을 정한다. 엔딩이 걸린 선택지는 그 엔딩 줄로, 다음 장면이 있으면 그 장면으로, 없으면 대화를 끝낸다.
        /// _choice, _node, 대화 CSV를 사용하며, _phase, 대화 화면, 마음의 목소리를 바꾼다.
        /// </summary>
        private void FinishChoice()
        {
            foreach (string flag in _choice.Set) Flags.Set(flag);
            if (!string.IsNullOrEmpty(_choice.Ending))
            {
                BeginEnding(_choice.Ending);
                return;
            }
            DialogueScript.Node next = _script.Find(_choice.Goto);
            if (next != null)
            {
                ChangeThoughts(next.Id);
                Enter(next);
                return;
            }
            _phase = Phase.Idle;
            _dialogue.Close();
            _voice.EndChorus(false);
        }

        /// <summary>
        /// 다음 장면의 심정이 지금 떠다니는 심정과 다르면 떠 있던 글자가 부서지고 새 심정으로 바뀌게 한다. 다음 장면에 심정이 없으면 지금 것을 그대로 둔다.
        /// sceneId(다음 장면 id), _showThoughts, _thoughtsOf, _thoughts를 사용하며, _thoughts와 마음의 목소리를 바꾼다.
        /// </summary>
        private void ChangeThoughts(string sceneId)
        {
            if (!_showThoughts) return;
            IReadOnlyList<string> next = _thoughtsOf(sceneId);
            if (next.Count == 0 || ReferenceEquals(next, _thoughts)) return;
            _thoughts = next;
            _voice.ChangeChorusLines(next);
        }

        /// <summary>
        /// 엔딩의 상황 글과 대사를 한 줄씩 보이기 시작한다. 대화 CSV에 그 엔딩이 없으면 바로 실패 씬으로 간다.
        /// endingId와 대화 CSV의 엔딩들을 사용하며, _lines, _speechLine, _line, _phase, 대화 화면을 바꾼다.
        /// </summary>
        private void BeginEnding(string endingId)
        {
            EndingDef ending = EndingScript.Get(_dialogueCsv).Endings.Find(e => e.Id == endingId);
            List<string> lines = new List<string>();
            if (ending != null)
            {
                if (!string.IsNullOrEmpty(ending.Situation)) lines.Add(ending.Situation);
                lines.AddRange(ending.Lines);
            }
            _lines = lines.ToArray();
            _speechLine = lines.FindIndex(line => line.StartsWith("\"") || line.StartsWith("“"));
            _line = -1;
            _phase = Phase.Ending;
            NextLine();
        }

        /// <summary>
        /// 엔딩 줄을 다 보인 뒤 원래 상담처럼 이번 상담 칸을 실패로 적고, 이 씬과 대화를 시작할 때의 상태, 이어 할 조합 차례를 기억한 뒤 실패 씬을 미리 불러 두며 화면이 뒤로 밀려나기 시작한다.
        /// _clientProfile, 지금까지 마친 상담 수, _entryFlags, _entryRecords, _retryStep, _failScene을 사용하며, 대화 칸, 상담 기록의 실패 칸, 기억한 실패 씬, 씬 전환, 밀려남 연출, _phase를 바꾼다.
        /// </summary>
        private void ProceedAfterFail()
        {
            _dialogue.Close();
            // 실패 씬에서 손님이 나가면 이번 상담 칸이 열리므로 그 칸을 실패로 적는다.
            HologramRecords.MarkFailed(_clientProfile, HologramRecords.Consulted(_clientProfile));
            CounselRetry.Remember(SceneManager.GetActiveScene().name, false, _entryFlags, _entryRecords, _retryStep);
            _transition.Preload(_failScene);
            _knockback.Begin();
            _phase = Phase.Leaving;
        }
    }
}
