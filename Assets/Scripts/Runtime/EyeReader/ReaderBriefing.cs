using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기계눈이 도착하기 전 동료가 찾아오는 장면의 순서를 맡는다. 처음이면 동료를 들여보내고, 연습하고 돌아왔으면 앉아 있는 동료와 남은 대화부터 잇는다.
    /// 동료가 들고 온 판독기를 책상에 내려놓는 모습과 그 안의 교보재도 대화 줄에 맞춰 보인다. 연습을 고르면 판독기를 플레이어가 직접 쓰게 내준다. 동료가 나가면 판독기에 기계눈이 들어올 수 있다고 알린다. 대화와 문, 씬 넘기기는 게임 흐름이 한다.
    /// 손님이 자기 등장 상태를 정하고 판독기가 자기 그림을 칠한 뒤에 이어받도록 가장 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class ReaderBriefing : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("찾아오는 동료. '나중에 등장'을 켜 둔다")]
        [SerializeField] private Client _visitor;
        [Tooltip("동료와의 대화")]
        [SerializeField] private ClientCase _case;
        [Tooltip("연습할 때 플레이어가 직접 쓸 판독기")]
        [SerializeField] private EyeReader _reader;

        [Header("연습한 뒤")]
        [Tooltip("연습하고 돌아왔을 때만 앞에 붙는 말의 엔딩 id")]
        [SerializeField] private string _practicedEnding = "practiced";
        [Tooltip("연습을 했든 안 했든 나오는 마지막 말의 엔딩 id. 다 넘기면 동료가 나간다")]
        [SerializeField] private string _lastEnding = "arrived";

        [Header("들고 온 판독기")]
        [Tooltip("책상에 놓일 판독기 전체. 씬에 놓아 둔 자리가 내려놓을 자리다")]
        [SerializeField] private Transform _machine;
        [Tooltip("판독기의 화면. 다 내려놓은 뒤에 켜진다")]
        [SerializeField] private GameObject _machineScreen;
        [Tooltip("내려놓는 동안 서서히 나타나는 판독기의 그림들")]
        [SerializeField] private SpriteRenderer[] _machineArt = new SpriteRenderer[0];
        [Tooltip("첫 대화(@greet)의 몇 번째 줄이 뜰 때 내려놓을지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _placeLine = 2;
        [Tooltip("이만큼 위에서 내려온다")]
        [SerializeField, Min(0f)] private float _placeHeight = 0.6f;
        [Tooltip("내려놓는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _placeSeconds = 0.4f;
        [Tooltip("내려놓는 시간 가운데 그림이 다 나타나기까지의 비율")]
        [SerializeField, Range(0.05f, 1f)] private float _placeFade = 0.5f;
        [Tooltip("책상에 닿을 때 나는 소리")]
        [SerializeField] private SoundCue _placeSound = SoundCue.OrbSeat;

        [Header("교보재")]
        [Tooltip("판독기 창 안의 교보재 그림. 오브젝트를 꺼 두면 필요할 때 켠다")]
        [SerializeField] private SpriteRenderer _sample;
        [Tooltip("첫 대화(@greet)의 몇 번째 줄이 뜰 때 보일지. 첫 줄이 0이다. 마지막 말의 끝 줄이 뜨면 사라진다")]
        [SerializeField, Min(0)] private int _sampleLine = 18;
        [Tooltip("교보재가 나타나거나 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _sampleSeconds = 0.5f;

        private bool _started;
        private Vector3 _machineRest;
        // 씬에 정해 둔 판독기 그림마다의 불투명도
        private float[] _artAlphas;
        private bool _placing;
        private float _placeTime;
        private bool _sampleShown;
        private float _sampleAmount;
        private float _sampleAlpha;

        /// <summary>동료가 이미 다녀가 기계눈이 들어와도 되는지</summary>
        public bool Finished => EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Done;

        void Start()
        {
            _machineRest = _machine.localPosition;
            _artAlphas = new float[_machineArt.Length];
            for (int i = 0; i < _machineArt.Length; i++) _artAlphas[i] = _machineArt[i].color.a;
            _sampleAlpha = _sample.color.a;
            // 아직 들고 오지 않았으면 책상을 비워 둔다. 다른 컴포넌트가 준비를 마친 뒤라야 꺼도 되므로 Awake에서 끄지 않는다.
            if (EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.NotStarted) _machine.gameObject.SetActive(false);
            if (EyeReaderProgress.Briefing != EyeReaderProgress.BriefingStage.Practicing) return;
            _sampleShown = true;
            _sampleAmount = 1f;
            _visitor.Present = true;
            // 화면이 밝아지는 동안 눌러서 처음 대화를 다시 시작하지 못하게 잠시 끝난 손님으로 둔다.
            _visitor.Resolved = true;
            _case.SkipGreet();
        }

        void Update()
        {
            if (Finished) return;
            if (_flow.GuestGone)
            {
                EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Done;
                _sampleShown = false;
                // 줄 번호가 대화와 맞지 않아 아직 놓이지 않았어도 다음 일을 할 수 있게 한다.
                PlaceMachine();
                return;
            }
            if (_started)
            {
                WatchLines();
                WatchPractice();
                return;
            }
            // 연습하고 돌아왔으면 교보재의 이름을 맞히고 책상까지 다 물러난 뒤에 말을 잇는다.
            if (_flow.Fade > 0f || _reader.IsNaming || !_reader.IsAtDesk) return;
            _started = true;
            if (EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Practicing) ResumeAfterPractice();
            else _flow.BeginArrival(_visitor);
        }

        void LateUpdate()
        {
            if (_placing) TickPlacing(Time.deltaTime);
            TickSample(Time.deltaTime);
        }

        /// <summary>
        /// 지금 뜬 대화 줄에 맞춰 판독기를 내려놓고 교보재를 보이거나 치운다.
        /// 첫 대화의 줄 번호와 마지막 말이 끝 줄인지를 사용하며, 판독기 내려놓기를 시작하고 _sampleShown을 바꾼다.
        /// </summary>
        private void WatchLines()
        {
            EyeMazeDirector director = _flow.Director;
            if (director.Ending.HeartFinished) _sampleShown = false;
            if (EyeReaderProgress.Briefing != EyeReaderProgress.BriefingStage.NotStarted || !director.Dialogue.IsReadingResponse) return;
            int line = director.Dialogue.ResponseLine;
            if (line >= _placeLine) PlaceMachine();
            if (line >= _sampleLine) _sampleShown = true;
        }

        /// <summary>
        /// 판독기를 책상에 내려놓기 시작한다. 이미 놓였으면 그대로 둔다.
        /// 입력값은 없으며, 판독기를 켜고 화면은 끈 채 _placing과 _placeTime을 바꾼다.
        /// </summary>
        private void PlaceMachine()
        {
            if (_machine.gameObject.activeSelf) return;
            _machineScreen.SetActive(false);
            _machine.gameObject.SetActive(true);
            _placing = true;
            _placeTime = 0f;
        }

        /// <summary>
        /// 판독기를 위에서 제자리로 내리며 그림을 나타낸다. 다 내려오면 소리를 내고 화면을 켠다.
        /// dt와 내려놓기 설정을 사용하며, 판독기의 자리와 그림의 불투명도, 화면, _placing을 바꾼다.
        /// </summary>
        private void TickPlacing(float dt)
        {
            _placeTime = Mathf.MoveTowards(_placeTime, 1f, dt / _placeSeconds);
            _machine.localPosition = _machineRest + Vector3.up * (_placeHeight * (1f - _placeTime * _placeTime));
            float shown = Mathf.Clamp01(_placeTime / _placeFade);
            for (int i = 0; i < _machineArt.Length; i++) PaintAlpha(_machineArt[i], _artAlphas[i] * shown);
            if (_placeTime < 1f) return;
            _placing = false;
            _machineScreen.SetActive(true);
            GameSound.Play(_placeSound);
        }

        /// <summary>
        /// 교보재를 서서히 나타내거나 사라지게 하고, 다 사라지면 끈다.
        /// dt, _sampleShown, _sampleSeconds를 사용하며, _sampleAmount와 교보재 그림을 바꾼다.
        /// </summary>
        private void TickSample(float dt)
        {
            _sampleAmount = Mathf.MoveTowards(_sampleAmount, _sampleShown ? 1f : 0f, dt / _sampleSeconds);
            bool visible = _sampleAmount > 0f;
            if (_sample.gameObject.activeSelf != visible) _sample.gameObject.SetActive(visible);
            if (visible) PaintAlpha(_sample, _sampleAlpha * _sampleAmount);
        }

        /// <summary>
        /// 그림의 불투명도를 정한다.
        /// target과 alpha를 사용하며, 그 그림의 색을 바꾼다.
        /// </summary>
        private static void PaintAlpha(SpriteRenderer target, float alpha)
        {
            Color color = target.color;
            color.a = alpha;
            target.color = color;
        }

        /// <summary>
        /// 대화에서 연습을 고르고 설명까지 다 들으면 연습 중이라고 기억하고, 플레이어가 판독기의 교보재를 들여다볼 수 있게 한다.
        /// 디렉터의 다음 씬 요청을 사용하며, 장면이 어디까지 왔는지의 기억과 동료의 상태, 판독기의 상태를 바꾼다.
        /// </summary>
        private void WatchPractice()
        {
            if (EyeReaderProgress.Briefing != EyeReaderProgress.BriefingStage.NotStarted || !_flow.Director.NextSceneRequested) return;
            EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Practicing;
            // 줄 번호가 대화와 맞지 않았어도 들여다볼 것이 있게 한다.
            PlaceMachine();
            _sampleShown = true;
            // 판독기를 고르는 동안 동료를 눌러 대화를 다시 시작하지 못하게 끝난 손님으로 둔다.
            _visitor.Resolved = true;
            _reader.OfferSample();
        }

        /// <summary>
        /// 연습하고 돌아온 자리에서 첫 대화 없이 마지막 말을 시작한다. 연습한 뒤에만 하는 말을 그 앞에 붙인다.
        /// _case의 두 엔딩을 사용하며, 흐름 상태와 디렉터의 엔딩을 바꾼다.
        /// </summary>
        private void ResumeAfterPractice()
        {
            _visitor.Resolved = false;
            _flow.BeginEncounter(_visitor);
            EyeMazeDirector director = _flow.Director;
            string practiced = string.Join("\n", director.Client.FindEnding(_practicedEnding).Lines);
            director.Ending.StartEnding(_lastEnding, practiced);
        }
    }
}
