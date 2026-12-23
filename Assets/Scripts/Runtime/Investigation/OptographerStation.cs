using UnityEngine;
using UnityEngine.InputSystem;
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
        [SerializeField] private AnimationCurve _movement = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField, Min(1f)] private float _monitorMinAspect = 1.46f;
        private Vector3 _seatPosition;
        private Quaternion _seatRotation;
        private float _seatFov;
        private View _current;
        private View _destination;
        private View _returnView;
        private float _elapsed;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private float _startFov;
        private bool _approachLens;

        [Header("장비와 CRT 표시부")]
        [SerializeField] private RectTransform _screen;
        [SerializeField] private RectTransform _lens;
        [SerializeField] private GraphicRaycaster _lensInput;
        [SerializeField] private GameObject _zoomHint;
        [SerializeField] private GraphicRaycaster _screenInput;
        [SerializeField] private GameObject _screenPreview;

        [Header("수사 단말")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private ClueBrowser _browser;

        internal bool DesktopReady => _screenInput.enabled;

        void Awake()
        {
            _seatPosition = _lensCamera.transform.position;
            _seatRotation = _lensCamera.transform.rotation;
            _seatFov = _lensCamera.fieldOfView;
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

            Keyboard keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame && _current != View.Seat)
            {
                OptionsWindow.ConsumeEscape();
                MoveTo(_current == View.Scope ? View.Device : View.Seat);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 point = mouse.position.ReadValue();
                bool onMonitor = _screen.TryGetComponent(out CrtDisplay display)
                    ? display.TryPixel(point, out _)
                    : RectTransformUtility.RectangleContainsScreenPoint(_screen, point, _lensCamera);
                if (onMonitor)
                {
                    Communicate();
                    return;
                }
                if (_current == View.Seat && RectTransformUtility.RectangleContainsScreenPoint(_lens, point, _lensCamera))
                {
                    ChangeView();
                    return;
                }
            }
            if (keys == null || !keys.enterKey.wasPressedThisFrame) return;
            if (_current == View.Seat) ChangeView();
            else if (_desktop.AwaitingHandover) Communicate();
        }

        void LateUpdate()
        {
            bool ready = !_desktop.AwaitingHandover;
            if (_lensInput.gameObject.activeSelf != ready) _lensInput.gameObject.SetActive(ready);
            bool hint = ready && _current == View.Scope && _destination == View.Scope &&
                !DesktopReady && !_puzzle.InScope && !_puzzle.Finished;
            if (_zoomHint.activeSelf != hint) _zoomHint.SetActive(hint);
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

        /// <summary>저장된 이동 시간과 곡선으로 카메라를 이동하고 목적지에 도착하면 해당 입력을 연다.</summary>
        private void MoveView()
        {
            _elapsed += Time.unscaledDeltaTime;
            bool arrived = _elapsed >= _moveTime;
            float t = arrived ? 1f : _movement.Evaluate(_elapsed / _moveTime);
            var to = _approachLens ? LensFraming() : Framing(_destination);
            if (_approachLens) _puzzle.Scope.FollowApproach(t);
            _lensCamera.transform.SetPositionAndRotation(Vector3.Lerp(_startPosition, to.position, t),
                Quaternion.Slerp(_startRotation, to.rotation, t));
            _lensCamera.fieldOfView = Mathf.Lerp(_startFov, to.fov, t);
            if (!arrived) return;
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

        /// <summary>목적지 destination을 지정하고 이동이 끝날 때까지 장비 조작을 잠근다.</summary>
        private void MoveTo(View destination)
        {
            _approachLens = (_current == View.Seat || _current == View.Monitor) &&
                (destination == View.Device || destination == View.Scope) &&
                !_desktop.AwaitingHandover && _puzzle.CanStartReading;
            _startPosition = _lensCamera.transform.position;
            _startRotation = _lensCamera.transform.rotation;
            _startFov = _lensCamera.fieldOfView;
            _destination = destination;
            _elapsed = 0f;
            EnableControls(false);
            // 렌즈로 바로 다가갈 때도 직접 확대할 때와 같은 소리를 낸다.
            if (_approachLens) _puzzle.PlayScopeOpen();
            if (_current == destination) EnableControls(destination == View.Device || destination == View.Scope);
        }

        /// <summary>현재 구도에 따라 착석 위치와 장비 근접 위치 사이의 이동을 시작한다.</summary>
        public void ChangeView()
        {
            if (_current != _destination || _puzzle.InScope || DesktopReady) return;
            MoveTo(_current == View.Seat ? View.Device : View.Seat);
        }

        /// <summary>사진이나 창을 열 때 이전 구도를 보관하고 팀의 단말 화면과 열람 기능을 활성화한다.</summary>
        internal void UseComputer()
        {
            if (_current != View.Monitor)
            {
                _returnView = _current;
                if (_puzzle.InScope) _puzzle.Scope.ResetZoom();
                MoveTo(View.Monitor);
                return;
            }
            _screenInput.enabled = true;
            _reader.enabled = true;
            _browser.enabled = true;
        }

        /// <summary>현재 위치를 기억하고 모니터 앞으로 이동해 인계 또는 열려 있던 창을 복원한다.</summary>
        public void Communicate()
        {
            if (_current != _destination || _puzzle.InScope || DesktopReady) return;
            _returnView = _current;
            MoveTo(View.Monitor);
        }

        /// <summary>openScope가 참이면 렌즈 앞에 현재 판을 표시하고 그 외에는 이전 구도로 돌아간다.</summary>
        internal void Resume(bool openScope = false)
        {
            _screenInput.enabled = false;
            MoveTo(openScope ? View.Scope : _returnView);
        }
    }
}
