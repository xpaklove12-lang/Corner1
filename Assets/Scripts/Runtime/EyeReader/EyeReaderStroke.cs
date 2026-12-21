using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 고른 눈의 한붓그리기를 눈 속 장면에 잇는다. 화면이 밝아지고 초점이 맞은 뒤에 빈 동공이 봉인되며 첫 판이 나타나게 하고,
    /// 한 판을 풀면 동공과 그림을 깨뜨려 그 판의 조각을 보인 뒤 다음 판으로 넘긴다. 마지막 판 뒤에는 판독기로 돌아간다.
    /// 감각 모으기 앞에서 열면 판을 풀어도 동공과 그림만 깨지고, 마지막 판이 깨지면 HasOpened가 참이 되어 감각 모으기로 넘긴다.
    /// 단서와 진행도, 두 창은 EyeReaderInMaze가 링 미로와 똑같이 맡는다.
    /// </summary>
    public class EyeReaderStroke : IrisStrokeEnding, IPeekPuzzle
    {
        private enum Step { Arriving, Idle, Breaking, Voice, Reading, Sealing, Opened }

        [Header("연결")]
        [SerializeField] private IrisStrokePuzzle _puzzle;
        [Tooltip("기억 구슬이 봉인된 동공")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("다 푼 그림을 먼지로 흩뜨리는 장면")]
        [SerializeField] private IrisStrokeShatter _shatter;
        [Tooltip("동공에서 나오는 목소리와 조각")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("시작할 때 초점이 맞았는지 알려 주고, 다 풀면 판독기로 돌려보내는 화면 전환")]
        [SerializeField] private PeekSceneFlow _sceneFlow;

        private Step _step = Step.Arriving;
        private int _stage;
        // 감각 모으기 앞에서 동공을 여는 판들인지
        private bool _beforeSenses;

        public override bool IsPlaying => _step != Step.Idle;
        public int StageCount => _puzzle.StageCount;
        public int SolvedStages { get; private set; }
        public bool HoldAfterClear { get; set; }
        /// <summary>감각 모으기 앞에서 마지막 판까지 풀어 동공이 다 깨졌는지</summary>
        public bool HasOpened => _step == Step.Opened;

        void Start()
        {
            _seal.Empty();
        }

        void Update()
        {
            _puzzle.Locked = _sceneFlow.IsArriving || _sceneFlow.IsLeaving || ModalInput.Blocks(Modal.Clues);
            Advance();
        }

        /// <summary>
        /// 씬에 꺼 둔 한붓그리기를 켜고 그 눈의 판들로 시작한다. 다른 컴포넌트의 Start보다 먼저, Awake에서 부른다.
        /// stages와 beforeSenses(감각 모으기 앞에서 동공만 여는지)를 사용하며, 퍼즐의 판 목록, _beforeSenses, 이 오브젝트가 켜져 있는지를 바꾼다.
        /// </summary>
        public void Open(IrisStrokeStage[] stages, bool beforeSenses)
        {
            _beforeSenses = beforeSenses;
            _puzzle.UseStages(stages);
            _puzzle.Locked = true;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 빛이 박히거나 선이 막힐 때 동공을 움찔하게 한다.
        /// 입력값은 없으며, _seal의 떨림을 바꾼다.
        /// </summary>
        public override void Flinch() => _seal.Twitch();

        /// <summary>
        /// 동공과 그림을 함께 깨뜨리고 그 판의 조각이 나오는 장면을 시작한다.
        /// 푼 판 번호 stage, 흩뜨릴 그림 drawing, 동공 반지름 pupilRadius, 홍채 바깥 반지름 rimRadius를 사용하며, _stage, SolvedStages, _step, 동공과 그림을 바꾼다.
        /// </summary>
        public override void Play(int stage, GameObject drawing, float pupilRadius, float rimRadius)
        {
            _stage = stage;
            SolvedStages = stage + 1;
            _seal.Break();
            _shatter.Play(drawing, pupilRadius, rimRadius);
            _step = Step.Breaking;
        }

        /// <summary>
        /// 깨진 동공을 다시 봉인하기 시작한다. 가운데의 반짝이는 파편까지 다 맺히면 IsPlaying이 거짓이 된다.
        /// 입력값은 없으며, _seal과 _step을 바꾼다.
        /// </summary>
        public override void Reseal()
        {
            _seal.Reform();
            _step = Step.Sealing;
        }

        /// <summary>
        /// 지금 단계가 끝났으면 다음 단계로 넘긴다. 처음에는 화면이 밝아지기를 기다리고, 판을 푼 뒤에는 깨짐, 목소리와 조각, 단서 읽기 순서이고, 마지막 판이었으면 판독기로 돌아간다.
        /// 감각 모으기 앞에서는 깨짐 뒤 바로 다음 판으로 넘기고, 마지막 판이었으면 동공이 열린 채 멈춘다.
        /// 동공, 그림, 목소리의 상태와 HoldAfterClear, 판 수를 사용하며, _step과 씬 전환 상태를 바꾼다.
        /// </summary>
        private void Advance()
        {
            switch (_step)
            {
                case Step.Arriving:
                    // 화면이 밝아지고 초점이 맞은 뒤에 첫 판의 동공이 봉인되기 시작한다.
                    if (!_sceneFlow.IsArriving) _step = Step.Idle;
                    break;
                case Step.Breaking:
                    if (_seal.IsBreaking || _shatter.IsPlaying) return;
                    if (_beforeSenses)
                    {
                        _step = _stage + 1 >= StageCount ? Step.Opened : Step.Idle;
                        return;
                    }
                    _voice.Play(_stage);
                    _step = Step.Voice;
                    break;
                case Step.Voice:
                    // 단서를 보이는 쪽이 HoldAfterClear를 켤 틈을 주려고 한 프레임 뒤부터 확인한다.
                    if (!_voice.IsPlaying) _step = Step.Reading;
                    break;
                case Step.Reading:
                    if (HoldAfterClear) return;
                    _step = Step.Idle;
                    if (_stage + 1 >= StageCount) _sceneFlow.Finish();
                    break;
                case Step.Sealing:
                    if (_seal.IsSealed) _step = Step.Idle;
                    break;
            }
        }
    }
}
