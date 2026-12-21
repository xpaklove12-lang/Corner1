using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 명단에 없는 눈을 검색한 뒤 동료가 찾아와 판독기에 음성추출 모듈을 끼우는 장면.
    /// 동료가 장치를 가지러 나갔다 오는 동안 화면을 검게 가리고, 끼우는 줄에서 모듈을 정해 둔 쪽에서 밀어 넣어 불을 켠다.
    /// </summary>
    public class VoiceModuleVisit : ReaderVisit
    {
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 동료가 나가 화면이 어두워질지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _leaveLine = 5;
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 동료가 돌아와 화면이 밝아질지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _returnLine = 6;
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 판독기에 모듈을 끼울지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _insertLine = 8;

        [Header("나갔다 오기")]
        [Tooltip("방을 모두 가리는 검은 그림. 방과 판독기의 어떤 그림보다 앞에 그려야 한다")]
        [SerializeField] private SpriteRenderer _dark;
        [Tooltip("다 어두워지거나 다시 밝아지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _darkSeconds = 0.9f;

        [Header("모듈 끼우기")]
        [Tooltip("판독기에 붙는 모듈. 씬에 놓인 자리가 다 끼운 자리다. 옆으로 나오는 창들과 겹치지 않게 위쪽 모서리에 둔다")]
        [SerializeField] private Transform _module;
        [Tooltip("모듈의 작은 불. 다 끼우면 켜진다")]
        [SerializeField] private SpriteRenderer _moduleLight;
        [Tooltip("끼우기 시작할 때 다 끼운 자리에서 떨어진 거리")]
        [SerializeField] private Vector2 _insertFrom = new Vector2(-1.2f, 0f);
        [Tooltip("모듈이 들어가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _insertSeconds = 0.6f;
        [SerializeField] private SoundCue _insertSound = SoundCue.OrbSeat;

        private Vector3 _moduleRest;
        private bool _absent;
        // 이 장면이 가린 어둠이 아직 남아 있는지. 다른 장면도 같은 어둠을 쓴다
        private bool _darkened;
        private bool _inserting;
        // 모듈이 들어간 정도 (0~1)
        private float _inserted;

        protected override bool IsDue => Reader.NeedsVoiceModule;
        protected override bool IsFinished => EyeReaderProgress.HasVoiceModule && _dark.color.a <= 0f;

        void Start()
        {
            _moduleRest = _module.localPosition;
            _module.gameObject.SetActive(EyeReaderProgress.HasVoiceModule);
        }

        protected override void Update()
        {
            base.Update();
            TickDark(Time.deltaTime);
            if (_inserting) TickInsert(Time.deltaTime);
        }

        /// <summary>
        /// 동료가 나가는 줄과 돌아오는 줄 사이에는 화면을 가리고, 끼우는 줄이 뜨면 모듈을 끼우기 시작한다.
        /// line을 사용하며, _absent와 _inserting, 모듈이 보이는지를 바꾸고 나가고 들어올 때 문소리를 낸다.
        /// </summary>
        protected override void FollowLine(int line)
        {
            bool absent = line >= _leaveLine && line < _returnLine;
            if (absent != _absent)
            {
                _absent = absent;
                _darkened = true;
                GameSound.Play(SoundCue.DoorOpen);
            }
            if (line < _insertLine || _inserting || EyeReaderProgress.HasVoiceModule) return;
            _inserting = true;
            _moduleLight.enabled = false;
            _module.gameObject.SetActive(true);
            PlaceModule();
        }

        /// <summary>
        /// 동료가 나가 있는 동안 화면을 어둡게 하고 돌아오면 걷는다.
        /// dt와 _absent, _darkened, _darkSeconds를 사용하며, _dark의 투명도와 다 걷혔을 때의 _darkened를 바꾼다.
        /// </summary>
        private void TickDark(float dt)
        {
            if (!_darkened) return;
            Color color = _dark.color;
            float goal = _absent ? 1f : 0f;
            if (Mathf.Approximately(color.a, goal))
            {
                _darkened = _absent;
                return;
            }
            color.a = Mathf.MoveTowards(color.a, goal, dt / _darkSeconds);
            _dark.color = color;
        }

        /// <summary>
        /// 모듈을 밀어 넣고, 다 들어가면 소리를 내며 불을 켜고 모듈이 있다고 기억한다.
        /// dt와 _insertSeconds를 사용하며, _inserted와 모듈의 자리, 불, 모듈이 있다는 기억을 바꾼다.
        /// </summary>
        private void TickInsert(float dt)
        {
            _inserted = Mathf.MoveTowards(_inserted, 1f, dt / _insertSeconds);
            PlaceModule();
            if (_inserted < 1f) return;
            _inserting = false;
            _moduleLight.enabled = true;
            EyeReaderProgress.HasVoiceModule = true;
            GameSound.Play(_insertSound);
        }

        /// <summary>
        /// 들어간 정도에 맞춰 모듈을 놓는다. 끝으로 갈수록 빨라져 딸깍 맞물리는 것처럼 보이게 한다.
        /// _inserted와 _insertFrom을 사용하며, 모듈의 자리를 바꾼다.
        /// </summary>
        private void PlaceModule() => _module.localPosition = _moduleRest + (Vector3)_insertFrom * (1f - _inserted * _inserted);
    }
}
