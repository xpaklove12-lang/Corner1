using System.Text;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 한붓그리기를 푼 뒤 단서를 얻는 장면. 동공과 미로가 함께 깨지고, 드러난 기억 구슬에서 마음의 목소리와 조사 글이 나오고,
    /// 구슬이 빛 가루로 흩날려 진행도 막대에 모인 뒤 단서가 적힌다. 동공, 목소리, 조사 글, 창은 링 미로와 같은 부품을 쓴다.
    /// </summary>
    public class IrisStrokeReward : IrisStrokeEnding
    {
        private enum Step { Idle, Breaking, Voice, Inspecting, Delivering, Clue, Sealing }

        [Header("연결")]
        [Tooltip("기억 구슬이 봉인된 동공")]
        [SerializeField] private PupilSeal _seal;
        [Tooltip("다 푼 그림을 먼지로 흩뜨리는 장면")]
        [SerializeField] private IrisStrokeShatter _shatter;
        [Tooltip("동공에서 나오는 목소리와 조각. 스테이지마다의 조각은 여기에 정한다")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("조각 조사 글이 적히는 칸")]
        [SerializeField] private FragmentNote _note;
        [Tooltip("조각을 조사하는 동안에만 나오는 아래 창")]
        [SerializeField] private SideWindow _noteWindow;
        [Tooltip("빛 가루가 막대로 모이고 단서를 얻을 때만 나오는 오른쪽 창")]
        [SerializeField] private SideWindow _clueWindow;
        [Tooltip("조각의 목소리와 조사 글을 읽는 플래그 표")]
        [SerializeField] private TextAsset _flagsCsv;

        [Header("진행도")]
        [Tooltip("진행도만큼 차는 막대. 부모의 너비 안에서 늘어난다")]
        [SerializeField] private RectTransform _progressBar;

        [Header("단서")]
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField, SceneText] private string _cluesLabel;
        [Tooltip("얻은 단서를 한 줄씩 쓰는 글")]
        [SerializeField] private TMP_Text _cluesText;
        [Tooltip("스테이지 순서대로 얻는 단서")]
        [SerializeField, SceneText] private string[] _clues = new string[0];
        [Tooltip("빛 가루가 다 모인 뒤 단서가 나오기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _clueDelay = 0.5f;
        [Tooltip("단서가 1초에 나오는 글자 수")]
        [SerializeField, Min(1f)] private float _lettersPerSecond = 14f;
        [Tooltip("단서가 다 나온 뒤 창이 들어가기까지 읽을 시간(초)")]
        [SerializeField, Min(0f)] private float _readSeconds = 1.5f;

        private readonly StringBuilder _written = new StringBuilder();
        private Step _step = Step.Idle;
        private int _stage;
        private float _letters;
        private float _wait;

        /// <summary>단서를 얻는 장면이나 동공이 다시 봉인되는 장면이 이어지는 중인지</summary>
        public override bool IsPlaying => _step != Step.Idle;

        void Awake()
        {
            Flags.LoadDefinitions(_flagsCsv);
        }

        void Start()
        {
            _cluesTitle.text = "";
            _cluesText.text = "";
            _seal.Empty();
        }

        void Update()
        {
            Advance(Time.deltaTime);
            _noteWindow.SetShown(_note.IsOpen);
            _clueWindow.SetShown(_step == Step.Delivering || _step == Step.Clue);
            PaintBar();
        }

        /// <summary>
        /// 빛이 박히거나 선이 막힐 때 동공을 움찔하게 한다.
        /// 입력값은 없으며, _seal의 떨림을 바꾼다.
        /// </summary>
        public override void Flinch() => _seal.Twitch();

        /// <summary>
        /// 동공과 미로를 함께 깨뜨리고 단서를 얻는 장면을 시작한다.
        /// 푼 스테이지 번호 stage, 흩뜨릴 그림 drawing, 동공 반지름 pupilRadius, 홍채 바깥 반지름 rimRadius를 사용하며, _stage, _step, 동공과 그림을 바꾼다.
        /// </summary>
        public override void Play(int stage, GameObject drawing, float pupilRadius, float rimRadius)
        {
            _stage = stage;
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
        /// 지금 단계가 끝났으면 다음 단계로 넘긴다. 깨짐, 목소리, 조사, 빛 가루, 단서 순서다.
        /// 지난 시간 seconds와 동공, 그림, 목소리, 조사 글의 상태를 사용하며, _step과 단서 글을 바꾼다.
        /// </summary>
        private void Advance(float seconds)
        {
            switch (_step)
            {
                case Step.Breaking:
                    if (_seal.IsBreaking || _shatter.IsPlaying) return;
                    _voice.Play(_stage);
                    _step = Step.Voice;
                    break;
                case Step.Voice:
                    if (_note.IsOpen) _step = Step.Inspecting;
                    else if (!_voice.IsPlaying) BeginClue();
                    break;
                case Step.Inspecting:
                    if (!_note.IsOpen) _step = Step.Delivering;
                    break;
                case Step.Delivering:
                    if (!_voice.IsPlaying) BeginClue();
                    break;
                case Step.Clue:
                    if (TypeClue(seconds)) _step = Step.Idle;
                    break;
                case Step.Sealing:
                    if (_seal.IsSealed) _step = Step.Idle;
                    break;
            }
        }

        /// <summary>
        /// 이번 스테이지의 단서를 앞 단서 아래에 붙이고 숨겨 둔다.
        /// _stage와 _clues를 사용하며, _written, 단서 제목과 글, _letters, _wait, _step을 바꾼다.
        /// </summary>
        private void BeginClue()
        {
            // 이미 보인 글자 뒤에서부터 이어 나오게 한다.
            _letters = _written.Length;
            if (_written.Length > 0) _written.Append('\n');
            _written.Append("· ").Append(Strings.Scene(_clues[_stage]));
            _cluesTitle.text = Strings.Scene(_cluesLabel);
            _cluesText.text = _written.ToString();
            _cluesText.maxVisibleCharacters = Mathf.FloorToInt(_letters);
            _wait = _clueDelay;
            _step = Step.Clue;
        }

        /// <summary>
        /// 단서를 한 글자씩 보이고, 다 보인 뒤 읽을 시간을 기다린다.
        /// 지난 시간 seconds와 글자 속도를 사용하며, _letters, _wait, 보이는 글자 수를 바꾸고, 다 끝났으면 true를 반환한다.
        /// </summary>
        private bool TypeClue(float seconds)
        {
            _wait -= seconds;
            if (_wait > 0f) return false;
            if (_letters >= _written.Length) return true;
            _letters = Mathf.Min(_written.Length, _letters + _lettersPerSecond * seconds);
            _cluesText.maxVisibleCharacters = Mathf.FloorToInt(_letters);
            if (_letters >= _written.Length) _wait = _readSeconds;
            return false;
        }

        /// <summary>
        /// 진행도 막대를 모은 조각과 막대에 닿은 빛 가루만큼 채운다.
        /// _voice가 모은 조각 수와 닿은 비율, _clues의 수를 사용하며, 막대의 너비를 바꾼다.
        /// </summary>
        private void PaintBar()
        {
            float amount = (_voice.Collected.Count + _voice.Delivering) / _clues.Length;
            _progressBar.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
        }
    }
}
