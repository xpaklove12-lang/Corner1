using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 고른 눈의 감각 모으기를 눈 속 장면에 잇는다. 화면이 밝아지고 초점이 맞으면 감각 조각들이 동공 자리에서 퍼져 나온다. 동공은 그리지 않아 가운데가 비어 있다.
    /// 상황 하나를 다 모으면 조각들이 붙인 자리에서 빛으로 풀리고, 그 자리에 조각이 맺히며 마음의 목소리가 둘레에 떠다닌다. 아래 창이 올라와 기억 문장(조사 글)이 적히고, 넘기면 조각이 파편 칸으로 날아가고 단서를 읽는다.
    /// 모든 상황을 찾으면 판독기로 돌아간다. 조사 글, 단서와 진행도, 두 창은 EyeReaderInMaze와 PupilVoice가 미로와 똑같이 맡는다.
    /// </summary>
    public class EyeReaderSense : MonoBehaviour, IPeekPuzzle
    {
        private enum Step { Arriving, Idle, Inspecting, Reading, Done }

        [Header("연결")]
        [SerializeField] private SenseGather _gather;
        [Tooltip("눈의 동공. 감각 모으기 동안 봉인과 원래 동공을 모두 감춘다")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("동공에서 나오는 목소리와 조각")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("시작할 때 초점이 맞았는지 알려 주고, 다 찾으면 판독기로 돌려보내는 화면 전환")]
        [SerializeField] private PeekSceneFlow _sceneFlow;

        private Step _step = Step.Arriving;
        private SenseSet _set;

        public int StageCount => _set.Situations.Length;
        public int SolvedStages { get; private set; }
        public bool HoldAfterClear { get; set; }

        void Start()
        {
            _seal.Empty();
            _voice.GrowsFragment = true;
        }

        void Update()
        {
            _gather.Locked = _step != Step.Idle || _sceneFlow.IsLeaving || ModalInput.Blocks(Modal.Clues);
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
        /// 상황이 풀리면 그 자리에서 조각과 목소리, 아래 창의 조사 글, 조각 날리기, 단서 읽기 순서이고, 남은 상황이 없으면 판독기로 돌아간다.
        /// 감각 모으기, 목소리의 상태, HoldAfterClear를 사용하며, _step, SolvedStages, 다른 조각의 투명함, 목소리 자리, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void Advance()
        {
            switch (_step)
            {
                case Step.Arriving:
                    if (_sceneFlow.IsArriving) return;
                    _gather.Show(_set);
                    _step = Step.Idle;
                    break;
                case Step.Idle:
                    if (!_gather.TakeSolved(out int situation, out Vector3 at)) return;
                    SolvedStages++;
                    // 조각과 목소리가 묶음이 풀린 자리에서 나오고, 글을 읽는 동안 다른 조각은 비켜 둔다.
                    _gather.Dimmed = true;
                    _voice.Anchor = at;
                    _voice.Play(situation);
                    _step = Step.Inspecting;
                    break;
                case Step.Inspecting:
                    if (_voice.IsPlaying) return;
                    _gather.Dimmed = false;
                    // 단서를 보이는 쪽이 HoldAfterClear를 켤 틈을 주려고 한 프레임 뒤부터 확인한다.
                    _step = Step.Reading;
                    break;
                case Step.Reading:
                    if (HoldAfterClear) return;
                    if (SolvedStages < StageCount)
                    {
                        _step = Step.Idle;
                        return;
                    }
                    _step = Step.Done;
                    _sceneFlow.Finish();
                    break;
            }
        }
    }
}
