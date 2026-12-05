using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 창 크기와 비율이 어떻든 카메라가 창 가운데 16:9 칸에만 그리게 한다. 칸 밖은 화면 전체를 지우는 카메라의 검은색이 남는다.
    /// 화면 UI를 그리는 UI 카메라도 같은 칸을 쓰게 하고, 다른 코드가 마우스 자리를 칸 기준으로 잴 수 있게 칸의 화면 픽셀 영역을 알려 준다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-1000)]
    public class CameraAspectFit : MonoBehaviour
    {
        // UI 기준 해상도 1920×1080과 묶인 비율이라 Inspector에서 바꾸지 않는다.
        private const float DESIGN_ASPECT = 16f / 9f;

        [Header("연결")]
        [Tooltip("화면 UI 캔버스들을 그리는 UI 카메라. 메인 카메라 스택에 넣고 월드와 떨어진 자리에 둔다")]
        [SerializeField] private Camera _uiCamera;

        private Camera _cam;

        /// <summary>화면 UI 캔버스들이 쓸 UI 카메라. 맞춤 컴포넌트가 없으면 null</summary>
        public static Camera UiCamera { get; private set; }

        /// <summary>게임을 그리는 16:9 칸의 화면 픽셀 영역</summary>
        public static Rect FramePixels { get; private set; }

        void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        void OnEnable()
        {
            // 껐다 켜도 화면 UI 캔버스가 UI 카메라를 다시 찾도록 켜질 때마다 알린다.
            UiCamera = _uiCamera;
            Fit();
        }

        void OnDisable()
        {
            Rect full = new Rect(0f, 0f, 1f, 1f);
            _cam.rect = full;
            _uiCamera.rect = full;
            if (UiCamera != _uiCamera) return;
            UiCamera = null;
            // 틀이 없어지면 칸 판정이 모든 자리를 받도록 비운다.
            FramePixels = Rect.zero;
        }

        void Update()
        {
            Fit();
        }

        /// <summary>
        /// 화면 좌표를 16:9 칸 안의 0~1 자리로 바꾼다. 칸 밖이면 0보다 작거나 1보다 크다.
        /// screen(화면 픽셀 좌표)과 FramePixels를 사용하며, 칸 기준 자리를 반환한다.
        /// </summary>
        public static Vector2 ScreenToFrame01(Vector2 screen)
        {
            Rect r = FramePixels;
            return new Vector2((screen.x - r.x) / Mathf.Max(1f, r.width), (screen.y - r.y) / Mathf.Max(1f, r.height));
        }

        /// <summary>
        /// 화면 좌표가 16:9 칸 안인지 확인한다. 검은 띠를 누른 입력을 거를 때 쓴다.
        /// screen(화면 픽셀 좌표)과 FramePixels를 사용하며, 칸 안이거나 맞춤 컴포넌트가 없는 씬이면 true를 반환한다.
        /// </summary>
        public static bool InFrame(Vector2 screen)
        {
            Rect r = FramePixels;
            return r.width <= 0f || r.Contains(screen);
        }

        /// <summary>
        /// 지금 창 크기로 16:9 칸을 계산해 메인 카메라와 UI 카메라가 그 칸에만 그리게 한다.
        /// Screen 크기와 DESIGN_ASPECT를 사용하며, 두 카메라의 rect와 FramePixels를 바꾼다.
        /// </summary>
        private void Fit()
        {
            float screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            Rect frame = screenAspect > DESIGN_ASPECT
                ? new Rect((1f - DESIGN_ASPECT / screenAspect) * 0.5f, 0f, DESIGN_ASPECT / screenAspect, 1f)
                : new Rect(0f, (1f - screenAspect / DESIGN_ASPECT) * 0.5f, 1f, screenAspect / DESIGN_ASPECT);
            FramePixels = new Rect(frame.x * Screen.width, frame.y * Screen.height, frame.width * Screen.width, frame.height * Screen.height);
            // 낮은 해상도 텍스처에 그릴 때는 텍스처 전체를 쓰고, 그 텍스처를 보여 주는 쪽이 비율을 맡는다.
            Rect camRect = _cam.targetTexture == null ? frame : new Rect(0f, 0f, 1f, 1f);
            if (_cam.rect != camRect) _cam.rect = camRect;
            if (_uiCamera.rect != frame) _uiCamera.rect = frame;
        }
    }
}
