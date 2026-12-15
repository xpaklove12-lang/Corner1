using System.Text;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 미로 씬의 미로를 두른 판독기 기계. 판독기에서 넘겨받은 마음의 소리를 같은 자리에 이어 보이고, 미로를 한 판 풀 때마다 진행도 막대를 채운다.
    /// 동공에서 나오는 조각을 그 눈의 것으로 바꾸고, 조각을 조사해 얻을 때마다 단서를 하나씩 써 보인다.
    /// 기계의 그림과 글은 판독기 씬과 같은 크기와 자리로 놓여 있어야 씬이 바뀔 때 이어져 보인다.
    /// </summary>
    public class EyeReaderInMaze : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private RingMaze _maze;
        [SerializeField] private RingMazePlayer _player;
        [Tooltip("동공에서 나오는 목소리. 나오는 동안 기계의 마음의 소리를 옅게 한다")]
        [SerializeField] private PupilVoice _pupilVoice;
        [Tooltip("미로를 떠나는 중인지 알려 주는 씬 흐름")]
        [SerializeField] private PeekSceneFlow _sceneFlow;
        [Tooltip("몇 번째 눈인지 알리는 작은 등. 순서가 눈 번호다")]
        [SerializeField] private SpriteRenderer[] _lamps = new SpriteRenderer[0];

        [Header("진행도")]
        [SerializeField] private TMP_Text _progressTitle;
        [SerializeField, SceneText] private string _progressLabel;
        [Tooltip("진행도만큼 차는 막대. 부모의 너비 안에서 늘어난다")]
        [SerializeField] private RectTransform _progressBar;
        [Tooltip("막대가 비었다가 다 차는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fillSeconds = 2f;

        [Header("마음의 소리")]
        [SerializeField] private TMP_Text _voice;
        [Tooltip("동공에서 다른 목소리가 나오는 동안 남는 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.2f;
        [Tooltip("글이 옅어지거나 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _dimSeconds = 0.6f;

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

        [Header("작은 등")]
        [Tooltip("들어온 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampSelected = 1f;
        [Tooltip("보고 온 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampDone = 0.45f;
        [Tooltip("아직 보지 않은 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampIdle = 0.12f;

        private float _amount;
        // 푼 판을 다시 시작해도 줄지 않는, 가장 많이 푼 판 수
        private int _solved;
        // 지금까지 얻은 단서 수
        private int _clueCount;
        private float _clueLetters;
        private float _clueTimer;
        private readonly StringBuilder _builder = new StringBuilder();

        /// <summary>판독기에서 고른 눈으로 들어왔는지. 연습으로 바로 들어왔으면 거짓이다</summary>
        private static bool FromReader => EyeReaderProgress.Entered >= 0;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            // 판독기를 거쳐 들어온 눈에서는 연습용 조각이 나오지 않게 그 눈의 조각으로 바꾼다.
            if (FromReader) _pupilVoice.UseFragments(EyeReaderProgress.CarriedFragments);
            Refresh();
            _amount = EyeReaderProgress.CarriedFrom;
            PaintBar();
            PaintLamps();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            _solved = Mathf.Max(_solved, _player.SolvedStages);
            TickClues(Time.deltaTime);
            float goal = Mathf.Lerp(EyeReaderProgress.CarriedFrom, EyeReaderProgress.CarriedTo, (float)_solved / _maze.StageCount);
            _amount = Mathf.MoveTowards(_amount, goal, Time.deltaTime / _fillSeconds);
            PaintBar();

            float alpha = Mathf.MoveTowards(_voice.alpha, _pupilVoice.IsPlaying ? _dimAlpha : 1f, (1f - _dimAlpha) * Time.deltaTime / _dimSeconds);
            if (!Mathf.Approximately(_voice.alpha, alpha)) _voice.alpha = alpha;
        }

        /// <summary>
        /// 새로 얻은 단서가 있으면 한 글자씩 쓰고, 다 쓰고 읽을 시간이 지날 때까지 다음 미로를 멈춰 둔다. 미로를 떠날 때는 글을 옅게 한다.
        /// dt, 얻은 단서 수, 넘겨받은 단서를 사용하며, 단서 글과 _clueCount, _clueLetters, _clueTimer, 플레이어의 멈춤을 바꾼다.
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
                _player.HoldAfterClear = true;
                WriteClues();
            }

            if (_player.HoldAfterClear)
            {
                _clueTimer += dt;
                if (_clueTimer >= _clueDelay && _clueLetters < _clues.text.Length)
                {
                    _clueLetters = Mathf.Min(_clues.text.Length, _clueLetters + _clueLettersPerSecond * dt);
                    _clueTimer = _clueDelay;
                }
                if (_clueTimer >= _clueDelay + _clueReadSeconds) _player.HoldAfterClear = false;
                _clues.maxVisibleCharacters = Mathf.FloorToInt(_clueLetters);
            }

            float alpha = Mathf.MoveTowards(_clues.alpha, _sceneFlow.IsLeaving ? 0f : 1f, dt / _dimSeconds);
            if (Mathf.Approximately(_clues.alpha, alpha)) return;
            _clues.alpha = alpha;
            _cluesTitle.alpha = alpha;
        }

        /// <summary>
        /// 지금까지 얻은 단서 수를 구한다. 조각이 있는 눈은 조각이 칸에 들어간 만큼, 없는 눈은 푼 판만큼 얻는다.
        /// 넘겨받은 조각과 단서, 모은 조각 수, _solved를 사용하며, 단서 수를 반환한다.
        /// </summary>
        private int EarnedClues() => EyeReaderProgress.CarriedFragments.Length > 0
            ? Mathf.Min(_pupilVoice.Collected.Count, EyeReaderProgress.CarriedClues.Length)
            : CluesFor(_solved);

        /// <summary>
        /// 그만큼 판을 풀었을 때 얻은 단서 수를 구한다. 단서를 판에 고르게 나누되 첫 판에서 첫 단서를 준다.
        /// solved(푼 판 수)와 넘겨받은 단서 수, 판 수를 사용하며, 단서 수를 반환한다.
        /// </summary>
        private int CluesFor(int solved) => Mathf.CeilToInt((float)solved * EyeReaderProgress.CarriedClues.Length / _maze.StageCount);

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
                _builder.Append("· ").Append(Strings.Scene(EyeReaderProgress.CarriedClues[i]));
            }
            _clues.text = _builder.ToString();
            _cluesTitle.text = _clueCount > 0 ? Strings.Scene(_cluesLabel) : "";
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
        /// 들어온 눈과 보고 온 눈에 맞춰 작은 등을 칠한다.
        /// 들어간 눈 번호와 마친 눈 기억, 등 밝기를 사용하며, 작은 등의 불투명도를 바꾼다.
        /// </summary>
        private void PaintLamps()
        {
            for (int i = 0; i < _lamps.Length; i++)
            {
                Color color = _lamps[i].color;
                color.a = i == EyeReaderProgress.Entered ? _lampSelected : EyeReaderProgress.IsDone(i) ? _lampDone : _lampIdle;
                _lamps[i].color = color;
            }
        }

        /// <summary>
        /// 진행도 제목과 넘겨받은 마음의 소리, 얻은 단서를 현재 언어로 다시 쓴다.
        /// _progressLabel과 넘겨받은 글을 사용하며, 화면 글을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            _progressTitle.text = Strings.Scene(_progressLabel);
            string voice = EyeReaderProgress.CarriedVoice;
            _voice.text = string.IsNullOrEmpty(voice) ? "" : Strings.Scene(voice);
            WriteClues();
            // 언어를 바꾸면 글자 수가 달라지므로 쓰던 단서는 바로 다 보인다.
            _clueLetters = _clues.text.Length;
            _clues.maxVisibleCharacters = _clues.text.Length;
        }
    }
}
