using System;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

namespace EyeMaze
{
    /// <summary>
    /// 글자를 뺀 영상에 지금 언어의 글자를 얹는다. 영상이 한 장 넘어갈 때마다 글자 판을 그 장의 자리에 맞춰 _picture에 그린다.
    /// 영상 파일은 위쪽 3분의 2가 화면이고, 아래쪽 3분의 1은 글자 판이 손이나 물건에 가려지지 않은 곳을 희게 적은 그림이다.
    /// </summary>
    public sealed class VideoLetters : MonoBehaviour
    {
        private const int VIDEO_PASS = 0;
        private const int LETTER_PASS = 1;
        // 번진 글자를 겹쳐 그릴 때 겹과 겹 사이의 거리(픽셀). 이보다 벌어지면 빗살이 보인다.
        private const float STEP_PIXELS = 1.5f;

        private static readonly int VIDEO = Shader.PropertyToID("_Video");
        private static readonly int BLANK = Shader.PropertyToID("_Blank");
        private static readonly int LETTERED = Shader.PropertyToID("_Lettered");
        private static readonly int TO_PICTURE = Shader.PropertyToID("_ToPicture");
        private static readonly int SHARE = Shader.PropertyToID("_Share");
        private static readonly int SOFT = Shader.PropertyToID("_Soft");
        private static readonly int GLARE = Shader.PropertyToID("_Glare");
        private static readonly int COLOR = Shader.PropertyToID("_Color");
        private static readonly int RICH = Shader.PropertyToID("_Rich");
        private static readonly int LAMP = Shader.PropertyToID("_Lamp");

        [Header("연결")]
        [Tooltip("글자를 뺀 영상을 트는 재생기")]
        [SerializeField] private VideoPlayer _player;
        [Tooltip("영상에 글자를 얹는 재질")]
        [SerializeField] private Material _material;
        [Tooltip("이 장면에서만 쓰는 글자 판. 여기에 없는 판은 씬의 그림 인쇄대에서 찾는다")]
        [SerializeField] private PictureSheet[] _sheets = new PictureSheet[0];

        [Header("화면")]
        [Tooltip("글자를 얹은 그림의 크기. 영상보다 커도 글자는 이 크기로 또렷하게 나온다")]
        [SerializeField] private Vector2Int _size = new Vector2Int(1920, 1080);
        [Tooltip("움직이는 장면에서 글자를 겹쳐 그리는 가장 많은 횟수. 멈춘 장면에서는 한 번만 그린다")]
        [SerializeField, Range(1, 64)] private int _maxBlurSteps = 40;

        private VideoLetterTrack _track;
        private RenderTexture _picture;
        // 판을 그릴 때마다 값을 바꿔 넣는 묶음. 그리기 명령에 값이 복사되므로 하나를 다시 쓴다.
        private MaterialPropertyBlock _block;
        // 언어가 바뀌어 지금 보이는 장의 글자를 다시 얹어야 하는지
        private bool _stale;

        /// <summary>글자를 얹은 그림. 첫 장을 그리기 전에는 비어 있다.</summary>
        internal Texture Picture => Ready ? _picture : null;
        /// <summary>글자를 얹은 장이 하나라도 나왔으면 참이다</summary>
        internal bool Ready { get; private set; }

        void Awake() => _block = new MaterialPropertyBlock();

        void OnEnable()
        {
            _player.frameReady += Compose;
            Loc.LanguageChanged += MarkStale;
        }

        void LateUpdate()
        {
            // 그림 인쇄대가 새 언어로 다 찍은 뒤에 얹는다. 멈춘 영상은 새 장이 나오지 않으므로 여기서 직접 다시 그린다.
            if (!_stale) return;
            _stale = false;
            foreach (PictureSheet sheet in _sheets)
            {
                if (sheet.Printed) sheet.Print();
            }
            if (Ready && _player.isPrepared) Compose(_player, _player.frame);
        }

        void OnDisable()
        {
            _player.frameReady -= Compose;
            Loc.LanguageChanged -= MarkStale;
        }

        void OnDestroy()
        {
            if (_picture != null) _picture.Release();
        }

        /// <summary>다음에 틀 영상의 글자 자리 track을 받아 둔다. track이 비어 있으면 글자를 얹지 않는다. _track과 Ready를 바꾼다.</summary>
        internal void Load(VideoLetterTrack track)
        {
            _track = track;
            Ready = false;
            _player.sendFrameReadyEvents = track != null;
        }

