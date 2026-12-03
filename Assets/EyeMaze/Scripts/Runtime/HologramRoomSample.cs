using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>
    /// 홀로그램 창 뒤의 방을 화면 크기 사본으로 한 번 더 그리고, 그 사본으로 흐린 방 밝기 지도를 만든다.
    /// 광학 판 셰이더가 두 장과 캔버스 자리 변환 값을 전역으로 읽어 유리와 칸의 비침을 계산한다.
    /// </summary>
    public class HologramRoomSample : MonoBehaviour
    {
        private const int AVERAGE_PASS = 0;
        private const int BLUR_X_PASS = 1;
        private const int BLUR_Y_PASS = 2;

        private static readonly int _roomId = Shader.PropertyToID("_HoloRoomTex");
        private static readonly int _ambientId = Shader.PropertyToID("_HoloRoomA");
        private static readonly int _canvasToUvId = Shader.PropertyToID("_HoloCanvasToUV");
        private static readonly int _sigmaId = Shader.PropertyToID("_BlurSigma");

        [Header("연결")]
        // 방을 그리는 카메라. 비워 두면 MainCamera 태그 카메라를 쓴다.
        [SerializeField] private Camera _roomCamera;
        // 이 묶음이 보이지 않으면 방 사본을 만들지 않는다.
        [SerializeField] private CanvasGroup _visibleGroup;
        // 작은 창 묶음. 맺히거나 흩어지는 동안에도 투명도가 0보다 크다.
        [SerializeField] private CanvasGroup _smallGroup;
        // 큰 창. 접기가 끝날 때까지 켜져 있다.
        [SerializeField] private GameObject _bigWindow;
        [SerializeField] private Shader _blurShader;

        [Header("흐림")]
        // 흐린 방의 표준편차. 캔버스 기준 해상도(1920×1080)의 px로 센다.
        [SerializeField, Min(0f)] private float _blurRadius = 4.2f;

        [Header("상태")]
        private readonly UniversalRenderPipeline.SingleCameraRequest _request = new UniversalRenderPipeline.SingleCameraRequest();
        private Canvas _canvas;
        private Material _blurMaterial;
        private RenderTexture _room;
        private RenderTexture _ambient;

        void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _blurMaterial = new Material(_blurShader);
        }

        void OnDestroy()
        {
            Destroy(_blurMaterial);
            ReleaseTargets();
        }

        void LateUpdate()
        {
            // 홀로그램이 보이지 않거나 두 창이 다 사라졌으면 방을 다시 그리지 않는다.
            if (_visibleGroup.alpha <= 0f) return;
            if (_smallGroup.alpha <= 0f && !_bigWindow.activeSelf) return;
            Camera roomCamera = _roomCamera != null ? _roomCamera : Camera.main;
            if (roomCamera == null) return;

            PrepareTargets(roomCamera.pixelWidth, roomCamera.pixelHeight);
            _request.destination = _room;
            if (!RenderPipeline.SupportsRenderRequest(roomCamera, _request)) return;
            // 대상 텍스처로 그리는 요청에는 화면 UI가 들어가지 않아 방만 남는다.
            RenderPipeline.SubmitRenderRequest(roomCamera, _request);
            // 화면 UI 정점은 최상위 캔버스 기준 자리라서, 하위 캔버스인 이 캔버스 대신 최상위 캔버스 크기를 쓴다.
            Rect canvasRect = ((RectTransform)_canvas.rootCanvas.transform).rect;
            BuildAmbient(canvasRect.height);
            PublishCanvasSpace(canvasRect);
        }

        /// <summary>
        /// 방 사본과 흐린 방 밝기 지도를 화면 크기로 준비하고 전역 텍스처로 건다.
        /// width, height(카메라 화면 px)를 사용하며, 크기가 바뀌었을 때만 _room과 _ambient를 새로 만든다.
        /// </summary>
        private void PrepareTargets(int width, int height)
        {
            if (_room != null && _room.width == width && _room.height == height) return;

            ReleaseTargets();
            _room = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "HologramRoom" };
            _ambient = new RenderTexture(width, height, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = "HologramRoomAmbient" };
            _room.Create();
            _ambient.Create();
            Shader.SetGlobalTexture(_roomId, _room);
            Shader.SetGlobalTexture(_ambientId, _ambient);
        }

        /// <summary>
        /// 방 사본의 sRGB 세 채널 평균을 구해 가로, 세로로 가우스 흐림한다.
        /// _room, _blurRadius, canvasHeight(최상위 캔버스 높이)를 사용하며, 결과를 _ambient에 쓴다.
        /// </summary>
        private void BuildAmbient(float canvasHeight)
        {
            // 캔버스 기준 해상도의 px를 방 사본의 px로 바꾼다.
            float sigma = _blurRadius * _room.height / canvasHeight;
            _blurMaterial.SetFloat(_sigmaId, sigma);
            RenderTexture temp = RenderTexture.GetTemporary(_ambient.width, _ambient.height, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            Graphics.Blit(_room, _ambient, _blurMaterial, AVERAGE_PASS);
            Graphics.Blit(_ambient, temp, _blurMaterial, BLUR_X_PASS);
            Graphics.Blit(temp, _ambient, _blurMaterial, BLUR_Y_PASS);
            RenderTexture.ReleaseTemporary(temp);
        }

        /// <summary>
        /// 캔버스 자리를 화면 비율 자리로 바꾸는 값을 전역으로 건다.
        /// rect(최상위 캔버스의 크기와 원점)를 사용하며, 전역 값 _HoloCanvasToUV를 바꾼다.
        /// </summary>
        private void PublishCanvasSpace(Rect rect)
        {
            Shader.SetGlobalVector(_canvasToUvId, new Vector4(1f / rect.width, 1f / rect.height, -rect.xMin / rect.width, -rect.yMin / rect.height));
        }

        /// <summary>
        /// 방 사본과 흐린 방 밝기 지도를 놓아준다.
        /// 입력값은 없으며, _room과 _ambient를 비운다.
        /// </summary>
        private void ReleaseTargets()
        {
            if (_room != null)
            {
                _room.Release();
                Destroy(_room);
            }
            if (_ambient != null)
            {
                _ambient.Release();
                Destroy(_ambient);
            }
            _room = null;
            _ambient = null;
        }
    }
}
