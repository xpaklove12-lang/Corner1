using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 고른 눈의 감각 모으기를 눈 속 장면에 잇는다. 화면이 밝아지고 초점이 맞으면 동공이 봉인되고 감각 조각들이 퍼져 나온다.
    /// 상황 하나를 다 모아 동공으로 빨려 들면 동공이 깨지며 그 상황의 조각이 나오고, 단서를 읽은 뒤 동공이 다시 봉인된다. 모든 상황을 찾으면 판독기로 돌아간다.
    /// 단서와 진행도, 두 창은 EyeReaderInMaze가 다른 퍼즐과 똑같이 맡는다.
    /// </summary>
    public class EyeReaderSense : MonoBehaviour, IPeekPuzzle
    {
        private enum Step { Arriving, Sealing, Idle, Breaking, Voice, Reading, Done }

        [Header("연결")]
        [SerializeField] private SenseGather _gather;
        [Tooltip("기억 구슬이 봉인된 동공")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("동공에서 나오는 목소리와 조각")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("시작할 때 초점이 맞았는지 알려 주고, 다 찾으면 판독기로 돌려보내는 화면 전환")]
        [SerializeField] private PeekSceneFlow _sceneFlow;

        private Step _step = Step.Arriving;
        private SenseSet _set;
        private int _situation;
        // 첫 봉인이 끝나 조각들을 띄웠는지
        private bool _shown;

        public int StageCount => _set.Situations.Length;
        public int SolvedStages { get; private set; }
        public bool HoldAfterClear { get; set; }

        void Start()
        {
            _seal.Empty();
            _gather.Rejected += _seal.Twitch;
        }

        void OnDestroy() => _gather.Rejected -= _seal.Twitch;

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
        /// 지금 단계가 끝났으면 다음 단계로 넘긴다. 처음에는 화면이 밝아지기를 기다려 동공을 봉인하고 조각을 띄운다.
        /// 상황을 찾으면 깨짐, 목소리와 조각, 단서 읽기 순서이고, 남은 상황이 있으면 다시 봉인하며 없으면 판독기로 돌아간다.
        /// 동공, 목소리, 감각 모으기의 상태와 HoldAfterClear를 사용하며, _step, SolvedStages, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void Advance()
        {
            switch (_step)
            {
                case Step.Arriving:
                    if (_sceneFlow.IsArriving) return;
                    _seal.Reform();
                    _step = Step.Sealing;
                    break;
                case Step.Sealing:
                    if (!_seal.IsSealed) return;
                    if (!_shown)
                    {
                        _gather.Show(_set);
                        _shown = true;
                    }
                    _step = Step.Idle;
                    break;
                case Step.Idle:
                    if (!_gather.TakeSolved(out _situation)) return;
                    SolvedStages++;
                    _seal.Break();
                    _step = Step.Breaking;
                    break;
                case Step.Breaking:
                    if (_seal.IsBreaking) return;
                    _voice.Play(_situation);
                    _step = Step.Voice;
                    break;
                case Step.Voice:
                    // 단서를 보이는 쪽이 HoldAfterClear를 켤 틈을 주려고 한 프레임 뒤부터 확인한다.
                    if (!_voice.IsPlaying) _step = Step.Reading;
                    break;
                case Step.Reading:
                    if (HoldAfterClear) return;
                    if (SolvedStages >= StageCount)
                    {
                        _step = Step.Done;
                        _sceneFlow.Finish();
                        return;
                    }
                    _seal.Reform();
                    _step = Step.Sealing;
                    break;
            }
        }
    }
}
