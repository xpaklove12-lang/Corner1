using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>
    /// 연출 효과의 화면 효과를 그리는 URP 렌더러 기능. 메인 카메라에는 "게임 화면만" 효과를, 그 스택의 UI 카메라에는 "UI까지" 효과를 후처리 뒤에 건다.
    /// 효과들이 쓰는 셰이더를 들고 있어 빌드에도 함께 들어가게 하고, 재생기가 재질을 만들 때 여기서 셰이더를 찾는다.
    /// </summary>
    public class FxRendererFeature : ScriptableRendererFeature
    {
        private static readonly Dictionary<FxShaderKind, Shader> SHADERS = new Dictionary<FxShaderKind, Shader>();
        private static readonly int MASK_TEX = Shader.PropertyToID("_FxMaskTex");
        private static readonly int MASK_RECT = Shader.PropertyToID("_FxMaskRect");
        private static readonly int MASK_MODE = Shader.PropertyToID("_FxMaskMode");

        [Header("셰이더")]
        [SerializeField] private Shader _colorOverlay;
        [SerializeField] private Shader _blur;
        [SerializeField] private Shader _zoomBlur;
        [SerializeField] private Shader _radialBlur;
        [SerializeField] private Shader _mask;
        [SerializeField] private Shader _lens;

        private FxPass _worldPass;
        private FxPass _uiPass;
        private Material _maskMaterial;

        /// <summary>
        /// 화면 효과 종류에 맞는 셰이더를 찾는다.
        /// kind를 사용하며, 등록된 셰이더를 반환한다. 없으면 null을 반환한다.
        /// </summary>
        public static Shader GetShader(FxShaderKind kind)
        {
            return SHADERS.TryGetValue(kind, out Shader shader) ? shader : null;
        }

        /// <summary>
        /// 셰이더를 등록하고 두 카메라용 패스를 만든다.
        /// 셰이더 칸을 사용하며, 등록표와 패스를 정한다.
        /// </summary>
        public override void Create()
        {
            Register(FxShaderKind.ColorOverlay, _colorOverlay);
            Register(FxShaderKind.Blur, _blur);
            Register(FxShaderKind.ZoomBlur, _zoomBlur);
            Register(FxShaderKind.RadialBlur, _radialBlur);
            Register(FxShaderKind.Lens, _lens);
            if (_maskMaterial == null && _mask != null) _maskMaterial = CoreUtils.CreateEngineMaterial(_mask);
            _worldPass = new FxPass("Fx 게임 화면", _maskMaterial);
            _uiPass = new FxPass("Fx UI까지", _maskMaterial);
        }

        /// <summary>
        /// 가림판 재질을 지운다.
        /// disposing을 사용하며, _maskMaterial을 지운다.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_maskMaterial);
            _maskMaterial = null;
        }

        /// <summary>
        /// 게임 카메라에 그릴 화면 효과가 있으면 그 카메라의 패스를 넣는다.
        /// renderer와 renderingData의 카메라를 사용하며, 패스를 렌더러에 넣는다.
        /// </summary>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            FxPass pass = renderingData.cameraData.renderType == CameraRenderType.Overlay ? _uiPass : _worldPass;
            if (!FxPlayer.TryGetScreenSteps(renderingData.cameraData.camera, pass.Steps)) return;
            renderer.EnqueuePass(pass);
        }

        /// <summary>
        /// 셰이더가 있으면 등록표에 넣는다.
        /// kind와 shader를 사용하며, 등록표를 바꾼다.
        /// </summary>
        private static void Register(FxShaderKind kind, Shader shader)
        {
            if (shader != null) SHADERS[kind] = shader;
        }

        /// <summary>
        /// 화면 효과들을 차례로 블릿하는 렌더 그래프 패스. 효과마다 셰이더 패스 수만큼 새 텍스처에 그리고, 마지막 텍스처를 카메라 색으로 바꾼다.
        /// </summary>
        private class FxPass : ScriptableRenderPass
        {
            private readonly string _name;
            private readonly Material _maskMaterial;

            public List<FxScreenStep> Steps { get; } = new List<FxScreenStep>();

            /// <summary>
            /// 후처리 뒤에 도는 패스를 만든다.
            /// name과 maskMaterial(요소 실루엣을 그릴 재질)을 사용하며, 패스 시점과 중간 텍스처 요구를 정한다.
            /// </summary>
            public FxPass(string name, Material maskMaterial)
            {
                _name = name;
                _maskMaterial = maskMaterial;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            /// <summary>
            /// 모아 둔 화면 효과를 렌더 그래프에 블릿 패스로 넣는다. 카메라 색을 복사본으로 옮긴 뒤 효과를 차례로 입히고, 마지막 효과는 원래 카메라 색에 직접 쓴다.
            /// 카메라 스택의 다음 카메라는 원래 카메라 색을 다시 읽으므로 텍스처를 바꿔 끼우지 않고 원래 자리에 결과를 남긴다.
            /// renderGraph, frameData와 Steps를 사용하며, 카메라 색 텍스처의 내용을 효과를 입힌 화면으로 바꾼다.
            /// </summary>
            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
                if (resources.isActiveTargetBackBuffer || Steps.Count == 0) return;
                TextureHandle original = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(original);
                desc.name = "_FxColor";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                Vector2 texel = new Vector2(1f / Mathf.Max(desc.width, 1), 1f / Mathf.Max(desc.height, 1));
                TextureHandle current = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(original, current, Vector2.one, Vector2.zero, passName: _name + " 복사");
                int total = 0;
                foreach (FxScreenStep step in Steps) total += step.Effect.PassCount;
                int done = 0;
                foreach (FxScreenStep step in Steps)
                {
                    step.Effect.SetMaterial(step.Material, step.Amount, step.Time, texel, step.Point);
                    TextureHandle mask = TextureHandle.nullHandle;
                    if (step.MaskMode > 0 && step.MaskRenderers != null) mask = DrawMask(renderGraph, desc, cameraData, step);
                    for (int pass = 0; pass < step.Effect.PassCount; pass++)
                    {
                        done++;
                        TextureHandle target = done == total ? original : renderGraph.CreateTexture(desc);
                        AddEffectBlit(renderGraph, current, target, mask, step, pass);
                        current = target;
                    }
                }
            }

            /// <summary>
            /// 고른 그림 요소를 흰 실루엣으로 가림판 텍스처에 그린다. 메인 카메라의 지금 시점으로 그려 화면의 그 요소와 겹친다.
            /// 그린 뒤에는 지금 그리는 카메라의 시점으로 되돌려 뒤에 오는 패스가 영향을 받지 않게 한다.
            /// renderGraph, desc(카메라 색 텍스처 설명), cameraData(지금 그리는 카메라), step의 Renderer들을 사용하며, 가림판 텍스처를 반환한다.
            /// </summary>
            private TextureHandle DrawMask(RenderGraph renderGraph, TextureDesc desc, UniversalCameraData cameraData, FxScreenStep step)
            {
                TextureDesc maskDesc = desc;
                maskDesc.name = "_FxMask";
                maskDesc.format = GraphicsFormat.R8_UNorm;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                TextureHandle mask = renderGraph.CreateTexture(maskDesc);
                Camera cam = GameFx.WorldCamera();
                if (cam == null || _maskMaterial == null) return mask;
                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(_name + " 가림판", out MaskData data))
                {
                    data.Renderers = step.MaskRenderers;
                    data.Material = _maskMaterial;
                    data.View = cam.worldToCameraMatrix;
                    data.Projection = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true);
                    data.RestoreView = cameraData.GetViewMatrix();
                    data.RestoreProjection = GL.GetGPUProjectionMatrix(cameraData.GetProjectionMatrix(), true);
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc((MaskData pass, RasterGraphContext context) => ExecuteMask(pass, context));
                }
                return mask;
            }

            /// <summary>
            /// 효과 재질로 한 번 블릿한다. 가림판이 있으면 셰이더가 그 안이나 밖에만 효과를 입히도록 함께 넘긴다.
            /// renderGraph, source, target, mask, step, pass(셰이더 패스 번호)를 사용하며, 렌더 그래프에 패스를 더한다.
            /// </summary>
            private void AddEffectBlit(RenderGraph renderGraph, TextureHandle source, TextureHandle target, TextureHandle mask, FxScreenStep step, int pass)
            {
                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(_name + " " + step.Effect.DisplayName, out BlitData data))
                {
                    data.Source = source;
                    data.Mask = mask;
                    data.HasMaskTexture = mask.IsValid();
                    data.Material = step.Material;
                    data.Pass = pass;
                    Rect r = step.MaskRect;
                    data.MaskRect = new Vector4(r.xMin, r.yMin, r.xMax, r.yMax);
                    data.MaskMode = new Vector4(step.MaskMode, step.MaskRenderers == null ? 1f : 0f, 0.01f, 0f);
                    builder.UseTexture(source, AccessFlags.Read);
                    if (data.HasMaskTexture) builder.UseTexture(mask, AccessFlags.Read);
                    builder.SetRenderAttachment(target, 0, AccessFlags.Write);
                    builder.SetRenderFunc((BlitData blit, RasterGraphContext context) => ExecuteBlit(blit, context));
                }
            }

            /// <summary>
            /// 가림판 단계에서 메인 카메라 시점을 맞추고 요소의 Renderer들을 실루엣 재질로 그린 뒤 시점을 되돌린다.
            /// data와 context를 사용하며, 가림판 텍스처에 그린다.
            /// </summary>
            private static void ExecuteMask(MaskData data, RasterGraphContext context)
            {
                RenderingUtils.SetViewAndProjectionMatrices(context.cmd, data.View, data.Projection, false);
                foreach (Renderer renderer in data.Renderers)
                {
                    if (renderer != null && renderer.enabled) context.cmd.DrawRenderer(renderer, data.Material, 0, 0);
                }
                RenderingUtils.SetViewAndProjectionMatrices(context.cmd, data.RestoreView, data.RestoreProjection, false);
            }

            /// <summary>
            /// 가림판 값을 재질에 넣고 원본을 효과 재질로 블릿한다.
            /// data와 context를 사용하며, 대상 텍스처에 그린다.
            /// </summary>
            private static void ExecuteBlit(BlitData data, RasterGraphContext context)
            {
                data.Material.SetTexture(MASK_TEX, data.HasMaskTexture ? (Texture)(RTHandle)data.Mask : Texture2D.blackTexture);
                data.Material.SetVector(MASK_RECT, data.MaskRect);
                data.Material.SetVector(MASK_MODE, data.MaskMode);
                Blitter.BlitTexture(context.cmd, data.Source, new Vector4(1f, 1f, 0f, 0f), data.Material, data.Pass);
            }
        }

        /// <summary>
        /// 가림판 단계가 쓰는 값.
        /// </summary>
        private class MaskData
        {
            public List<Renderer> Renderers { get; set; }
            public Material Material { get; set; }
            public Matrix4x4 View { get; set; }
            public Matrix4x4 Projection { get; set; }
            public Matrix4x4 RestoreView { get; set; }
            public Matrix4x4 RestoreProjection { get; set; }
        }

        /// <summary>
        /// 효과 블릿 단계가 쓰는 값.
        /// </summary>
        private class BlitData
        {
            public TextureHandle Source { get; set; }
            public TextureHandle Mask { get; set; }
            public bool HasMaskTexture { get; set; }
            public Material Material { get; set; }
            public int Pass { get; set; }
            public Vector4 MaskRect { get; set; }
            public Vector4 MaskMode { get; set; }
        }
    }
}
