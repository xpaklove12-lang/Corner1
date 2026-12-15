using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 책상 위의 기계눈 판독기. 기계눈이 하나씩 들어와 안에 차고, 창에는 한 번에 하나만 보인다. 단추로 눈 넘기기, 눈 들기, 눈 속으로 들어가기를 맡는다.
    /// 고르기 입력은 책상 화면이 고른 대상으로 받고, 책상 카메라가 자리를 잡은 뒤에 시선을 판독기 쪽으로 돌린다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class EyeReader : FieldInteractable
    {
        /// <summary>판독기가 지금 하는 일</summary>
        private enum Phase { Empty, Loading, Idle, Open, Holding, Entering }

        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름. 카메라와 씬 넘기기를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("판독기 안의 기계눈. 순서가 눈 번호다")]
        [SerializeField] private EyeSocket[] _sockets = new EyeSocket[0];
        [Tooltip("기계눈을 고르면 부를 미로 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _mazeScene;

        [Tooltip("눈을 넘기는 단추들")]
        [SerializeField] private EyeReaderButton[] _buttons = new EyeReaderButton[0];
        [Tooltip("몇 번째 눈이 보이는지 알리는 작은 등. 순서가 눈 번호다")]
        [SerializeField] private SpriteRenderer[] _lamps = new SpriteRenderer[0];

        [Header("기계눈 들어오기")]
        [Tooltip("화면이 밝아지고 나서 첫 눈이 들어오기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _loadDelaySeconds = 1.2f;
        [Tooltip("한 눈이 들어오고 다음 눈으로 넘어가기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _loadGapSeconds = 0.15f;
        [Tooltip("눈 하나가 자리로 내려오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _loadSeconds = 0.4f;
        [Tooltip("기계눈이 들어오는 동안 깜빡이는 기계 표시등")]
        [SerializeField] private SpriteRenderer _signal;
        [Tooltip("표시등이 초당 깜빡이는 횟수")]
        [SerializeField, Min(0f)] private float _signalRate = 1.4f;

        [Header("눈 넘기기")]
        [Tooltip("안에서 이웃한 두 눈 사이의 거리. 창의 지름보다 넉넉히 넓어야 한 번에 하나만 보인다")]
        [SerializeField, Min(0.1f)] private float _spacing = 4.2f;
        [Tooltip("다음 눈이 창에 들어오는 빠르기. 작을수록 빠르다(초)")]
        [SerializeField, Min(0.01f)] private float _turnSeconds = 0.12f;
        [Tooltip("보이는 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampSelected = 1f;
        [Tooltip("보고 온 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampDone = 0.45f;
        [Tooltip("아직 보지 않은 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampIdle = 0.12f;

        [Header("불빛")]
        [Tooltip("보이는 눈의 렌즈 불빛 세기")]
        [SerializeField, Range(0f, 1f)] private float _selectedLight = 0.8f;
        [Tooltip("보이는 눈을 가리켰을 때 불빛이 더 밝아지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _hoverLight = 0.15f;

        [Header("시선")]
        [Tooltip("판독기로 다가갔을 때 카메라가 옮겨 갈 자리")]
        [SerializeField] private Transform _viewPoint;
        [Tooltip("판독기로 다가갔을 때 바라볼 자리")]
        [SerializeField] private Transform _focusPoint;
        [Tooltip("판독기로 다가갔을 때의 시야각")]
        [SerializeField, Range(1f, 90f)] private float _focusFov = 33f;
        [Tooltip("시선이 다가가거나 물러나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _focusSeconds = 0.8f;
        [Tooltip("명단을 볼 때 시선이 오른쪽으로 옮겨 가는 거리")]
        [SerializeField] private float _rosterShift = 3.3f;
        [Tooltip("명단 쪽으로 옮겨 가거나 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _rosterSeconds = 0.5f;
        [Tooltip("다가갔을 때 판독기 뒤의 방을 어둡게 하는 그림")]
        [SerializeField] private SpriteRenderer _roomShade;
        [Tooltip("다가갔을 때 방이 가장 어두울 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _roomShadeAlpha = 0.6f;

        [Header("눈 들기")]
        [Tooltip("든 눈을 카메라에서 얼마나 앞에 둘지")]
        [SerializeField, Min(0.5f)] private float _heldDistance = 4f;
        [Tooltip("눈앞까지 올라오거나 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _holdSeconds = 0.5f;
        [Tooltip("든 눈 뒤를 어둡게 하는 그림")]
        [SerializeField] private SpriteRenderer _shade;
        [Tooltip("든 눈 뒤가 가장 어두울 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _shadeAlpha = 0.7f;
        [Tooltip("든 눈을 그리는 순서. 뒤를 어둡게 하는 그림보다 커야 한다")]
        [SerializeField] private int _heldOrder = 21;

        [Header("들어가기")]
        [Tooltip("든 눈이 미로의 렌즈 테와 같은 크기로 커지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _enterSeconds = 1.6f;
        [Tooltip("다 커졌을 때 기계눈 그림의 높이. 화면 높이가 1이다. 미로 씬의 렌즈 그림과 같아야 이어져 보인다")]
        [SerializeField, Min(0.1f)] private float _enterHeight = 1.24f;
        [Tooltip("다 커졌을 때 기계눈 가운데의 세로 자리. 화면 아래가 0, 위가 1이다. 미로 씬의 렌즈 그림과 같아야 이어져 보인다")]
        [SerializeField, Range(0f, 1f)] private float _enterCenterY = 0.45f;
        [Tooltip("커지는 동안 이만큼 지나면 렌즈 안의 불빛을 끈다")]
        [SerializeField, Range(0f, 1f)] private float _enterLightOff = 0.45f;
        [Tooltip("들어가는 동안 함께 옅어지는 이 방의 화면 색감. 미로 씬과 색이 이어지게 한다")]
        [SerializeField] private Volume[] _roomLooks = new Volume[0];

        [Header("돌아옴")]
        [Tooltip("미로에서 돌아와 화면이 밝아진 뒤 그 눈의 단서가 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _checkDelaySeconds = 0.4f;

        private Phase _phase = Phase.Empty;
        private float _timer;
        private float _focus;
        private float _hold;
        // 명단 쪽으로 옮겨 간 정도 (0~1)
        private float _roster;
        private bool _rosterView;
        private float _enter;
        // 미로 씬으로 바꾸라고 이미 알렸는지
        private bool _cut;
        private float _signalAlpha;
        private float _signalTimer;
        // 자리를 잡은 눈의 수
        private int _loaded;
        // 창에 보이는 눈 번호
        private int _selected;
        // 넘긴 칸을 모두 더한 값. 마지막 눈에서 첫 눈으로도 같은 방향으로 이어 돌기 위해 번호로 줄이지 않고 둔다.
        private int _turnTarget;
        private float _turn;
        private float _turnVelocity;
        private EyeSocket _held;
        // 이번 프레임에 고르기로 상태가 바뀌었는지. 같은 누름이 내려놓기로 다시 쓰이지 않게 한다.
        private int _choseFrame = -1;
        // 물러나기 입력을 다른 곳에서 이미 쓴 프레임
        private int _skipBackFrame = -1;
        // 돌아와서 아직 단서를 보이지 않은 눈 번호. 없으면 -1이다.
        private int _returned = -1;

        public override bool Available => _phase == Phase.Idle && _focus <= 0f;
        public override string Verb => Strings.Get("verb.use");

        /// <summary>눈을 고르거나 판독기 화면을 만질 수 있는 때인지. 다가가는 중이거나 눈을 들고 있으면 거짓이다</summary>
        public bool CanOperate => _phase == Phase.Open && _focus >= 1f && _hold <= 0f && _returned < 0;
        /// <summary>지금 창에 보이는 눈 번호</summary>
        public int Selected => _selected;
        /// <summary>창에 보일 눈이 기계에 들어와 있는지</summary>
        public bool HasEye => _selected < _loaded;
        /// <summary>판독기의 눈 자리 수</summary>
        public int SocketCount => _sockets.Length;
        /// <summary>지금 보이는 눈의 단서 문구</summary>
        public string[] SelectedClues => _sockets[_selected].Clues;
        /// <summary>지금 보이는 눈을 보고 돌아왔는지. 막 돌아와 단서가 아직 나오지 않았으면 거짓이다</summary>
        public bool SelectedSeen => _selected != _returned && EyeReaderProgress.IsDone(_selected);

        /// <summary>지금 보이는 눈의 마음의 소리. 들여다보기 전과 뒤가 다르다</summary>
        public string SelectedVoice => SelectedSeen ? _sockets[_selected].SeenVoice : _sockets[_selected].Voice;

        /// <summary>넘기던 눈이 창 가운데에 멈췄는지</summary>
        private bool IsSettled => Mathf.Approximately(_turn, _turnTarget);

        void Start()
        {
            _signalAlpha = _signal.color.a;
            // 이미 받은 눈이 있으면 미로에 다녀온 것이므로 들어오는 장면을 되풀이하지 않는다.
            if (EyeReaderProgress.TakeReturned(out _returned))
            {
                _phase = Phase.Open;
                _focus = 1f;
                _selected = _turnTarget = _returned;
                _turn = _returned;
                _loaded = _sockets.Length;
            }
            for (int i = 0; i < _sockets.Length; i++) _sockets[i].SetLoaded(i < _loaded ? 1f : 0f);
            PaintAlpha(_signal, 0f);
            PaintAlpha(_shade, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (_phase)
            {
                case Phase.Empty: TickEmpty(dt); break;
                case Phase.Loading: TickLoading(dt); break;
                case Phase.Open: TickOpen(dt); break;
                case Phase.Holding: TickHolding(); break;
                case Phase.Entering: TickEntering(dt); break;
            }

            bool near = _phase == Phase.Open || _phase == Phase.Holding || _phase == Phase.Entering;
            _focus = Mathf.MoveTowards(_focus, near ? 1f : 0f, dt / _focusSeconds);
            _roster = Mathf.MoveTowards(_roster, _rosterView && _phase == Phase.Open ? 1f : 0f, dt / _rosterSeconds);
            TickTurn(dt);

            bool holding = _phase == Phase.Holding || _phase == Phase.Entering;
            _hold = Mathf.MoveTowards(_hold, holding ? 1f : 0f, dt / _holdSeconds);
            if (!holding && _hold <= 0f) _held = null;
            for (int i = 0; i < _sockets.Length; i++)
            {
                EyeSocket socket = _sockets[i];
                socket.Tick(IsPointed(socket), LightOf(i), dt);
            }
        }

        void LateUpdate()
        {
            Camera cam = _flow.Cam;
            if (_focus > 0f) AimCamera(cam);
            Transform eye = cam.transform;
            float held = Mathf.SmoothStep(0f, 1f, _hold);
            float enter = Mathf.SmoothStep(0f, 1f, _enter);
            float screenHeight = 2f * _heldDistance * HalfTan(cam.fieldOfView);
            Vector3 front = eye.position + eye.forward * _heldDistance + eye.up * ((_enterCenterY - 0.5f) * screenHeight * enter);
            foreach (EyeSocket socket in _sockets)
            {
                bool isHeld = socket == _held;
                socket.Place(front, eye.rotation, isHeld ? held : 0f, _heldOrder, isHeld ? enter : 0f, _enterHeight * screenHeight);
            }
            PaintAlpha(_shade, Mathf.Lerp(held * _shadeAlpha, 1f, enter));
            PaintAlpha(_roomShade, Mathf.SmoothStep(0f, 1f, _focus) * _roomShadeAlpha);
        }

        /// <summary>
        /// 판독기로 다가가기 시작한다.
        /// flow는 쓰지 않으며, _phase를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            _phase = Phase.Open;
            _choseFrame = Time.frameCount;
        }

        /// <summary>
        /// 그 눈을 지금 누를 수 있는지 알려 준다. 창 가운데에 멈춘, 아직 보지 않은 눈만 누를 수 있고, 눈을 들었으면 든 눈만 누를 수 있다.
        /// socket과 _phase, CanOperate, 보이는 눈을 사용하며, 누를 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanPick(EyeSocket socket)
        {
            if (_phase == Phase.Holding) return socket == _held && _hold >= 1f;
            return CanOperate && IsSettled && socket == _sockets[_selected] && !EyeReaderProgress.IsDone(_selected);
        }

        /// <summary>
        /// 그 칸의 눈을 지금 눈앞에 들고 있는지 알려 준다.
        /// socket을 사용하며, 들고 있으면 true를 반환한다.
        /// </summary>
        public bool IsHolding(EyeSocket socket) => socket == _held;

        /// <summary>
        /// 판독기 앞에서 그 대상을 가리키고 있는지 알려 준다.
        /// target을 사용하며, 가리키고 있으면 true를 반환한다.
        /// </summary>
        public bool IsPointed(FieldInteractable target) => _phase == Phase.Open && _flow.Nearest == target;

        /// <summary>
        /// 안의 기계눈을 돌려 다음 눈이 창에 나오게 한다. 마지막 눈 다음은 첫 눈이다.
        /// step(왼쪽은 -1, 오른쪽은 1)을 사용하며, 보이는 눈과 같은 방향 단추의 눌린 모습을 바꾼다.
        /// </summary>
        public void Turn(int step)
        {
            TurnTo(_turnTarget + step);
            foreach (EyeReaderButton button in _buttons)
                if (button.Step == step) button.ShowPress();
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 눈의 주인 이름을 적는다.
        /// owner(명단의 원래 이름)를 사용하며, 적은 이름을 바꾼다.
        /// </summary>
        public void WriteOwner(string owner)
        {
            EyeReaderProgress.SetOwner(_selected, owner);
        }

        /// <summary>
        /// 시선을 명단 쪽으로 옮길지 정한다. 눈을 들거나 물러나면 저절로 돌아온다.
        /// on을 사용하며, _rosterView를 바꾼다.
        /// </summary>
        public void SetRosterView(bool on) => _rosterView = on;

        /// <summary>
        /// 이번 프레임의 물러나기 입력을 다른 곳에서 썼다고 알려, 판독기에서 물러나지 않게 한다.
        /// 입력값은 없으며, _skipBackFrame을 바꾼다.
        /// </summary>
        public void SkipBack() => _skipBackFrame = Time.frameCount;

        /// <summary>
        /// 창에 보이는 눈이면 눈앞으로 들고, 이미 든 눈이면 그 속으로 들어가기 시작한다.
        /// socket과 _mazeScene을 사용하며, _phase와 든 눈, 들어간 눈 기억, 씬 전환 상태를 바꾼다.
        /// </summary>
        public void Choose(EyeSocket socket)
        {
            _choseFrame = Time.frameCount;
            if (_phase == Phase.Open)
            {
                _held = socket;
                _phase = Phase.Holding;
                GameSound.Play(SoundCue.Select);
                return;
            }
            _phase = Phase.Entering;
            EyeReaderProgress.Enter(System.Array.IndexOf(_sockets, socket));
            GameSound.Play(SoundCue.Dive);
            _flow.PrepareCutScene(_mazeScene);
        }

        /// <summary>
        /// 든 눈을 미로의 렌즈 크기로 키우며 방의 색감을 걷어 내고, 다 커지면 미로 씬으로 바로 잇는다.
        /// dt, _enterSeconds, _roomLooks를 사용하며, _enter와 색감의 세기, _cut, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void TickEntering(float dt)
        {
            _enter = Mathf.MoveTowards(_enter, 1f, dt / _enterSeconds);
            foreach (Volume look in _roomLooks) look.weight = 1f - Mathf.SmoothStep(0f, 1f, _enter);
            // 다 커진 모습이 한 번은 그려진 뒤에 바꾸도록 불빛까지 꺼졌는지 본다.
            if (!_cut && _enter >= 1f && _held.IsLightOff) _cut = _flow.TryCutScene();
        }

        /// <summary>
        /// 화면이 밝아지고 쉬는 시간이 지나면 기계눈이 들어오게 한다.
        /// dt, 흐름의 어두운 정도, _loadDelaySeconds를 사용하며, _timer와 _phase를 바꾼다.
        /// </summary>
        private void TickEmpty(float dt)
        {
            if (_flow.Fade > 0f) return;
            _timer += dt;
            if (_timer < _loadDelaySeconds) return;
            _timer = 0f;
            _phase = Phase.Loading;
            GameSound.Play(SoundCue.DoorOpen);
        }

        /// <summary>
        /// 기계눈을 창으로 하나 내리고 옆으로 넘기기를 되풀이해 기계를 채운다. 그동안 표시등을 깜빡인다.
        /// dt, _loadGapSeconds, _loadSeconds를 사용하며, 눈이 들어온 정도, 보이는 눈, 표시등, 다 채우면 _phase를 바꾼다.
        /// </summary>
        private void TickLoading(float dt)
        {
            _signalTimer += dt;
            PaintAlpha(_signal, _signalAlpha * (0.5f - 0.5f * Mathf.Cos(_signalTimer * _signalRate * 2f * Mathf.PI)));
            if (!IsSettled) return;
            if (_loaded == _sockets.Length && _selected == 0)
            {
                _phase = Phase.Idle;
                PaintAlpha(_signal, 0f);
                return;
            }
            _timer += dt;
            if (_selected == _loaded)
            {
                float load = Mathf.Clamp01(_timer / _loadSeconds);
                _sockets[_loaded].SetLoaded(load);
                if (load < 1f) return;
                _loaded++;
                GameSound.Play(SoundCue.OrbSeat);
            }
            if (_timer < _loadSeconds + _loadGapSeconds) return;
            _timer = 0f;
            // 마지막 눈까지 채우고 한 칸 더 넘기면 첫 눈으로 돌아온다.
            TurnTo(_turnTarget + 1);
        }

        /// <summary>
        /// 보일 눈을 정하고 그쪽으로 돌기 시작한다.
        /// target(넘긴 칸을 모두 더한 값)을 사용하며, _turnTarget과 _selected를 바꾼다.
        /// </summary>
        private void TurnTo(int target)
        {
            _turnTarget = target;
            _selected = (int)Mathf.Repeat(target, _sockets.Length);
        }

        /// <summary>
        /// 안의 기계눈을 보일 눈 쪽으로 돌리고 작은 등을 칠한다.
        /// dt, _turnTarget, _turnSeconds, _spacing을 사용하며, _turn과 눈마다의 가로 자리, 등 밝기를 바꾼다.
        /// </summary>
        private void TickTurn(float dt)
        {
            _turn = Mathf.SmoothDamp(_turn, _turnTarget, ref _turnVelocity, _turnSeconds, Mathf.Infinity, dt);
            if (Mathf.Abs(_turn - _turnTarget) < 0.005f) _turn = _turnTarget;
            float half = _sockets.Length * 0.5f;
            for (int i = 0; i < _sockets.Length; i++)
            {
                _sockets[i].SetSlide((Mathf.Repeat(i - _turn + half, _sockets.Length) - half) * _spacing);
                float lamp = i >= _loaded ? 0f : i == _selected ? _lampSelected : EyeReaderProgress.IsDone(i) ? _lampDone : _lampIdle;
                PaintAlpha(_lamps[i], lamp);
            }
        }

        /// <summary>
        /// 그 눈의 렌즈 불빛이 향할 세기를 정한다. 다가가서 보는 눈만 켜고, 가리키면 조금 더, 눈앞에 들면 가장 밝게 한다. 들어가는 중에는 끈다.
        /// index와 든 눈, 보이는 눈, _enter를 사용하며, 세기(0~1)를 반환한다.
        /// </summary>
        private float LightOf(int index)
        {
            if (_sockets[index] == _held && _phase != Phase.Open) return _enter > _enterLightOff ? 0f : 1f;
            return IsShown(index) ? _selectedLight + (IsPointed(_sockets[index]) ? _hoverLight : 0f) : 0f;
        }

        /// <summary>
        /// 판독기 앞에서 그 눈이 창 가운데에 멈춰 보이는지 알려 준다.
        /// index, _phase, 보이는 눈을 사용하며, 보이면 true를 반환한다.
        /// </summary>
        private bool IsShown(int index) => index == _selected && IsSettled && (_phase == Phase.Open || _phase == Phase.Holding || _phase == Phase.Entering);

        /// <summary>
        /// 왼쪽과 오른쪽 키(A, D, 화살표, 패드 십자 키)로 눈을 넘긴다. 다른 창이 열려 있으면 받지 않는다.
        /// 키보드와 패드 입력을 사용하며, 보이는 눈을 바꾼다.
        /// </summary>
        private void ReadSelectKeys()
        {
            if (ModalInput.Blocks(Modal.Encounter | Modal.Call)) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            int step = 0;
            if (keyboard != null && (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)) step--;
            if (keyboard != null && (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)) step++;
            if (pad != null && pad.dpad.left.wasPressedThisFrame) step--;
            if (pad != null && pad.dpad.right.wasPressedThisFrame) step++;
            if (step != 0) Turn(step);
        }

        /// <summary>
        /// 판독기 앞에서 돌아온 눈을 본 것으로 바꾸고, 눈 고르기와 물러나기 입력을 읽는다.
        /// dt, _returned, 흐름의 어두운 정도를 사용하며, _returned, _timer, 보이는 눈, _phase를 바꾼다.
        /// </summary>
        private void TickOpen(float dt)
        {
            if (_returned >= 0)
            {
                if (_flow.Fade > 0f) return;
                _timer += dt;
                if (_timer < _checkDelaySeconds) return;
                _timer = 0f;
                _returned = -1;
                return;
            }
            if (!CanOperate) return;
            ReadSelectKeys();
            if (_skipBackFrame != Time.frameCount && BackPressed()) _phase = Phase.Idle;
        }

        /// <summary>
        /// 든 눈의 바깥을 누르거나 물러나기 입력을 하면 눈을 제자리에 내려놓는다.
        /// 마우스와 키보드 입력, _choseFrame을 사용하며, _phase를 바꾼다.
        /// </summary>
        private void TickHolding()
        {
            if (_hold < 1f || _choseFrame == Time.frameCount) return;
            Mouse mouse = Mouse.current;
            // 든 눈을 눌렀으면 이미 들어가기 시작했으므로, 여기까지 온 누름은 눈 바깥이다.
            bool outside = mouse != null && mouse.leftButton.wasPressedThisFrame && !ModalInput.Blocks(Modal.Encounter | Modal.Call);
            if (!outside && !BackPressed()) return;
            _phase = Phase.Open;
            GameSound.Play(SoundCue.PanelClose);
        }

        /// <summary>
        /// 물러나기(오른쪽 클릭, Esc, 패드 오른쪽 버튼)를 이번 프레임에 눌렀는지 본다. 다른 창이 열려 있으면 받지 않는다.
        /// 마우스, 키보드, 패드 입력을 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        public static bool BackPressed()
        {
            if (ModalInput.Blocks(Modal.Encounter | Modal.Call)) return false;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (mouse != null && mouse.rightButton.wasPressedThisFrame)
                   || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonEast.wasPressedThisFrame);
        }

        /// <summary>
        /// 책상 카메라를 판독기 앞으로 옮기며 시야를 좁힌다. 명단을 보는 동안에는 옆으로 더 옮긴다.
        /// cam, _viewPoint, _focusPoint, _focus, _roster를 사용하며, 카메라의 자리와 회전, 시야각을 바꾼다.
        /// </summary>
        private void AimCamera(Camera cam)
        {
            float focus = Mathf.SmoothStep(0f, 1f, _focus);
            Transform t = cam.transform;
            // 둘러보느라 옮겨 간 거리는 다가간 뒤에도 그대로 남긴다.
            t.position += (_viewPoint.position - _flow.DeskCameraPosition) * focus;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(_focusPoint.position - _viewPoint.position, Vector3.up), focus);
            t.position += t.right * (_rosterShift * Mathf.SmoothStep(0f, 1f, _roster) * focus);
            float size = Mathf.Lerp(HalfTan(cam.fieldOfView), HalfTan(_focusFov), focus);
            cam.fieldOfView = 2f * Mathf.Atan(size) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// 시야각 절반의 탄젠트를 구한다. 화면에 담기는 크기에 비례한다.
        /// fov(도)를 사용하며, 탄젠트 값을 반환한다.
        /// </summary>
        private static float HalfTan(float fov) => Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

        /// <summary>
        /// 그림의 불투명도를 정한다.
        /// target과 alpha를 사용하며, 그 그림의 색을 바꾼다.
        /// </summary>
        private static void PaintAlpha(SpriteRenderer target, float alpha)
        {
            Color color = target.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            target.color = color;
        }
    }
}
