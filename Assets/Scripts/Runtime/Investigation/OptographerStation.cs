using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>앉은 자리와 장비 근접 구도 사이에서 카메라와 판독 화면을 함께 이동한다.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class OptographerStation : MonoBehaviour
    {
        [Header("책상 시점")]
        [SerializeField] private Camera _lensCamera;
        [SerializeField] private Camera _closeView;
        [SerializeField, Min(.1f)] private float _moveTime = .85f;
        [SerializeField] private GameObject _room;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _closePanel;
        [SerializeField] private CanvasGroup _input;
        [SerializeField] private GameObject _back;
        [SerializeField] private Transform _panelOrigin;
        private float _seatFactor;
        private float _focusFactor;
        private Vector3 _seatPosition;
        private Quaternion _seatRotation;
        private float _seatFov;
        private Vector2 _seatPanelPosition;
        private Vector3 _seatPanelScale;
        private float _distance;
        private bool _focused;
        private bool _moving;
        private bool _openScopeOnArrival;

        [Header("장비와 내부망 단말")]
        [SerializeField] private GameObject _terminal;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private ClueBrowser _browser;

        void Awake()
        {
            _seatFactor = ProjectionScale(_lensCamera);
            _focusFactor = ProjectionScale(_closeView);
            _seatPosition = _lensCamera.transform.position;
            _seatRotation = _lensCamera.transform.rotation;
            _seatFov = _lensCamera.fieldOfView;
            _seatPanelPosition = _panel.anchoredPosition;
            _seatPanelScale = _panel.localScale;
        }

        void Start()
        {
            EnableControls(false);
        }

        void Update()
        {
            // 컴퓨터 화면, 판독 화면, 장비 앞 가운데 어디를 들여다보는지 알려 방 소리와 음악의 크기를 맞춘다.
            InvestigationAmbience.Focus(_terminal.activeSelf, _puzzle.InScope, _focused);
            if (_terminal.activeSelf) return;
            if (_moving)
            {
                MoveView();
                return;
            }
            Keyboard kb = Keyboard.current;
            if (kb == null || _puzzle.Browsing || _puzzle.InScope) return;
            if (_focused && _desktop.AwaitingHandover && kb.enterKey.wasPressedThisFrame)
            {
                _desktop.OpenMonitor();
                return;
            }
            if (_focused ? kb.escapeKey.wasPressedThisFrame : kb.enterKey.wasPressedThisFrame) ChangeView();
        }

        /// <summary>시점 view의 화각과 장비까지의 거리로 렌즈가 차지하는 화면 배율을 반환한다.</summary>
        private float ProjectionScale(Camera view) => 1f / (Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f) *
            Vector3.Distance(view.transform.position, _panelOrigin.position));

        /// <summary>이동 시간과 두 구도 설정에 따라 카메라와 표시부를 보간하고 도착한 시점의 입력을 켠다.</summary>
        private void MoveView()
        {
            float target = _focused ? 1f : 0f;
            _distance = Mathf.MoveTowards(_distance, target, Time.unscaledDeltaTime / _moveTime);
            float t = Mathf.SmoothStep(0, 1, _distance);
            _lensCamera.transform.SetPositionAndRotation(Vector3.Lerp(_seatPosition, _closeView.transform.position, t),
                Quaternion.Slerp(_seatRotation, _closeView.transform.rotation, t));
            _lensCamera.fieldOfView = Mathf.Lerp(_seatFov, _closeView.fieldOfView, t);
            float blend = Mathf.InverseLerp(_seatFactor, _focusFactor, ProjectionScale(_lensCamera));
            _panel.anchoredPosition = Vector2.Lerp(_seatPanelPosition, _closePanel.anchoredPosition, blend);
            _panel.localScale = Vector3.Lerp(_seatPanelScale, _closePanel.localScale, blend);
            if (_distance != target) return;
            _moving = false;
            _room.SetActive(!_focused);
            EnableControls(_focused);
            if (_openScopeOnArrival)
            {
                _openScopeOnArrival = false;
                _puzzle.EnterScope();
            }
        }

        /// <summary>enabled가 참일 때만 장비의 판독, 단서 열람, 스위치 입력과 자리 복귀를 허용한다.</summary>
        private void EnableControls(bool enabled)
        {
            _input.blocksRaycasts = enabled;
            _back.SetActive(enabled);
            _puzzle.enabled = enabled;
            _reader.enabled = enabled;
            _browser.enabled = enabled;
        }

        /// <summary>현재 위치에서 반대편으로 카메라 이동을 시작하고 이동 중 조작을 잠근다.</summary>
        public void ChangeView()
        {
            if (_moving) return;
            _focused = !_focused;
            _moving = true;
            _room.SetActive(false);
            EnableControls(false);
        }

        /// <summary>컴퓨터 사용 중에는 고리 입력과 책상의 버튼을 잠그고 자료 수신과 열람은 유지한다.</summary>
        internal void UseComputer()
        {
            _input.blocksRaycasts = false;
            _puzzle.enabled = false;
            _reader.enabled = true;
            _browser.enabled = true;
            _terminal.SetActive(true);
        }

        /// <summary>착석 또는 근접 구도에서 모니터를 누르면 컴퓨터 바탕 화면으로 전환한다.</summary>
        public void Communicate()
        {
            if (!_moving && !_puzzle.InScope) _desktop.OpenMonitor();
        }

        /// <summary>현재 책상 구도를 복원한다. openScope가 참이면 근접 구도로 이동한 뒤 눈 퍼즐을 전체 화면에 연다.</summary>
        internal void Resume(bool openScope = false)
        {
            _terminal.SetActive(false);
            if (openScope && !_focused)
            {
                _openScopeOnArrival = true;
                ChangeView();
                return;
            }
            EnableControls(_focused);
            if (openScope) _puzzle.EnterScope();
        }
    }
}
