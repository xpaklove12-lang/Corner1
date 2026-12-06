using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 열쇠로 문을 연 뒤의 화면 연출을 맡는다. 문 쪽으로 다가가 먼지를 보이고, 눈이 경련하다 감기며 미로가 바뀌고,
    /// 빨간 문을 열면 시선이 심연으로 빨려 들어가고, 다음 깊이로 넘어갈 때도 같은 모습으로 빨려 들어간다.
    /// </summary>
    public class EyeMazeDoorFx : MonoBehaviour
    {
        /// <summary>문을 연 뒤 문 쪽으로 다가간 화면이 원래대로 돌아오는 시점</summary>
        public enum ZoomReturn
        {
            [InspectorName("눈이 감긴 사이")] WhileClosed,
            [InspectorName("대화 중 천천히")] DuringTalk,
            [InspectorName("대화 끝 빠르게")] AfterTalk,
            [InspectorName("대화 끝 점프컷")] CutAfterTalk
        }

        [Header("연결")]
        [SerializeField] private EyeMazeBlink _blink;
        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;

        [Header("문을 연 뒤")]
        [Tooltip("문 앞 대화가 끝난 뒤 눈이 경련하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _doorConvulseSeconds = 0.7f;
        [Tooltip("경련 중 눈꺼풀이 내려오는 최대 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _doorTwitchLid = 0.45f;
        [Tooltip("경련 중 눈꺼풀과 떨림이 1초에 바뀌는 횟수")]
        [SerializeField, Min(1f)] private float _doorTwitchRate = 14f;
        [Tooltip("경련 중 화면이 떨리는 최대 거리(UI 단위). 아래 화면 높이를 기준으로 카메라 거리로 바꾼다")]
        [SerializeField, Min(0f)] private float _doorShakePixels = 3f;
        [Tooltip("떨림 거리의 UI 단위를 재는 화면 전체 RectTransform. 이 화면은 움직이지 않는다")]
        [SerializeField] private RectTransform _doorShakeTarget;
        [Tooltip("경련 뒤 눈을 꾹 감고, 감긴 순간 벽을 새로 만들어 뜰 때 동공 파문으로 바꾸는 깜빡임 설정")]
        [SerializeField] private BlinkTurnPreset _doorChangePreset = new BlinkTurnPreset("문 연 뒤 동공 파문", 0.25f, 0.08f, 0.55f, 1f, 0f, BlinkLayerOrder.Together, false, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), BlinkChangeKind.PupilRipple);
        // 경련 소리 설정 값 추가. 문턱은 고른 약(0.1), 크기는 튄 크기에 비례해 -18dB에서 0dB로 나눔
        [Tooltip("경련 중 눈꺼풀이 한 번에 이만큼 이상 움직인 걸음에만 튀는 소리를 낸다. 0.1이면 한 판에 평균 6번, 0.05면 8번, 0이면 화면이 떨리는 열 걸음 모두 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _doorTwitchSoundMinJump = 0.1f;
        [Tooltip("눈꺼풀이 한 번에 이만큼 이상 움직이면 튀는 소리를 가장 크게(0dB) 낸다 (0~1)")]
        [SerializeField, Range(0.01f, 1f)] private float _doorTwitchSoundFullJump = 0.32f;
        [Tooltip("눈꺼풀이 거의 안 움직인 걸음의 튀는 소리 크기(dB). 움직인 크기에 비례해 이 값에서 0dB까지 고르게 커진다")]
        [SerializeField, Range(-40f, 0f)] private float _doorTwitchSoundMinDb = -18f;
        [Tooltip("경련 끝에 눈을 감는 소리가 시작해서 가장 커질 때까지의 초. 가장 큰 순간이 눈이 다 감기는 순간에 오도록 그만큼 먼저 낸다")]
        [SerializeField, Min(0f)] private float _doorSqueezeSoundPeakSeconds = 0.052f;

        [Header("문 쪽으로 다가가기")]
        [Tooltip("문 쪽으로 다가가고 경련 때 떠는, 미로와 눈을 그리는 카메라")]
        [SerializeField] private Camera _doorZoomCamera;
        [Tooltip("다가갔을 때 보이는 크기 배율. 1이면 다가가지 않는다")]
        [SerializeField, Min(1f)] private float _doorZoomScale = 1.8f;
        [Tooltip("문 쪽으로 다가가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _doorZoomInSeconds = 0.5f;
        [Tooltip("다가간 화면이 원래대로 돌아오는 시점")]
        [SerializeField] private ZoomReturn _doorZoomReturn = ZoomReturn.DuringTalk;
        [Tooltip("대화 중 천천히 돌아올 때 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _doorZoomSlowSeconds = 2f;
        [Tooltip("대화 끝에 빠르게 돌아올 때 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _doorZoomFastSeconds = 0.3f;

        [Header("심연으로 빨려 들어가기")]
        [Tooltip("시선이 동공 한가운데로 빨려 들어가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _abyssPullSeconds = 1.4f;
        [Tooltip("빨려 들어가는 동안 시선이 동공 쪽으로 늘어나는 최대 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _abyssPullStretch = 0.8f;
        [Tooltip("마지막 문이 아닌 동공 문으로 다음 깊이에 빨려 들어갈 때 끌려 들어가는 소리의 크기 배율 (0~1, 1이면 마지막 문과 같은 크기)")]
        [SerializeField, Range(0f, 1f)] private float _depthPullVolume = 1f;

        private float _doorConvulseT = -1f;
        // 경련 끝에 눈을 감기 시작한 뒤 지난 초 추가. 감는 소리를 낼 때까지만 센다
        private float _doorSqueezeSoundT = -1f;
        private int _doorTwitchStep;
        private Vector3 _doorShakeHome;
        private bool _doorBarkPending;
        private int _doorGateRing = -1;
        private int _doorGateSector = -1;
        private readonly System.Random _doorRandom = new System.Random();
        private float _doorRevealT = -1f;
        private string _doorRevealFlag;
        private MazeGate _doorRevealGate;
        private MazeGate _doorDustGate;
        private float _doorZoomOutT = -1f;
        private float _doorZoomOutSeconds;
        private float _doorZoomAmount;
        private bool _doorChangeAfterZoom;
        private Vector3 _doorZoomHome;
        private float _doorZoomHomeSize;
        private Vector3 _doorZoomFocus;
        private float _abyssPullT = -1f;
        // 다 빨려 들어가면 가운데 파편에 닿는 심연 빨려 들기인지. 거짓이면 다음 깊이로 넘어가는 빨려 들기다.
        private bool _abyssPullToCore;
        private Vector2 _abyssPullDir;
        private float _abyssStartRadius;
        private float _abyssStartAngle;

        /// <summary>문 앞 대화가 끝난 뒤 눈이 경련하는 중인지</summary>
        public bool IsConvulsing => _doorConvulseT >= 0f;
        /// <summary>시선이 동공 한가운데로 빨려 들어가는 중인지. 마지막 문을 연 뒤 심연으로 들어갈 때와 다음 깊이로 넘어갈 때 모두 참이다</summary>
        public bool IsAbyssPulling => _abyssPullT >= 0f;
        /// <summary>대화 끝에 다가간 화면이 돌아오기를 기다렸다가 경련을 시작할 차례인지</summary>
        public bool ChangeAfterZoom => _doorChangeAfterZoom;
        /// <summary>문을 연 뒤의 장면(경련과 미로 변화)이 끝나면 문이 열렸다고 알릴 차례인지</summary>
        public bool ChangePending => _doorBarkPending;
        /// <summary>방금 연 문이 있던 고리. 미로가 바뀌어도 그 문을 같은 자리에 둔다</summary>
        public int GateRing => _doorGateRing;
        /// <summary>방금 연 문이 있던 칸</summary>
        public int GateSector => _doorGateSector;

        /// <summary>문 앞 대화 뒤 문이 열렸다는 한마디를 띄울 때</summary>
        public event Action DoorOpened;
        /// <summary>문 쪽으로 다가가 먼지가 사라져 문 앞 대화를 시작할 때. 문 플래그를 넘긴다</summary>
        public event Action<string> DoorTalkReady;
        /// <summary>문을 연 뒤 미로 변화가 시작될 때</summary>
        public event Action ChangeStarted;
        /// <summary>심연으로 빨려 들어가 가장 반짝이는 파편에 닿았을 때</summary>
        public event Action CoreTouched;
        private GazeCursor Cursor => _context.Cursor;

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 문 쪽으로 다가가기, 먼지 기다리기와 돌아오기, 경련, 심연으로 빨려 들어가기를 한 프레임 진행한다.
        /// dt를 사용하며, 각 연출의 진행 상태와 카메라, 눈꺼풀, 시선을 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            // 문을 연 뒤의 경련을 진행하고, 끝나면 미로를 바꾸는 깜빡임으로 넘김
            if (_doorConvulseT >= 0f) TickConvulse(dt);
            // 경련 끝에 눈을 감는 소리를 다 감기는 순간에 맞춰 내도록 추가
            if (_doorSqueezeSoundT >= 0f) TickSqueezeSound(dt);
            // 문 쪽으로 다가가기와 먼지 기다리기, 원래대로 돌아오기를 진행
            if (_doorRevealT >= 0f || _doorZoomOutT >= 0f) TickZoom(dt);
            // 빨간 문을 연 뒤 시선이 심연으로 빨려 들어가는 장면을 진행
            if (_abyssPullT >= 0f) TickAbyssPull(dt);
        }

        /// <summary>
        /// 맞는 열쇠가 문에 닿은 순간 그 문 쪽으로 다가가기 시작한다. 다 다가가면 문이 먼지로 흩어지고, 먼지가 다 사라지면 디렉터가 문 앞 대화를 시작한다.
        /// gate(먼지가 되는 문, 없으면 null)와 gateFlag(문 플래그)를 사용하며, 문 자리 기억, 다가가기 상태, 카메라의 기준 자리와 크기를 바꾼다.
        /// </summary>
        public void BeginKeyGate(MazeGate gate, string gateFlag)
        {
            // 문을 연 뒤 미로가 바뀌어도 이 문을 같은 자리에 두도록 고리와 칸을 기억함
            _doorGateRing = gate != null ? gate.Ring : -1;
            _doorGateSector = gate != null ? gate.Sector : -1;
            _doorRevealGate = gate;
            _doorRevealFlag = gateFlag;
            _doorRevealT = 0f;
            BeginZoom(gate);
        }

        /// <summary>
        /// 문 앞 대화가 시작된 뒤 부른다. 대화 중 천천히 돌아오는 설정이면 다가간 화면을 되돌리기 시작한다.
        /// _doorZoomReturn을 사용하며, 돌아오기 상태를 바꾼다.
        /// </summary>
        public void OnDoorTalkStarted()
        {
            if (_doorZoomReturn == ZoomReturn.DuringTalk) BeginZoomOut(_doorZoomSlowSeconds);
        }

        /// <summary>
        /// 문이 열린 문 앞 대화가 끝난 뒤 부른다. 설정에 따라 다가간 화면을 돌리고, 다 돌아온 뒤나 바로 경련을 시작한다.
        /// _doorZoomReturn을 사용하며, 돌아오기 상태, _doorChangeAfterZoom, 경련 상태를 바꾼다.
        /// </summary>
        public void OnDoorTalkFinished()
        {
            // 다가간 화면이 대화 끝에 돌아오는 경우 다 돌아온 뒤에 경련을 시작함
            if (_doorZoomReturn == ZoomReturn.CutAfterTalk) EndZoom();
            else if (_doorZoomReturn == ZoomReturn.AfterTalk) BeginZoomOut(_doorZoomFastSeconds);
            if (_doorZoomOutT >= 0f) { _doorChangeAfterZoom = true; return; }
            StartChange();
        }

        /// <summary>
        /// 다가간 화면을 바로 원래 크기와 자리로 돌린다.
        /// 기억한 원래 크기와 자리를 사용하며, 카메라의 자리와 크기, _doorZoomAmount, _doorZoomOutT를 바꾼다.
        /// </summary>
        public void EndZoom()
        {
            if (_doorZoomAmount <= 0f && _doorZoomOutT < 0f) return;
            _doorZoomOutT = -1f;
            ApplyZoom(0f);
        }

        /// <summary>
        /// 문을 연 뒤의 장면을 마친다. 문이 열렸다는 한마디를 디렉터가 띄우게 하고, 다음 깜빡임까지의 시간을 처음부터 센다.
        /// 입력값은 없으며, _doorBarkPending, 깜빡임 시간과 회복 시간을 바꾼다.
        /// </summary>
        public void FinishChange()
        {
            _doorBarkPending = false;
            _blink.RestartInterval();
            // 장면이 끝나면 회복 시간 없이 바로 움직일 수 있게 함
            _blink.EndRecover();
            DoorOpened?.Invoke();
        }

        /// <summary>
        /// 문을 연 뒤의 장면과 다가가기, 빨려 들어가기를 바로 멈춘다. 경련 중이면 떨린 화면을 제자리로 돌리고, 경련 소리, 끌려 들어가는 소리, 클리어 뒤의 느린 심장 소리를 끈다.
        /// 기억한 제자리를 사용하며, 모든 문 연출 상태, 카메라의 자리와 크기, 시선의 크기와 늘이기, 경련 소리, 끌려 들어가는 소리, 느린 심장 소리를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (_doorConvulseT >= 0f) _doorZoomCamera.transform.position = _doorShakeHome;
            // 문 쪽으로 다가간 화면과 먼지 기다리기도 바로 멈추고 원래대로 돌림
            EndZoom();
            _doorRevealT = -1f;
            _doorRevealFlag = null;
            _doorRevealGate = null;
            _doorDustGate = null;
            _doorChangeAfterZoom = false;
            _doorConvulseT = -1f;
            // 처음부터 다시 할 때 아직 내지 않은 감는 소리를 내지 않고, 이미 난 경련 소리도 끄도록 추가
            _doorSqueezeSoundT = -1f;
            GameSound.Stop(SoundCue.EyeTwitch);
            GameSound.Stop(SoundCue.EyeSqueeze);
            _doorBarkPending = false;
            _blink.ClearCloseFrom();
            _abyssPullT = -1f;
            // 처음부터 다시 할 때 끌려 들어가는 소리가 남지 않게 끈다.
            GameSound.Stop(SoundCue.AbyssPull);
            // 처음부터 다시 할 때 클리어 뒤의 느린 심장 소리를 끄도록 추가
            GameSound.StopLoop(SoundLoop.MazeHeartbeatClear);
            if (Cursor == null) return;
            Cursor.Size = 1f;
            Cursor.Stretch = Vector2.zero;
        }

        /// <summary>
        /// 빨간 문을 연 뒤 시선이 심연으로 빨려 들어가는 장면을 시작한다. 지금 시선의 자리를 출발점으로 기억하고, 다 빨려 들어가면 가운데 파편에 닿게 한다.
        /// 시선의 반지름과 각도를 사용하며, _abyssPullT, 빨려 들기 종류, 출발 반지름과 각도, 끌려가는 방향, 미로 음악과 심장 소리를 바꾼다.
        /// </summary>
        public void StartAbyssPull()
        {
            _abyssPullToCore = true;
            BeginPull();
            // 끌려 들어가는 소리를 내고, 미로 음악은 끌려가는 시간 동안 잦아들게 한다.
            GameSound.Play(SoundCue.AbyssPull);
            GameSound.StopLoop(SoundLoop.MazeMusic, _abyssPullSeconds);
            // 심장 소리는 끄지 않고 느린 심장 소리로 넘기도록 바꿈
            GameSound.StopLoop(SoundLoop.MazeHeartbeat);
            GameSound.StartLoop(SoundLoop.MazeHeartbeatClear);
        }

        /// <summary>
        /// 다음 깊이로 넘어가기 전에 시선이 동공 한가운데로 빨려 들어가는 장면을 시작한다. 움직임은 심연으로 빨려 들 때와 같고, 다 빨려 들어가면 시선을 작아진 채로 둔다.
        /// 시선의 반지름과 각도, _depthPullVolume을 사용하며, _abyssPullT, 빨려 들기 종류, 출발 반지름과 각도, 끌려가는 방향을 바꾸고 끌려 들어가는 소리를 낸다.
        /// </summary>
        public void StartDepthPull()
        {
            _abyssPullToCore = false;
            BeginPull();
            // 마지막 문이 아니므로 미로 음악과 심장 소리는 그대로 두고, 끌려 들어가는 소리만 줄인 크기로 낸다.
            GameSound.Play(SoundCue.AbyssPull, _depthPullVolume);
        }

        /// <summary>
        /// 빨려 들어가기를 시작한다. 지금 시선의 자리를 출발점으로 기억하고, 동공 한가운데를 향하는 방향을 정한다.
        /// 시선의 반지름, 각도, 자리를 사용하며, _abyssPullT, 출발 반지름과 각도, 끌려가는 방향을 바꾼다.
        /// </summary>
        private void BeginPull()
        {
            _abyssPullT = 0f;
            _abyssStartRadius = Cursor.Radius;
            _abyssStartAngle = Cursor.Angle;
            // 동공 한가운데를 향하는 방향으로 시선을 늘여 끌려가는 모습을 보인다.
            Vector2 local = Cursor.transform.localPosition;
            _abyssPullDir = local.sqrMagnitude > 1e-8f ? -local.normalized : Vector2.zero;
        }

        /// <summary>
        /// 카메라의 지금 자리와 보는 크기를 기억하고, 문까지의 거리를 구해 문 쪽으로 다가가기 시작한다.
        /// gate(먼지가 되는 문)와 _doorZoomCamera를 사용하며, _doorZoomHome, _doorZoomHomeSize, _doorZoomFocus, _doorZoomAmount를 바꾼다.
        /// </summary>
        private void BeginZoom(MazeGate gate)
        {
            _doorZoomOutT = -1f;
            _doorChangeAfterZoom = false;
            _doorZoomHome = _doorZoomCamera.transform.position;
            _doorZoomHomeSize = _doorZoomCamera.orthographicSize;
            _doorZoomAmount = 0f;
            _doorZoomFocus = Vector3.zero;
            // 배율이 1이면 화면을 옮기지도 않게 함
            if (gate == null || _doorZoomScale <= 1f) return;
            Vector3 offset = gate.GetComponent<LineRenderer>().bounds.center - _doorZoomHome;
            _doorZoomFocus = new Vector3(offset.x, offset.y, 0f);
        }

        /// <summary>
        /// 카메라를 다가간 정도에 맞게 옮기고 좁게 본다. 다가갈수록 문이 원래 자리에서 화면 가운데로 옮겨 간다.
        /// amount(0이면 원래, 1이면 다 다가감), _doorZoomScale, _doorZoomFocus, 기억한 원래 자리와 크기를 사용하며, 카메라 자리와 크기, _doorZoomAmount를 바꾼다.
        /// </summary>
        private void ApplyZoom(float amount)
        {
            _doorZoomAmount = amount;
            float scale = Mathf.Lerp(1f, _doorZoomScale, amount);
            _doorZoomCamera.orthographicSize = _doorZoomHomeSize / scale;
            _doorZoomCamera.transform.position = _doorZoomHome + _doorZoomFocus * ((scale + amount - 1f) / scale);
        }

        /// <summary>
        /// 다가간 화면이 정해진 시간 동안 원래대로 돌아오기 시작한다. 이미 원래 크기면 아무것도 하지 않는다.
        /// seconds를 사용하며, _doorZoomOutT와 _doorZoomOutSeconds를 바꾼다.
        /// </summary>
        private void BeginZoomOut(float seconds)
        {
            if (_doorZoomAmount <= 0f) return;
            _doorZoomOutT = 0f;
            _doorZoomOutSeconds = seconds;
        }

        /// <summary>
        /// 문 쪽으로 다가가기, 먼지 기다리기, 원래대로 돌아오기를 한 프레임 진행한다. 먼지가 다 흩어지면 디렉터가 문 앞 대화를 시작하고, 대화 끝에 돌아오는 경우 다 돌아오면 경련을 시작한다.
        /// dt, 다가가기와 돌아오기 시간, 미로의 먼지 시간을 사용하며, _doorRevealT, _doorZoomOutT, 카메라의 자리와 크기, _doorChangeAfterZoom을 바꾼다.
        /// </summary>
        private void TickZoom(float dt)
        {
            if (_doorRevealT >= 0f)
            {
                _doorRevealT += dt;
                if (_doorZoomAmount < 1f || _doorRevealT <= _doorZoomInSeconds) ApplyZoom(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_doorRevealT / _doorZoomInSeconds)));
                if (_doorRevealGate != null && _doorRevealT >= _doorZoomInSeconds)
                {
                    _doorRevealGate.BeginDust();
                    _doorDustGate = _doorRevealGate;
                    _doorRevealGate = null;
                }
                // 먼지 시간이 지나도 날리는 알갱이가 남아 있으면 다 사라질 때까지 기다림
                bool dustLeft = _doorDustGate != null && _doorDustGate.HasDustLeft;
                if (_doorRevealT >= _doorZoomInSeconds + _context.Maze.DustSeconds && !dustLeft)
                {
                    string gateFlag = _doorRevealFlag;
                    _doorRevealFlag = null;
                    _doorDustGate = null;
                    _doorRevealT = -1f;
                    DoorTalkReady?.Invoke(gateFlag);
                }
                return;
            }
            if (_doorZoomOutT < 0f) return;
            _doorZoomOutT += dt;
            float t = Mathf.Clamp01(_doorZoomOutT / _doorZoomOutSeconds);
            ApplyZoom(1f - Mathf.SmoothStep(0f, 1f, t));
            if (t < 1f) return;
            _doorZoomOutT = -1f;
            if (!_doorChangeAfterZoom) return;
            _doorChangeAfterZoom = false;
            StartChange();
        }

        /// <summary>
        /// 문을 연 뒤의 장면을 시작한다. 눈이 경련하는 동안 카메라의 제자리를 기억하고, 끝난 뒤 문이 열렸다고 알리도록 표시한다.
        /// _doorZoomCamera를 사용하며, _doorConvulseT, _doorTwitchStep, _doorShakeHome, _doorBarkPending을 바꾸고 디렉터의 이동과 대화 칸을 멈춘다.
        /// </summary>
        private void StartChange()
        {
            ChangeStarted?.Invoke();
            _doorConvulseT = 0f;
            _doorTwitchStep = -1;
            _doorShakeHome = _doorZoomCamera.transform.position;
            _doorBarkPending = true;
        }

        /// <summary>
        /// 눈이 경련하게 한다. 정해진 빠르기로 눈꺼풀을 잘게 반쯤 감았다 뜨게 하고 화면을 조금씩 옮긴다. 경련 시간이 끝나면 화면을 제자리로 두고 미로를 바꾸는 깜빡임을 시작한다.
        /// dt와 경련 설정, 따로 둔 난수를 사용하며, _doorConvulseT, 눈꺼풀 값, 카메라의 자리, 깜빡임 단계를 바꾼다.
        /// </summary>
        private void TickConvulse(float dt)
        {
            _doorConvulseT += dt;
            int twitch = Mathf.FloorToInt(_doorConvulseT * _doorTwitchRate);
            if (twitch != _doorTwitchStep)
            {
                // 미로 생성의 무작위 순서에 끼어들지 않게 장면 전용 난수를 쓴다.
                _doorTwitchStep = twitch;
                float lastLid = _blink.Amount;
                _blink.Amount = _doorTwitchLid * (float)_doorRandom.NextDouble();
                // 문턱을 넘어 튄 걸음마다, 튄 크기에 비례해 가장 작은 크기에서 0dB까지 dB로 고르게 키운 세기로 튀는 소리를 내도록 바꿈
                // 경련 시간이 끝나는 프레임에 생긴 걸음은 화면이 흔들리지 않으므로 소리를 내지 않도록 바꿈
                float jump = Mathf.Abs(_blink.Amount - lastLid);
                if (jump >= _doorTwitchSoundMinJump && _doorConvulseT < _doorConvulseSeconds)
                {
                    float db = Mathf.Lerp(_doorTwitchSoundMinDb, 0f, jump / _doorTwitchSoundFullJump);
                    GameSound.Play(SoundCue.EyeTwitch, Mathf.Pow(10f, db / 20f));
                }
                float angle = (float)_doorRandom.NextDouble() * Mathf.PI * 2f;
                Vector2 shake = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_doorShakePixels * (float)_doorRandom.NextDouble());
                // 화면이 한쪽으로 밀려 보이도록 카메라는 반대로 옮긴다.
                float unit = _doorZoomCamera.orthographicSize * 2f / _doorShakeTarget.rect.height;
                _doorZoomCamera.transform.position = _doorShakeHome - new Vector3(Mathf.Round(shake.x), Mathf.Round(shake.y), 0f) * unit;
            }
            if (_doorConvulseT < _doorConvulseSeconds) return;
            _doorConvulseT = -1f;
            _doorZoomCamera.transform.position = _doorShakeHome;
            // 경련이 끝난 눈을 지금 눈꺼풀 높이에서 꾹 감아, 감긴 순간 벽을 새로 만든다.
            _blink.BeginFromCurrentLid(_doorChangePreset);
            // 감는 소리를 낼 때를 재기 시작하도록 추가
            _doorSqueezeSoundT = 0f;
        }

        // 경련 끝에 감는 소리를 내는 메서드 추가
        /// <summary>
        /// 경련이 끝나 눈을 감기 시작한 뒤 지난 시간을 세어, 감는 소리의 가장 큰 순간이 눈이 다 감기는 순간에 오도록 소리를 낸다.
        /// dt, _doorChangePreset의 감기 시간, _doorSqueezeSoundPeakSeconds를 사용하며, _doorSqueezeSoundT를 바꾼다.
        /// </summary>
        private void TickSqueezeSound(float dt)
        {
            // 디렉터가 같은 프레임에 깜빡임을 dt만큼 진행하므로 먼저 더해 깜빡임 경과 시간과 맞춘다.
            _doorSqueezeSoundT += dt;
            if (_doorSqueezeSoundT < _doorChangePreset.CloseSeconds - _doorSqueezeSoundPeakSeconds) return;
            _doorSqueezeSoundT = -1f;
            GameSound.Play(SoundCue.EyeSqueeze);
        }

        /// <summary>
        /// 시선을 동공 한가운데로 곧게 끌어당긴다. 끌려가는 쪽으로 늘어나며 점점 작아지고, 처음엔 느리고 점점 빨라지며, 다 빨려 들어가면 디렉터가 가운데 파편에 닿은 것으로 처리한다.
        /// 다음 깊이로 넘어가는 빨려 들기는 다 빨려 들어가면 시선을 작아진 채로 두고 파고들기 장면에 넘긴다.
        /// dt와 _abyssPullSeconds, _abyssPullStretch, 출발 반지름과 각도, 끌려가는 방향, 빨려 들기 종류를 사용하며, _abyssPullT와 시선의 반지름, 각도, 늘이기, 크기를 바꾼다.
        /// </summary>
        private void TickAbyssPull(float dt)
        {
            _abyssPullT += dt;
            float t = Mathf.Clamp01(_abyssPullT / _abyssPullSeconds);
            // 가속은 약하게 두어 처음엔 천천히 끌리다 빨라지게 한다.
            float pull = 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
            Cursor.Radius = Mathf.Lerp(_abyssStartRadius, 0f, pull);
            Cursor.Angle = _abyssStartAngle;
            Cursor.Stretch = _abyssPullDir * (_abyssPullStretch * Mathf.Sin(t * Mathf.PI * 0.5f));
            Cursor.Size = 1f - pull;
            if (t < 1f) return;
            _abyssPullT = -1f;
            Cursor.Stretch = Vector2.zero;
            // 다음 깊이로 넘어갈 때는 크기를 되돌리지 않아, 파고들기가 시선을 바깥 문 앞으로 옮길 때까지 가운데에서 다시 보이지 않게 한다.
            if (!_abyssPullToCore) return;
            Cursor.Size = 1f;
            CoreTouched?.Invoke();
        }
    }
}
