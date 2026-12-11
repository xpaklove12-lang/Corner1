using System;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>모니터 바탕 화면에서 이번 프레임의 클릭이 한 일.</summary>
    public enum DesktopClick
    {
        /// <summary>바탕 화면이 받지 않은 클릭. 열린 창 안을 눌렀거나 누르지 않았다.</summary>
        None,
        /// <summary>바탕 화면이나 창 틀이 받은 클릭. 프로그램 입력으로 쓰지 않는다.</summary>
        Consumed,
        /// <summary>아이콘을 두 번 눌러 창을 열었다.</summary>
        Opened,
        /// <summary>닫기 단추를 눌러 창을 닫았다.</summary>
        Closed,
    }

    /// <summary>바탕 화면의 프로그램 하나. 아이콘과 고름 칸, 창과 창 틀, 작업 표시줄 칸을 담는다.</summary>
    [Serializable]
    public class DesktopApp
    {
        [Tooltip("바탕화면 아이콘. 이 영역을 두 번 누르면 창이 열린다")]
        [SerializeField] private RectTransform _icon;
        [Tooltip("아이콘을 한 번 눌러 골랐을 때 아이콘 뒤에 켜지는 밝은 칸")]
        [SerializeField] private GameObject _iconSelection;
        [Tooltip("프로그램 창. 열려 있을 때만 켠다")]
        [SerializeField] private GameObject _window;
        [Tooltip("창의 제목 띠. 누르면 창이 받고 프로그램 입력으로 쓰지 않는다")]
        [SerializeField] private RectTransform _titleBar;
        [Tooltip("창의 닫기 단추")]
        [SerializeField] private RectTransform _closeButton;
        [Tooltip("닫기 단추 바탕. 마우스가 올라가면 색이 바뀐다")]
        [SerializeField] private Image _closeFill;
        [Tooltip("창이 열려 있는 동안 작업 표시줄에 보이는 칸")]
        [SerializeField] private GameObject _taskItem;

        public RectTransform Icon => _icon;
        public GameObject IconSelection => _iconSelection;
        public GameObject Window => _window;
        public RectTransform TitleBar => _titleBar;
        public RectTransform CloseButton => _closeButton;
        public Image CloseFill => _closeFill;
        public GameObject TaskItem => _taskItem;
    }

    /// <summary>
    /// 상담 기록 모니터의 바탕 화면을 맡는다. 아이콘을 두 번 누르면 그 프로그램 창이 열리고, 창의 닫기 단추로 닫는다. 창은 한 번에 하나만 열린다.
    /// 첫 프로그램이 상담 기록이고, 어느 창이 열려 있는지는 씬 안에서 이어져 모니터를 닫았다 다시 열어도 그대로다.
    /// </summary>
    public class MonitorDesktop : MonoBehaviour
    {
        private const int NONE = -1;
        // 프로그램 목록에서 상담 기록 프로그램의 자리.
        private const int RECORD_APP = 0;

        [Header("연결")]
        [Tooltip("확대 화면 안의 1배 프로그램 화면. 클릭 위치를 이 안의 좌표로 바꾼다")]
        [SerializeField] private RectTransform _zoomScreen;
        [Tooltip("프로그램 화면을 렌더 텍스처에 그리는 카메라")]
        [SerializeField] private Camera _screenCamera;

        [Header("프로그램")]
        [Tooltip("바탕 화면의 프로그램들. 첫 칸은 상담 기록이다")]
        [SerializeField] private DesktopApp[] _apps = new DesktopApp[0];
        [Tooltip("두 번 누름으로 치는 두 클릭 사이의 가장 긴 시간 (초)")]
        [SerializeField, Min(0.05f)] private float _doubleClickSeconds = 0.4f;
        [SerializeField] private Color _closeColor = new Color32(28, 28, 28, 255);
        [SerializeField] private Color _closeHoverColor = new Color32(150, 52, 52, 255);
        [Tooltip("Esc로 닫는다는 안내들. 잠근 모니터에서 써야 할 기록이 남은 동안 숨긴다")]
        [SerializeField] private GameObject[] _escHints = new GameObject[0];
        [Tooltip("씬을 시작할 때 상담 기록 창이 열려 있는지")]
        [SerializeField] private bool _startsOpen;
        [Tooltip("상담 기록만 쓰는 모니터인지. 켜면 다른 프로그램 아이콘을 숨겨 열 수 없고, 관리자 보기와 상담 호출 버튼도 없다")]
        [SerializeField] private bool _recordOnly;
        [Tooltip("상담 기록 창을 닫을 수 없게 할지. 켜면 씬을 시작할 때부터 상담 기록 창이 열려 있고 닫기 단추를 숨긴다")]
        [SerializeField] private bool _recordLocked;

        private int _openApp = NONE;
        private int _selectedIcon = NONE;
        private float _lastIconClickAt = float.NegativeInfinity;

        /// <summary>상담 기록 프로그램 창이 열려 있는지</summary>
        public bool ProgramOpen => _openApp == RECORD_APP;
        /// <summary>상담 기록만 쓰는 모니터인지</summary>
        public bool RecordOnly => _recordOnly;
        /// <summary>상담 기록 창을 닫을 수 없게 잠근 모니터인지</summary>
        public bool RecordLocked => _recordLocked;

        void Awake()
        {
            _openApp = _startsOpen || _recordLocked ? RECORD_APP : NONE;
            // 닫을 수 없는 상담 기록 창은 닫기 단추를 보이지 않는다.
            if (_recordLocked) _apps[RECORD_APP].CloseButton.gameObject.SetActive(false);
            // 상담 기록만 쓰는 모니터는 다른 프로그램 아이콘을 숨긴다.
            if (_recordOnly)
                for (int i = 0; i < _apps.Length; i++)
                    if (i != RECORD_APP) _apps[i].Icon.gameObject.SetActive(false);
        }

        /// <summary>
        /// 이번 프레임의 왼쪽 클릭을 바탕 화면과 창 틀에 먼저 준다. 창이 없으면 아이콘 고르기와 두 번 눌러 열기를, 창이 있으면 닫기 단추와 제목 띠를 다룬다.
        /// 마우스, canClose(지금 창을 닫아도 되는지), _recordLocked, 아이콘과 창 틀 영역을 사용하며, 열린 창과 고른 아이콘을 바꾸고 클릭이 한 일을 반환한다.
        /// </summary>
        public DesktopClick ReadClick(bool canClose)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return DesktopClick.None;
            if (_openApp != NONE)
            {
                DesktopApp open = _apps[_openApp];
                if (IsUnderMouse(open.CloseButton, mouse))
                {
                    if (!canClose || _recordLocked) return DesktopClick.Consumed;
                    _openApp = NONE;
                    _selectedIcon = NONE;
                    return DesktopClick.Closed;
                }
                // 상담 기록 창 안의 클릭은 프로그램 입력이고, 다른 창 안의 클릭은 받기만 한다.
                if (_openApp == RECORD_APP && !IsUnderMouse(open.TitleBar, mouse)) return DesktopClick.None;
                return DesktopClick.Consumed;
            }
            int hit = NONE;
            for (int i = 0; i < _apps.Length; i++)
                if ((!_recordOnly || i == RECORD_APP) && IsUnderMouse(_apps[i].Icon, mouse)) hit = i;
            float now = Time.unscaledTime;
            bool doubleClick = hit != NONE && hit == _selectedIcon && now - _lastIconClickAt <= _doubleClickSeconds;
            _lastIconClickAt = now;
            // 아이콘 밖을 누르면 고름을 푼다.
            _selectedIcon = hit;
            if (!doubleClick) return DesktopClick.Consumed;
            _openApp = hit;
            return DesktopClick.Opened;
        }

        /// <summary>
        /// 바탕 화면과 창을 그린다. 열린 프로그램의 창과 작업 표시줄 칸만 켜고, 아이콘 고름 칸과 닫기 단추 색을 맞춘다. Esc로 떠날 수 없는 동안은 Esc 안내를 숨긴다.
        /// hover(마우스 위를 보일지, 확대가 끝난 동안만 true), escLocked(Esc로 떠날 수 없는지)와 마우스를 사용하며, 창, 작업 표시줄 칸, 고름 칸, Esc 안내의 켜짐과 닫기 단추 색을 바꾼다.
        /// </summary>
        public void Draw(bool hover, bool escLocked)
        {
            foreach (GameObject hint in _escHints) HologramView.SetActive(hint, !escLocked);
            for (int i = 0; i < _apps.Length; i++)
            {
                DesktopApp app = _apps[i];
                bool open = i == _openApp;
                HologramView.SetActive(app.Window, open);
                HologramView.SetActive(app.TaskItem, open);
                HologramView.SetActive(app.IconSelection, _openApp == NONE && i == _selectedIcon);
                bool closeHover = hover && open && IsUnderMouse(app.CloseButton, Mouse.current);
                Color close = closeHover ? _closeHoverColor : _closeColor;
                if (app.CloseFill.color != close) app.CloseFill.color = close;
            }
        }

        /// <summary>
        /// 마우스가 프로그램 화면 위의 rect 안에 있는지 본다. 프로그램 화면은 렌더 텍스처에 그려지므로 확대 화면 안의 자리를 프로그램 화면 좌표로 바꿔 판정한다.
        /// rect, mouse, _zoomScreen, _screenCamera를 사용하며, 안에 있으면 true를 반환한다.
        /// </summary>
        public bool IsUnderMouse(RectTransform rect, Mouse mouse)
        {
            if (mouse == null) return false;
            // 확대 화면도 16:9 틀 카메라로 그려지므로 그 캔버스의 카메라로 자리를 바꾼다.
            Camera zoomCamera = _zoomScreen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoomScreen, mouse.position.ReadValue(), zoomCamera, out Vector2 local)) return false;
            Rect r = _zoomScreen.rect;
            Vector2 uv = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return false;
            Vector2 screenPoint = new Vector2(uv.x * _screenCamera.pixelWidth, uv.y * _screenCamera.pixelHeight);
            return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, _screenCamera);
        }
    }
}
