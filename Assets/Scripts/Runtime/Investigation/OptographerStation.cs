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
            if (OptionsWindow.BlocksInput) return;
            if (_terminal.activeSelf) return;
            if (_moving)
            {
                MoveView();
                return;
            }
            if (_focused && _puzzle.InScope)
            {
                ZoomLens();
                return;
            }
            Keyboard kb = Keyboard.current;
            if (kb == null || _puzzle.Browsing) return;
            if (_focused && _desktop.AwaitingHandover && kb.enterKey.wasPressedThisFrame)
            {
                _desktop.OpenMonitor();
                return;
            }
            if (_focused ? kb.escapeKey.wasPressedThisFrame : kb.enterKey.wasPressedThisFrame)
            {
                if (_focused) OptionsWindow.ConsumeEscape();
                ChangeView();
            }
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
        }

        /// <summary>렌즈 중심과 근접 기준의 배율로 카메라 화각과 조작부 위치를 맞추고 이동 중 다른 버튼을 잠근다.</summary>
        private void ZoomLens()
        {
            var (scale, t) = _puzzle.Scope.Advance(_panel, _closePanel);
            RectTransform video = (RectTransform)_panel.parent;
            RectTransform board = (RectTransform)_puzzle.transform;
            Vector2 center = _panel.InverseTransformPoint(board.TransformPoint(board.rect.center));
            Vector2 focus = _closePanel.anchoredPosition + Vector2.Scale(center, _closePanel.localScale);
            Vector2 offset = focus * (scale * t);
            _panel.localScale = _closePanel.localScale * scale;
            _panel.anchoredPosition = _closePanel.anchoredPosition * scale - offset;

            // 같은 투영 중심을 써야 기존 영상의 금속 테두리와 고리가 함께 움직인다.
            float halfAngle = _closeView.fieldOfView * Mathf.Deg2Rad * .5f;
            _lensCamera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfAngle) / scale) * Mathf.Rad2Deg;
            _lensCamera.ResetProjectionMatrix();
            if (t > 0f)
            {
                Matrix4x4 projection = _lensCamera.projectionMatrix;
                projection.m02 += 2f * offset.x / video.rect.width;
                projection.m12 += 2f * offset.y / video.rect.height;
                _lensCamera.projectionMatrix = projection;
            }
            _back.SetActive(!_puzzle.InScope);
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
            if (_moving || _puzzle.InScope) return;
            _focused = !_focused;
            _moving = true;
            _room.SetActive(false);
            EnableControls(false);
        }

        /// <summary>컴퓨터 사용 중에는 고리 입력과 책상의 버튼을 잠그고 자료 수신과 열람은 유지한다.</summary>
        internal void UseComputer()
        {
            if (_puzzle.InScope)
            {
                _puzzle.Scope.ResetZoom();
                ZoomLens();
            }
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

        /// <summary>현재 책상 구도를 복원한다. openScope가 참이면 현재 판이 보이는 장비 구도로 이동한다.</summary>
        internal void Resume(bool openScope = false)
        {
            _terminal.SetActive(false);
            if (openScope && !_focused)
            {
                ChangeView();
                return;
            }
            EnableControls(_focused);
        }
    }
}