        /// <summary>언어가 바뀌면 지금 보이는 장의 글자를 다시 얹도록 표시한다. _stale을 바꾼다.</summary>
        private void MarkStale() => _stale = true;

        /// <summary>
        /// 재생기 player의 frame번째 장에 글자를 얹어 _picture에 담는다.
        /// _track의 자리를 쓰며, 움직이는 동안에는 셔터가 열린 사이의 자리를 나눠 겹쳐 번지게 한다.
        /// </summary>
        private void Compose(VideoPlayer player, long frame)
        {
            // 빛을 더하고 빼는 값을 담으므로 0보다 작은 수도 적을 수 있는 그림을 쓴다.
            if (_picture == null) _picture = new RenderTexture(_size.x, _size.y, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Video Letters" };
            using (var commands = new CommandBuffer { name = "Video Letters" })
            {
                commands.SetGlobalTexture(VIDEO, player.texture);
                commands.Blit(player.texture, _picture, _material, VIDEO_PASS);
                commands.SetRenderTarget(_picture);
                foreach (VideoLetterTrack.Group group in _track.Groups)
                {
                    int steps = CountSteps(group, frame);
                    for (int step = 0; step < steps; step++)
                    {
                        float shift = ((step + 0.5f) / steps - 0.5f) * _track.Shutter;
                        if (!group.TryPlace(frame + shift, out Matrix4x4 toPicture)) continue;
                        foreach (VideoLetterTrack.Plate plate in group.Plates) Draw(commands, plate, toPicture, 1f / steps);
                    }
                }
                Graphics.ExecuteCommandBuffer(commands);
            }
            Ready = true;
        }

        /// <summary>
        /// 묶음 group이 frame번째 장에서 셔터가 열린 사이 화면을 움직인 거리로 글자를 겹쳐 그릴 횟수를 정해 반환한다. 많아도 _maxBlurSteps를 넘지 않는다.
        /// </summary>
        private int CountSteps(VideoLetterTrack.Group group, long frame)
        {
            float half = _track.Shutter / 2f;
            if (!group.TryPlace(frame - half, out Matrix4x4 from) || !group.TryPlace(frame + half, out Matrix4x4 to)) return 1;
            float longest = 0f;
            foreach (VideoLetterTrack.Plate plate in group.Plates)
            {
                Vector2 moved = Project(to, plate.Mesh.bounds.center) - Project(from, plate.Mesh.bounds.center);
                longest = Mathf.Max(longest, Vector2.Scale(moved, _size).magnitude);
            }
            return Mathf.Clamp(Mathf.CeilToInt(longest / STEP_PIXELS), 1, _maxBlurSteps);
        }

        /// <summary>판의 점 point를 toPicture로 옮긴 화면 자리를 반환한다.</summary>
        private static Vector2 Project(Matrix4x4 toPicture, Vector3 point)
        {
            Vector4 at = toPicture * new Vector4(point.x, point.y, point.z, 1f);
            return new Vector2(at.x, at.y) / at.w;
        }

        /// <summary>판 plate의 글자를 toPicture의 자리에 share의 진하기로 한 겹 그리도록 commands에 넣는다.</summary>
        private void Draw(CommandBuffer commands, VideoLetterTrack.Plate plate, Matrix4x4 toPicture, float share)
        {
            _block.SetTexture(BLANK, plate.Blank);
            _block.SetTexture(LETTERED, Lettered(plate.Blank));
            _block.SetMatrix(TO_PICTURE, toPicture);
            _block.SetFloat(SHARE, share);
            _block.SetFloat(SOFT, _track.Soft);
            _block.SetFloat(GLARE, _track.Glare);
            _block.SetFloat(COLOR, _track.Color);
            _block.SetFloat(RICH, _track.Rich);
            // 불빛의 색은 빛의 세기로 재어 둔 값이라 색 공간을 바꾸지 않고 넘긴다.
            _block.SetVector(LAMP, _track.Lamp);
            commands.DrawMesh(plate.Mesh, Matrix4x4.identity, _material, 0, LETTER_PASS, _block);
        }

        /// <summary>글자를 뺀 판 그림 blank에 지금 언어의 글자를 얹은 그림을 반환한다. _sheets에 없으면 씬의 그림 인쇄대에서 받는다.</summary>
        private Texture Lettered(Texture blank)
        {
            PictureSheet own = Array.Find(_sheets, sheet => sheet.Blank == blank);
            return own != null ? own.Take() : PicturePrinter.Of(blank);
        }
    }
}
