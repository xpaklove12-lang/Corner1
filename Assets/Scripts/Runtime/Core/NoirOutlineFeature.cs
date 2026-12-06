using UnityEngine;

using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>
    /// 흑백 외곽선 풀스크린 패스를 Scene 뷰에만 그린다. 열린 씬에 NoirOutlineScene이 켜져 있을 때만 그리고, 게임 카메라에는 그리지 않는다.
    /// </summary>
    public class NoirOutlineFeature : FullScreenPassRendererFeature
    {
        /// <summary>
        /// Scene 뷰 카메라이고 외곽선을 쓰는 씬이 열려 있을 때만 풀스크린 패스를 넣는다.
        /// renderer와 renderingData의 카메라 종류를 사용하며, 조건이 맞으면 렌더러에 패스를 추가한다.
        /// </summary>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.SceneView || !NoirOutlineScene.Active) return;
            base.AddRenderPasses(renderer, ref renderingData);
        }
    }
}
