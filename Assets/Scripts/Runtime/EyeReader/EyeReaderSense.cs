using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 고른 눈의 감각 모으기를 눈 속 장면에 잇는다. 화면이 밝아지고 초점이 맞으면 감각 조각들이 동공에서 퍼져 나온다. 동공은 봉인하지 않고 원래 모습으로 둔다.
    /// 상황 하나를 다 모으면 조각들이 기억 문장 하나로 합쳐지고, 마음의 목소리가 둘레에 떠다닌다. 넘기면 문장이 접히며 조각이 파편 칸으로 날아가고 단서를 읽는다.
    /// 모든 상황을 찾으면 모은 기억 문장들을 한 번 띄운 뒤 판독기로 돌아간다. 단서와 진행도, 두 창은 EyeReaderInMaze가 다른 퍼즐과 똑같이 맡는다.
    /// </summary>
    public class EyeReaderSense : MonoBehaviour, IPeekPuzzle
    {
        private enum Step { Arriving, Idle, Sentence, Folding, Reading, Recap, Done }

        [Header("연결")]
        [SerializeField] private SenseGather _gather;
        [Tooltip("눈의 동공. 감각 모으기 동안 봉인 없이 원래 동공만 보이고, 기억 문장이 있는 동안에는 감춘다")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("동공에서 나오는 목소리와 조각")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("시작할 때 초점이 맞았는지 알려 주고, 다 찾으면 판독기로 돌려보내는 화면 전환")]
        [SerializeField] private PeekSceneFlow _sceneFlow;

        private Step _step = Step.Arriving;
        private SenseSet _set;
        private int _situation;

        public int StageCount => _set.Situations.Length;
        public int SolvedStages { get; private set; }
        public bool HoldAfterClear { get; set; }

        void Start()
        {
            _seal.Bare();
            _voice.QuietText = true;
            _gather.Rejected += _seal.Twitch;
        }

        void OnDestroy() => _gather.Rejected -= _seal.Twitch;

        void Update()
        {
            _gather.Locked = _step != Step.Idle || _sceneFlow.IsLeaving || ModalInput.Blocks(Modal.Clues);
            // 흰 동공 위에서는 문장이 보이지 않아 문장이 있는 동안 동공을 감춘다.
            _seal.ShowPupil(!_gather.CoversPupil);
            Advance();
        }

        /// <summary>
        /// 씬에 꺼 둔 감각 모으기를 켜고 그 눈의 감각 조각으로 시작한다. 다른 컴포넌트의 Start보다 먼저, Awake에서 부른다.
        /// set을 사용하며, _set과 이 오브젝트가 켜져 있는지를 바꾼다.
        /// </summary>
        public void Open(SenseSet set)
        {
            _set = set;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 지금 단계가 끝났으면 다음 단계로 넘긴다. 처음에는 화면이 밝아지기를 기다려 조각을 띄운다.
        /// 상황을 찾으면 기억 문장과 목소리, 넘기면 문장 접기와 조각 날리기, 단서 읽기 순서이고, 남은 상황이 없으면 모은 문장을 띄운 뒤 판독기로 돌아간다.
        /// 감각 모으기, 목소리의 상태, 넘기기 입력, HoldAfterClear를 사용하며, _step, SolvedStages, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void Advance()
        {
            switch (_step)
            {
                case Step.Arriving:
                    if (_sceneFlow.IsArriving) return;
                    _gather.Show(_set, EyeReaderProgress.CarriedFragments);
                    _step = Step.Idle;
                    break;
                case Step.Idle:
                    if (!_gather.TakeSolved(out _situation)) return;
                    SolvedStages++;
                    _voice.Play(_situation);
                    _step = Step.Sentence;
                    break;
                case Step.Sentence:
                    if (!_gather.IsSentenceShown || !AdvancePressed()) return;
                    _gather.FoldSentence();
                    _voice.Release();
                    _step = Step.Folding;
                    break;
                case Step.Folding:
                    // 단서를 보이는 쪽이 HoldAfterClear를 켤 틈을 주려고 한 프레임 뒤부터 확인한다.
                    if (!_voice.IsPlaying && !_gather.IsFolding) _step = Step.Reading;
                    break;
                case Step.Reading:
                    if (HoldAfterClear) return;
                    if (SolvedStages < StageCount)
                    {
                        _step = Step.Idle;
                        return;
                    }
                    _gather.ShowRecap();
                    _step = Step.Recap;
                    break;
                case Step.Recap:
                    if (_gather.IsRecapping) return;
                    _step = Step.Done;
                    _sceneFlow.Finish();
                    break;
            }
        }

        /// <summary>
        /// 이번 프레임에 기억 문장을 넘기는 입력이 들어왔는지 구한다. 단서 창이 입력을 막는 동안은 무시한다.
        /// 키보드, 게임패드, 클릭 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private static bool AdvancePressed()
        {
            if (ModalInput.Blocks(Modal.Clues)) return false;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonSouth.wasPressedThisFrame)
                   || AdvanceClick.PressedThisFrame();
        }
    }
}
