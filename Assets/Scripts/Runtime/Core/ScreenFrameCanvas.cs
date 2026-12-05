using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 화면 UI 캔버스를 UI 카메라에 이어 16:9 화면 틀 안에서만 그리게 한다.
    /// 캔버스는 Screen Space - Camera로 두고, 카메라가 없는 씬에서는 화면 전체에 그린다.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [DefaultExecutionOrder(-900)]
    public class ScreenFrameCanvas : MonoBehaviour
    {
        private Canvas _canvas;

        void Awake()
        {
            _canvas = GetComponent<Canvas>();
            Attach();
        }

        void Update()
        {
            // 씬이 바뀌어 카메라가 새로 생기면 다시 잇는다.
            if (_canvas.worldCamera == null) Attach();
        }

        /// <summary>
        /// 캔버스의 카메라를 UI 카메라로 정한다.
        /// CameraAspectFit.UiCamera를 사용하며, _canvas.worldCamera를 바꾼다.
        /// </summary>
        private void Attach()
        {
            _canvas.worldCamera = CameraAspectFit.UiCamera;
        }
    }
}
