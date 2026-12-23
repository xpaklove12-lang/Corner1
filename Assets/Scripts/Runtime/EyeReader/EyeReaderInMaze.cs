using System;
using System.Text;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 고른 눈의 내용을 미로 씬에 이어 준다. 동공에서 나오는 조각과 풀 퍼즐을 그 눈의 것으로 바꾼다. 그 눈에 한붓그리기가 정해져 있으면 한붓그리기를, 감각 조각이 정해져 있으면 감각 모으기를 링 미로 대신 켠다. 둘 다 있으면 한붓그리기를 다 풀어 동공을 연 뒤 감각 모으기로 넘어간다.
    /// 미로를 푸는 동안에는 미로만 보이고, 조각을 조사할 때는 아래 창에 조사 글을, 조사가 끝나면 오른쪽 창에 단서와 진행도 막대를 보인다. 조각의 빛 가루가 막대에 닿는 만큼 진행도가 찬다.
    /// 연습에서는 오른쪽 창과 진행도를 보이지 않고, 빛 가루는 그 자리에서 흩어져 사라진다.
    /// </summary>
    public class EyeReaderInMaze : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private RingMaze _maze;
        [SerializeField] private RingMazePlayer _player;
        [Tooltip("링 미로 대신 푸는 한붓그리기. 씬에는 꺼 두고, 그런 눈에 들어왔을 때만 켠다")]
        [SerializeField] private EyeReaderStroke _stroke;
        [Tooltip("링 미로 대신, 또는 한붓그리기 뒤에 푸는 감각 모으기. 씬에는 꺼 두고, 그런 눈에 들어왔을 때만 켠다")]
        [SerializeField] private EyeReaderSense _sense;
        [Tooltip("동공에서 나오는 목소리와 조각")]
        [SerializeField] private PupilVoice _pupilVoice;
        [Tooltip("조각 조사 글이 적히는 칸")]
        [SerializeField] private FragmentNote _note;
        [Tooltip("조각을 조사하는 동안에만 나오는 아래 창")]
        [SerializeField] private SideWindow _noteWindow;
        [Tooltip("빛 가루가 막대로 모이고 단서를 얻을 때만 나오는 오른쪽 창")]
        [SerializeField] private SideWindow _window;

        [Header("연습")]
        [Tooltip("연습에서 차례로 푸는 한붓그리기들. 비우면 링 미로에 정해 둔 스테이지로 연습한다")]
        [SerializeField] private IrisStrokeStage[] _practiceStrokes = new IrisStrokeStage[0];

        [Header("진행도")]
        [Tooltip("진행도만큼 차는 막대. 부모의 너비 안에서 늘어난다")]
        [SerializeField] private RectTransform _progressBar;
        [Tooltip("막대가 비었다가 다 차는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fillSeconds = 2f;

        [Header("단서")]
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField, SceneText] private string _cluesLabel;
        [Tooltip("미로를 풀며 얻은 단서를 한 줄씩 쓰는 글")]
        [SerializeField] private TMP_Text _clues;
        [Tooltip("판을 푼 뒤 단서가 나오기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _clueDelay = 0.5f;
        [Tooltip("단서가 1초에 나오는 글자 수")]
        [SerializeField, Min(1f)] private float _clueLettersPerSecond = 14f;
        [Tooltip("단서가 다 나온 뒤 다음 미로로 넘어가기까지 읽을 시간(초)")]
        [SerializeField, Min(0f)] private float _clueReadSeconds = 1.5f;

        // 지금 푸는 퍼즐. 링 미로, 한붓그리기, 감각 모으기 가운데 하나다.
        private IPeekPuzzle _puzzle;
        private float _amount;
        // 푼 판을 다시 시작해도 줄지 않는, 가장 많이 푼 판 수
        private int _solved;
        // 조각이 없는 눈에서, 푼 판 가운데 단서까지 얻어 진행도에 넣은 판 수
        private int _counted;
        // 지금까지 얻은 단서 수
        private int _clueCount;
        private float _clueLetters;
        private float _clueTimer;
        // 조사 글이나 기억 그림이 뜬 때부터 빛 가루가 막대에 다 모일 때까지인지
        private bool _inspecting;
        private readonly StringBuilder _builder = new StringBuilder();

        /// <summary>판독기에서 고른 눈으로 들어왔는지. 연습으로 바로 들어왔으면 거짓이다</summary>
        private static bool FromReader => EyeReaderProgress.Entered >= 0;

        void Awake()
        {
            _puzzle = _player;
            IrisStrokeStage[] strokes = FromReader ? EyeReaderProgress.CarriedStrokes : _practiceStrokes;
            bool hasSenses = FromReader && EyeReaderProgress.CarriedSenses != null;
            if (strokes.Length > 0)
            {
                // 링 미로가 Start에서 첫 장면을 시작하기 전에 끈다.
                _maze.gameObject.SetActive(false);
                _stroke.Open(strokes, hasSenses);
                _puzzle = _stroke;
                return;
            }
            if (hasSenses)
            {
                _maze.gameObject.SetActive(false);
                _sense.Open(EyeReaderProgress.CarriedSenses);
                _puzzle = _sense;
                return;
            }
            // 플레이어가 Start에서 첫 미로에 자리를 잡으므로 그 전에 그 눈의 미로로 바꾼다. 연습이면 씬에 정해 둔 미로를 그대로 쓴다.
            if (FromReader) _maze.UseStages(EyeReaderProgress.CarriedMazes);
        }

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            // 판독기를 거쳐 들어온 눈에서는 연습용 조각이 나오지 않게 그 눈의 조각으로 바꾼다.
            if (FromReader) _pupilVoice.UseFragments(EyeReaderProgress.CarriedFragments);
            _pupilVoice.ScatterDust = !FromReader;
            Refresh();
            PaintBar();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            OpenSensesAfterStroke();
            _solved = Mathf.Max(_solved, _puzzle.SolvedStages);
            TickClues(Time.deltaTime);
            if (FromReader)
            {
                _amount = Mathf.MoveTowards(_amount, Goal(), Time.deltaTime / _fillSeconds);
                PaintBar();
            }
            TickWindows();
        }

        /// <summary>
        /// 감각 모으기 앞의 한붓그리기를 다 풀어 동공이 열렸으면 감각 모으기를 켜고, 풀 퍼즐을 그쪽으로 바꾼다.
        /// _puzzle, 한붓그리기의 HasOpened, 넘겨받은 감각 조각을 사용하며, _puzzle과 감각 모으기가 켜져 있는지를 바꾼다.
        /// </summary>
        private void OpenSensesAfterStroke()
        {
            if (!ReferenceEquals(_puzzle, _stroke) || !_stroke.HasOpened) return;
            _sense.Open(EyeReaderProgress.CarriedSenses);
            _puzzle = _sense;
            // 한붓그리기에서 센 판 수는 감각 상황 수와 다르므로 새로 센다.
            _solved = 0;
        }

        /// <summary>
        /// 막대가 찰 값을 구한다. 조각이 있는 눈은 빛 가루가 막대에 닿은 만큼, 없는 눈은 단서까지 얻은 판만큼이다.
        /// 넘겨받은 조각, 모은 조각 수, 닿은 가루의 비율, _counted, 판 수를 사용하며, 값(0~1)을 반환한다.
        /// </summary>
        private float Goal()
        {
            int fragments = EyeReaderProgress.CarriedFragments.Length;
            if (fragments == 0) return (float)_counted / _puzzle.StageCount;
            return (_pupilVoice.Collected.Count + _pupilVoice.Delivering) / fragments;
        }

        /// <summary>
        /// 새로 얻은 단서가 있으면 한 글자씩 쓰고, 다 쓰고 읽을 시간이 지날 때까지 다음 미로를 멈춰 둔다.
        /// 단서를 다 쓰면 그 판을 진행도에 넣는다.
        /// dt, 얻은 단서 수, 넘겨받은 단서를 사용하며, 단서 글과 _clueCount, _clueLetters, _clueTimer, _counted, 퍼즐의 멈춤을 바꾼다.
        /// </summary>
        private void TickClues(float dt)
        {
            int count = EarnedClues();
            if (count > _clueCount)
            {
                // 이미 쓴 글자 뒤에서부터 이어 나오게 한다.
                _clueLetters = _clues.text.Length;
                _clueCount = count;
                _clueTimer = 0f;
                _puzzle.HoldAfterClear = true;
                WriteClues();
            }

            if (_puzzle.HoldAfterClear)
            {
                _clueTimer += dt;
                if (_clueTimer >= _clueDelay && _clueLetters < _clues.text.Length)
                {
                    _clueLetters = Mathf.Min(_clues.text.Length, _clueLetters + _clueLettersPerSecond * dt);
                    _clueTimer = _clueDelay;
                }
                if (_clueLetters >= _clues.text.Length) _counted = _solved;
                if (_clueTimer >= _clueDelay + _clueReadSeconds) _puzzle.HoldAfterClear = false;
                _clues.maxVisibleCharacters = Mathf.FloorToInt(_clueLetters);
            }
        }

        /// <summary>
        /// 조사 글이 떠 있는 동안에는 아래 창을, 조사 글이나 기억 그림을 넘겨 조사가 끝나 빛 가루가 막대로 모이고 단서를 읽는 동안에는 오른쪽 창을 꺼내 둔다. 연습에서는 오른쪽 창을 꺼내지 않는다.
        /// 조사 글이나 기억 그림이 떠 있는지, 조각 장면과 단서 읽기가 이어지는지를 사용하며, _inspecting과 두 창이 나와 있는지를 바꾼다.
        /// </summary>
        private void TickWindows()
        {
            bool reading = _note.IsOpen || _pupilVoice.IsPictureOpen;
            if (reading) _inspecting = true;
            else if (!_pupilVoice.IsPlaying) _inspecting = false;
            _noteWindow.SetShown(_note.IsOpen);
            _window.SetShown(FromReader && ((_inspecting && !reading) || _puzzle.HoldAfterClear));
        }

        /// <summary>
        /// 지금까지 얻은 단서 수를 구한다. 조각이 있는 눈은 빛 가루가 막대에 다 모인 조각만큼, 없는 눈은 푼 판만큼 얻는다.
        /// 넘겨받은 조각, 모은 조각 수, _solved, 판 수를 사용하며, 단서 수를 반환한다.
        /// </summary>
        private int EarnedClues() => EyeReaderProgress.CarriedFragments.Length > 0
            ? CluesFor(_pupilVoice.Collected.Count, EyeReaderProgress.CarriedFragments.Length)
            : CluesFor(_solved, _puzzle.StageCount);

        /// <summary>
        /// 전체 가운데 그만큼 했을 때 얻은 단서 수를 구한다. 단서를 고르게 나누되 처음에 첫 단서를 준다.
        /// done(얻은 조각이나 푼 판 수)과 total(전체 수), 넘겨받은 단서 수를 사용하며, 단서 수를 반환한다.
        /// </summary>
        private static int CluesFor(int done, int total) => Mathf.CeilToInt((float)done * EyeReaderProgress.CarriedClues.Length / total);

        /// <summary>
        /// 얻은 단서를 현재 언어로 한 줄씩 쓴다. 얻은 단서가 없으면 제목도 비운다.
        /// _clueCount와 넘겨받은 단서를 사용하며, 단서 제목과 단서 글을 바꾼다.
        /// </summary>
        private void WriteClues()
        {
            _builder.Clear();
            for (int i = 0; i < _clueCount; i++)
            {
                if (i > 0) _builder.Append('\n');
                _builder.Append("· ").Append(Strings.Scene(EyeReaderProgress.CarriedClues[ClueIndex(i)]));
            }
            _clues.text = _builder.ToString();
            _cluesTitle.text = _clueCount > 0 ? Strings.Scene(_cluesLabel) : "";
        }

        /// <summary>
        /// 몇 번째로 얻은 단서가 단서 목록의 몇 번인지 구한다. 단서와 조각의 수가 같은 눈은 단서가 조각과 짝이므로, 그 차례에 모은 조각의 짝을 쓴다. 아니면 목록의 순서 그대로다.
        /// order(얻은 차례, 0부터), 넘겨받은 단서와 조각, 모은 조각을 사용하며, 단서 번호를 반환한다.
        /// </summary>
        private int ClueIndex(int order)
        {
            string[] fragments = EyeReaderProgress.CarriedFragments;
            if (fragments.Length != EyeReaderProgress.CarriedClues.Length || order >= _pupilVoice.Collected.Count) return order;
            int index = Array.IndexOf(fragments, _pupilVoice.Collected[order]);
            return index >= 0 ? index : order;
        }

        /// <summary>
        /// 진행도 막대를 지금 값만큼 채운다.
        /// _amount를 사용하며, 막대의 너비를 바꾼다.
        /// </summary>
        private void PaintBar()
        {
            if (!Mathf.Approximately(_progressBar.anchorMax.x, _amount)) _progressBar.anchorMax = new Vector2(_amount, 1f);
        }

        /// <summary>
        /// 얻은 단서를 현재 언어로 다시 쓴다.
        /// _clueCount와 넘겨받은 단서를 사용하며, 단서 제목과 단서 글을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            WriteClues();
            // 언어를 바꾸면 글자 수가 달라지므로 쓰던 단서는 바로 다 보인다.
            _clueLetters = _clues.text.Length;
            _clues.maxVisibleCharacters = _clues.text.Length;
        }
    }
}
