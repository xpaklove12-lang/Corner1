using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>착석 카메라 한 대로 실제 수사실의 장비와 단말을 오가며 팀 수사 화면의 입력을 전환한다.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class OptographerStation : MonoBehaviour
    {
        private enum View { Seat, Device, Monitor, Scope }

        [Header("수사실 카메라")]
        [SerializeField] private Camera _lensCamera;
        [SerializeField] private Transform _devicePoint;
        [SerializeField, Range(5f, 100f)] private float _deviceFov;
        [SerializeField] private Transform _monitorPoint;
        [SerializeField, Range(5f, 100f)] private float _monitorFov;
        [SerializeField] private Transform _scopePoint;
        [SerializeField, Range(5f, 100f)] private float _scopeFov;
        [SerializeField, Min(.1f)] private float _moveTime = .85f;
        [Tooltip("컴퓨터에서 같은 눈의 다음 사진을 가지러 올 때 조리개가 열리는 시간(초). 처음 다가갈 때보다 짧게 둔다")]
        [SerializeField, Min(.1f)] private float _returnSeconds = .5f;
        [SerializeField] private AnimationCurve _movement = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField, Min(1f)] private float _monitorMinAspect = 1.46f;
        private Vector3 _seatPosition;
        private Quaternion _seatRotation;
        private float _seatFov;
        private View _current;
        private View _destination;
        private float _elapsed;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private float _startFov;
        private bool _approachLens;
        private bool _quickReturn;
        private bool _approachEmpty;

        [Header("장비와 CRT 표시부")]
        [SerializeField] private RectTransform _screen;
        [SerializeField] private RectTransform _lens;
        [SerializeField] private GraphicRaycaster _lensInput;
        [SerializeField] private GameObject _zoomHint;
        [SerializeField] private GraphicRaycaster _screenInput;
        [SerializeField] private GameObject _screenPreview;
        [SerializeField] private OptographerAperture _aperture = new OptographerAperture();
        [SerializeField] private OptographerFans _fans = new OptographerFans();
        [SerializeField] private LensNotice _notice;
        [SerializeField] private IrisDigits _digits = new IrisDigits();

        [Header("책상 조작 안내")]
        [SerializeField] private DeskHighlightSettings _highlights;
        [SerializeField, Tooltip("첫 부품은 근접 시에 표시할 렌즈입니다.")] private MeshFilter[] _deviceParts;
        [SerializeField] private CrtPointer _pointer;
        [SerializeField] private DeskHint _lensHint;
        [SerializeField] private DeskHint _monitorHint;
        [SerializeField] private LocalizedString _approach;
        [SerializeField] private LocalizedString _inspect;
        [SerializeField] private LocalizedString _result;
        [SerializeField] private LocalizedString _connect;
        private CrtDisplay _glass;
        [System.NonSerialized] private MeshFilter[] _monitorParts;
        private readonly DeskProjection _projection = new();

        [Header("수사 단말")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private ClueBrowser _browser;

        internal bool DesktopReady => _screenInput.enabled;
        // 자리에 가만히 앉아 책상을 보고 있는지 알려 주는 프로퍼티 추가
        internal bool AtSeat => _current == View.Seat && _destination == View.Seat;
        // 렌즈로 다가가기 시작한 때부터 판독과 기억 장면이 끝날 때까지인지 알려 주는 프로퍼티 추가
        internal bool Reading => _puzzle.Busy || (_approachLens && _current != _destination);

        void Awake()
        {
            _seatPosition = _lensCamera.transform.position;
            _seatRotation = _lensCamera.transform.rotation;
            _seatFov = _lensCamera.fieldOfView;
            _aperture.Bind(_lensInput.transform);
        }

        void Start()
        {
            _screenPreview.SetActive(false);
            _desktop.AttachScreen(_screen);
            EnableControls(false);
        }

        void Update()
        {
            // 카메라가 향하는 곳이 컴퓨터 화면, 확대한 렌즈, 장비 앞 가운데 어디인지 알려 방 소리와 음악의 크기를 맞춘다.
            InvestigationAmbience.Focus(_destination == View.Monitor, _puzzle.InScope, _destination == View.Device || _destination == View.Scope);
            if (OptionsWindow.BlocksInput) return;
            _fans.Advance(_destination == View.Device || _destination == View.Scope, Time.unscaledDeltaTime);
            if (_current != _destination)
            {
                MoveView();
                return;
            }
            if (_current == View.Monitor)
            {
                float fov = Framing(View.Monitor).fov;
                if (!Mathf.Approximately(_lensCamera.fieldOfView, fov)) _lensCamera.fieldOfView = fov;
                return;
            }
            if (_puzzle.InScope)
            {
                ZoomLens();
                return;
            }
            if (_puzzle.Browsing) return;

            if (GameInputManager.EscapePressed && _current != View.Seat)
            {
                OptionsWindow.ConsumeEscape();
                MoveTo(_current == View.Scope ? View.Device : View.Seat);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 point = _projection.SourcePixel(_lensCamera, mouse.position.ReadValue());
                if (MonitorHit(point))
                {
                    Communicate();
                    return;
                }
                if (_current == View.Seat && LensHit(point, false))
                {
                    ChangeView();
                    return;
                }
            }
            if (_current != View.Seat && !_desktop.AwaitingHandover) return;
            if (!GameInputManager.TryConsumeConfirm()) return;
            if (_current == View.Seat) ChangeView();
            else Communicate();
        }

        /// <summary>단말의 실제 유리와 같은 메시를 투영하고 point가 유리 또는 외장 위인지 반환한다.</summary>
        private bool MonitorHit(Vector2 point)
        {
            if (!_glass) _glass = _screen.GetComponent<CrtDisplay>();
            _monitorParts ??= new[] { _glass.Monitor };
            return _monitorHint.Hit(_lensCamera, point, _monitorParts) || _glass.TryPixel(point, out _);
        }

        /// <summary>close에 따라 장비 또는 렌즈를 판정하고 메시 연결이 없을 때는 기존 렌즈 영역의 적중 여부를 반환한다.</summary>
        private bool LensHit(Vector2 point, bool close)
        {
            if (_deviceParts == null || _deviceParts.Length == 0 || !_deviceParts[0])
                return RectTransformUtility.RectangleContainsScreenPoint(_lens, point, _lensCamera);
            return _lensHint.Hit(_lensCamera, point, _deviceParts, close);
        }

        void LateUpdate()
        {
            bool ready = !_desktop.AwaitingHandover;
            if (_lensInput.gameObject.activeSelf != ready) _lensInput.gameObject.SetActive(ready);
            bool hint = ready && _current == View.Scope && _destination == View.Scope &&
                !DesktopReady && !_puzzle.InScope && !_puzzle.Finished;
            if (_zoomHint.activeSelf != hint) _zoomHint.SetActive(hint);
            UpdateHints(ready);
        }

        void OnDestroy()
        {
            _digits.Release();
            _projection.Release();
        }

        void OnDisable()
        {
            _fans.Silence();
            if (_pointer) _pointer.OverDeskTarget = false;
            if (_lensHint) _lensHint.Hide();
            if (_monitorHint) _monitorHint.Hide();
        }

        /// <summary>책상에서 벗어나거나 입력을 잠글 때 두 안내와 손 모양 커서를 해제한다.</summary>
        private void HideHints()
        {
            _pointer.OverDeskTarget = false;
            _lensHint.Hide();
            _monitorHint.Hide();
        }

        /// <summary>인계 완료 여부 ready와 시점, 마우스 위치, Alt 입력에 따라 현재 조작할 수 있는 표면만 표시한다.</summary>
        private void UpdateHints(bool ready)
        {
            if (_current != _destination || _current == View.Monitor || _puzzle.InScope || _puzzle.Browsing ||
                OptionsWindow.BlocksInput || !Application.isFocused)
            {
                HideHints();
                return;
            }

            bool seat = _current == View.Seat;
            bool lens = seat || (ready && _lensInput.isActiveAndEnabled &&
                (_reader.Reading || (!_puzzle.Finished && _puzzle.CanStartReading)));
            bool all = Keyboard.current != null && Keyboard.current.altKey.isPressed;
            Mouse mouse = Mouse.current;
            Vector2 point = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool inside = mouse != null && _lensCamera.pixelRect.Contains(point);
            point = _projection.SourcePixel(_lensCamera, point);
            bool monitorHover = MonitorHit(point) && inside;
            bool lensHover = lens && LensHit(point, !seat) && inside && !monitorHover;
            _pointer.OverDeskTarget = monitorHover || lensHover;

            _highlights.ApplyStyle(_monitorHint, monitorHover);
            _monitorHint.Show(all || monitorHover ? _connect : null, "수사 단말기 · 사용하기", _projection);
            if (!lens)
            {
                _lensHint.Hide();
                return;
            }
            LocalizedString action = seat ? _approach : _reader.Reading ? _result : _inspect;
            string fallback = seat ? "옵토그래퍼 · 다가가기" : _reader.Reading ? "판독 결과 · 열기" : "렌즈 · 들여다보기";
            _highlights.ApplyStyle(_lensHint, lensHover);
            _lensHint.Show(all || lensHover ? action : null, fallback, _projection);
        }

        /// <summary>목표 구도 view의 저장된 카메라 위치와 회전, 화면비를 반영한 화각을 반환한다.</summary>
        private (Vector3 position, Quaternion rotation, float fov) Framing(View view)
        {
            if (view == View.Scope) return (_scopePoint.position, _scopePoint.rotation, _scopeFov);
            if (view == View.Device) return (_devicePoint.position, _devicePoint.rotation, _deviceFov);
            if (view == View.Monitor)
            {
                float height = Mathf.Max(1f, _monitorMinAspect / _lensCamera.aspect);
                float half = _monitorFov * Mathf.Deg2Rad * .5f;
                float fov = 2f * Mathf.Atan(Mathf.Tan(half) * height) * Mathf.Rad2Deg;
                return (_monitorPoint.position, _monitorPoint.rotation, fov);
            }
            return (_seatPosition, _seatRotation, _seatFov);
        }

        /// <summary>저장된 이동 시간과 곡선으로 카메라를 이동하고 장비에 다가갈 때는 조리개까지 열린 뒤 입력을 허용한다. 판독할 망막 데이터가 없으면 조리개에 맞춰 렌즈 안의 글과 불을 밝히고 다 열리면 안내음을 낸다. 처음 보는 눈이면 조리개가 열린 뒤 눈이 숫자로 바뀌었다가 퍼즐이 되는 연출까지 마친다.</summary>
        private void MoveView()
        {
            _elapsed += Time.unscaledDeltaTime;
            bool arrived = _elapsed >= _moveTime;
            float t = arrived ? 1f : _movement.Evaluate(_elapsed / _moveTime);
            var to = _approachLens ? LensFraming() : Framing(_destination);
            if (_approachLens)
            {
#if UNITY_EDITOR
                if (_digits.Playing && GameInputManager.TryConsumeConfirm())
                {
                    _digits.Finish();
                    _puzzle.MarkRead();
                }
#endif
                _puzzle.Scope.FollowApproach(t);
                arrived &= _quickReturn
                    ? _aperture.Open(_elapsed, _moveTime, _returnSeconds)
                    : _aperture.Open(_elapsed, _moveTime);
                if (arrived && _digits.Playing)
                {
                    arrived = _digits.Advance(Time.unscaledDeltaTime);
                    if (arrived) _puzzle.MarkRead();
                }
            }
            else if (_approachEmpty)
            {
                arrived &= _aperture.Open(_elapsed, _moveTime);
                _notice.Light(_aperture.Progress, _aperture.Opening);
            }
            else if (_destination == View.Monitor || _destination == View.Seat)
            {
                _aperture.Close(t);
                _notice.Fade(_aperture.Opening);
            }
            _lensCamera.transform.SetPositionAndRotation(Vector3.Lerp(_startPosition, to.position, t),
                Quaternion.Slerp(_startRotation, to.rotation, t));
            _lensCamera.fieldOfView = Mathf.Lerp(_startFov, to.fov, t);
            if (!arrived) return;
            // 조리개가 다 열려 안내 글이 드러난 순간에 안내음을 낸다.
            if (_approachEmpty) GameSound.Play(SoundCue.LensEmpty);
            _current = _destination;
            if (_current == View.Monitor) _desktop.OpenMonitor();
            else EnableControls(_current != View.Seat);
        }

        /// <summary>실제 렌즈의 크기와 화면 점유율로 판독 위치, 회전과 화각을 계산해 반환한다.</summary>
        private (Vector3 position, Quaternion rotation, float fov) LensFraming()
        {
            float fill = _puzzle.Scope.LensFill;
            Vector3 center = _lens.TransformPoint(_lens.rect.center);
            float radius = _lens.TransformVector(Vector3.up * _lens.rect.height * .5f).magnitude;
            float distance = radius / (Mathf.Min(1f, _lensCamera.aspect) * fill * Mathf.Tan(_scopeFov * Mathf.Deg2Rad * .5f));
            return (center - _lens.forward * distance, _lens.rotation, _scopeFov);
        }

        /// <summary>현재 장비 구도와 판독 구도 사이에서 확대 진행률에 맞춰 카메라와 고리 입력을 갱신한다.</summary>
        private void ZoomLens()
        {
            var from = Framing(_current);
            var to = LensFraming();
            float t = _puzzle.Scope.Advance();
            _lensCamera.transform.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, t),
                Quaternion.Slerp(from.rotation, to.rotation, t));
            _lensCamera.fieldOfView = Mathf.Lerp(from.fov, to.fov, t);
            _lensInput.enabled = !_puzzle.Scope.IsZooming;
        }

        /// <summary>enabled에 따라 장비의 판독과 기록 열람, 월드 렌즈 입력을 허용하거나 잠근다.</summary>
        private void EnableControls(bool enabled)
        {
            _lensInput.enabled = enabled;
            _puzzle.enabled = enabled;
            _reader.enabled = enabled;
            _browser.enabled = enabled;
        }

        /// <summary>목적지 destination을 지정하고 이동이 끝날 때까지 장비 조작을 잠근다. 장비로 다가갈 때는 망막 데이터가 있는지에 따라 판독이나 렌즈 안 안내를 준비하고, 물러날 때는 조리개가 닫히는 소리를 낸다.</summary>
        private void MoveTo(View destination)
        {
            _approachLens = (_current == View.Seat || _current == View.Monitor) &&
                (destination == View.Device || destination == View.Scope) &&
                !_desktop.AwaitingHandover && _puzzle.CanStartReading;
            _quickReturn = _approachLens && _current == View.Monitor && destination == View.Scope &&
                _reader.PhotoCount > 0 && _reader.PhotoCount < _reader.Day.PhotoTotal;
            _approachEmpty = _current == View.Seat && destination == View.Device && _desktop.AwaitingHandover;
            _startPosition = _lensCamera.transform.position;
            _startRotation = _lensCamera.transform.rotation;
            _startFov = _lensCamera.fieldOfView;
            _destination = destination;
            _elapsed = 0f;
            // 컴퓨터 앞에서는 판독이 멈추므로 막 받은 사진을 먼저 사진 창으로 넘긴다.
            if (destination == View.Monitor) _puzzle.PassToComputer();
            EnableControls(false);
            // 연출 도중에 자리를 옮기면 남은 연출을 거두고, 다시 들어갈 때 처음부터 보여 준다.
            _digits.Finish();
            if (_approachLens)
            {
                _puzzle.PrepareReading();
                if (!_puzzle.EyeRead) _digits.Prepare();
                _aperture.Open(0f, _moveTime);
                _puzzle.PlayScopeOpen(SoundCue.ScopeOpen);
            }
            else if (_approachEmpty)
            {
                _notice.Prepare();
                _aperture.Open(0f, _moveTime);
                GameSound.Play(SoundCue.ScopeOpen);
            }
            else if ((destination == View.Seat || destination == View.Monitor) && _aperture.Opening > 0f)
            {
                // 열려 있던 조리개가 닫힐 때만 닫히는 소리를 낸다.
                GameSound.Play(SoundCue.ScopeClose);
            }
            if (_current == destination) EnableControls(destination == View.Device || destination == View.Scope);
        }

        /// <summary>현재 구도에 따라 착석 위치와 장비 근접 위치 사이의 이동을 시작한다.</summary>
        public void ChangeView()
        {
            if (_current != _destination || _puzzle.InScope || DesktopReady) return;
            MoveTo(_current == View.Seat ? View.Device : View.Seat);
        }

        /// <summary>사진이나 창을 열 때 모니터로 이동하고 도착하면 단말 입력과 기록 열람을 활성화한다.</summary>
        internal void UseComputer()
        {
            if (_current != View.Monitor)
            {
                if (_puzzle.InScope) _puzzle.Scope.ResetZoom();
                MoveTo(View.Monitor);
                return;
            }
            _screenInput.enabled = true;
            _reader.enabled = true;
            _browser.enabled = true;
        }

        /// <summary>카메라가 멈춰 있고 렌즈와 단말이 닫혀 있으면 모니터 앞으로 이동한다.</summary>
        public void Communicate()
        {
            if (_current != _destination || _puzzle.InScope || DesktopReady) return;
            MoveTo(View.Monitor);
        }

        /// <summary>단말 입력을 끄고 openScope가 참이면 판독 렌즈로, 거짓이면 책상 전경으로 이동한다.</summary>
        internal void Resume(bool openScope = false)
        {
            _screenInput.enabled = false;
            MoveTo(openScope ? View.Scope : View.Seat);
        }
    }
}
