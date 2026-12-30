using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>글자를 뺀 그림 한 장과 그 아래에 놓은 글자(PictureText)를 합쳐, 지금 언어의 글이 적힌 그림 한 장을 만든다.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class PictureSheet : MonoBehaviour
    {
        private const float DEPTH = 10f;
        // 볼록한 글자의 옆면과 그늘을 조금씩 옮겨 겹치는 횟수
        private const int SWEEP_STEPS = 10;

        private static readonly int GLYPHS = Shader.PropertyToID("_MainTex");
        private static readonly int GRADIENT_SCALE = Shader.PropertyToID("_GradientScale");
        private static readonly int BLANK = Shader.PropertyToID("_Blank");
        private static readonly int LAYER_COLOR = Shader.PropertyToID("_LayerColor");
        private static readonly int WORLD_TO_PICTURE = Shader.PropertyToID("_WorldToPicture");

        [Header("그림")]
        [Tooltip("글자를 뺀 그림을 깔아 둔 칸. 이 그림을 쓰는 창은 글자를 얹은 그림을 대신 받는다.")]
        [SerializeField] private RawImage _paper;

        private RenderTexture _print;

        internal Texture Blank => _paper.texture;
        internal bool Printed => _print != null && _print.IsCreated();

        void OnDestroy()
        {
            if (_print != null) _print.Release();
        }

        /// <summary>합친 그림을 반환한다. 아직 합치지 않았으면 먼저 합쳐 _print에 담는다.</summary>
        internal Texture Take()
        {
            if (!Printed) Print();
            return _print;
        }

        /// <summary>_paper의 그림에 지금 언어의 글자를 얹어 _print에 담는다. 이미 넘겨준 그림도 같은 자리에서 바뀐다.</summary>
        internal void Print()
        {
            Texture blank = Blank;
            if (_print == null)
            {
                _print = new RenderTexture(blank.width, blank.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = blank.name,
                    filterMode = blank.filterMode,
                    wrapMode = blank.wrapMode,
                    anisoLevel = blank.anisoLevel,
                    useMipMap = blank.mipmapCount > 1,
                    autoGenerateMips = false
                };
            }
            // 글자 모양은 켜져 있는 동안에만 만들어진다. 화면을 그리기 전에 다시 꺼서 게임 화면에는 나오지 않는다.
            gameObject.SetActive(true);
            Rect area = ((RectTransform)transform).rect;
            using (var commands = new CommandBuffer { name = "Picture Print" })
            {
                commands.Blit(blank, _print);
                commands.SetRenderTarget(_print);
                commands.SetViewProjectionMatrices(transform.worldToLocalMatrix, Matrix4x4.Ortho(area.xMin, area.xMax, area.yMin, area.yMax, -DEPTH, DEPTH));
                foreach (PictureText text in GetComponentsInChildren<PictureText>()) Stamp(commands, text);
                if (_print.useMipMap) commands.GenerateMips(_print);
                Graphics.ExecuteCommandBuffer(commands);
            }
            gameObject.SetActive(false);
        }

        /// <summary>글자 text를 commands에 그리도록 넣는다. 볼록한 글자는 그늘, 옆면, 앞면 순으로 쌓는다.</summary>
        private void Stamp(CommandBuffer commands, PictureText text)
        {
            TMP_Text label = text.Fill();
            Sweep(commands, label, text.Shade, text.ShadeInk, text.ShadeColor);
            Sweep(commands, label, text.Side, text.Ink, text.SideColor);
            Draw(commands, label, Vector2.zero, text.Ink, Color.clear);
        }

        /// <summary>글자 label을 제자리부터 reach(글자 크기의 배수)까지 옮겨 가며 겹쳐, 색 color로 이어진 면을 commands에 넣는다. reach가 0이면 그리지 않는다.</summary>
        private void Sweep(CommandBuffer commands, TMP_Text label, Vector2 reach, Material ink, Color color)
        {
            if (reach == Vector2.zero) return;
            for (int step = SWEEP_STEPS; step > 0; step--) Draw(commands, label, reach * (label.fontSize * step / SWEEP_STEPS), ink, color);
        }

        /// <summary>
        /// 글자 label의 모양을 shift만큼 옮겨 재질 ink로 commands에 그리도록 넣는다. 대체 글꼴로 나온 글자도 함께 넣는다.
        /// color가 투명하면 글자의 색을, 아니면 color를 쓴다.
        /// </summary>
        private void Draw(CommandBuffer commands, TMP_Text label, Vector2 shift, Material ink, Color color)
        {
            Matrix4x4 place = label.transform.localToWorldMatrix * Matrix4x4.Translate(shift);
            for (int i = 0; i < label.textInfo.materialCount; i++)
            {
                TMP_MeshInfo info = label.textInfo.meshInfo[i];
                if (info.vertexCount == 0) continue;
                var block = new MaterialPropertyBlock();
                block.SetTexture(GLYPHS, info.material.mainTexture);
                block.SetFloat(GRADIENT_SCALE, info.material.GetFloat(GRADIENT_SCALE));
                block.SetTexture(BLANK, Blank);
                block.SetMatrix(WORLD_TO_PICTURE, WorldToPicture());
                // 잉크 셰이더는 글자의 색을 눈에 보이는 밝기로 섞으므로 색을 바꾸지 않고 그대로 넘긴다.
                block.SetVector(LAYER_COLOR, color);
                commands.DrawMesh(info.mesh, place, ink, 0, 0, block);
            }
        }

        /// <summary>월드 좌표를 그림의 왼쪽 아래가 0, 오른쪽 위가 1인 좌표로 바꾸는 행렬을 반환한다.</summary>
        private Matrix4x4 WorldToPicture()
        {
            Rect area = ((RectTransform)transform).rect;
            Matrix4x4 toUnit = Matrix4x4.Scale(new Vector3(1f / area.width, 1f / area.height, 1f)) * Matrix4x4.Translate(new Vector3(-area.xMin, -area.yMin, 0f));
            return toUnit * transform.worldToLocalMatrix;
        }
    }
}
