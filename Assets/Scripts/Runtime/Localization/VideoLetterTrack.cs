using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>영상 속 글자 판들이 장마다 화면 어디에 놓이는지 담은 데이터. 자리는 영상을 만든 3D 장면에서 뽑는다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/영상 글자 자리", fileName = "VideoLetterTrack")]
    public sealed class VideoLetterTrack : ScriptableObject
    {
        private const int ROWS = 3;

        /// <summary>글자가 적힌 판 하나(딱지, 표지판, 겉장)</summary>
        [Serializable]
        internal sealed class Plate
        {
            [Tooltip("글자를 뺀 판 그림. 같은 그림을 깐 그림 판(PictureSheet)이 글자를 얹는다")]
            [SerializeField] private Texture2D _blank;
            [Tooltip("판의 모양. 둥근 통에 붙은 딱지는 통을 따라 휜 모양이다")]
            [SerializeField] private Mesh _mesh;

            internal Texture2D Blank => _blank;
            internal Mesh Mesh => _mesh;
        }

        /// <summary>함께 움직이는 판들. 가만히 있는 물건은 카메라만 움직이므로 한 묶음이다.</summary>
        [Serializable]
        internal sealed class Group
        {
            [SerializeField] private Plate[] _plates = new Plate[0];
            [Tooltip("자리가 적힌 첫 장의 번호")]
            [SerializeField, Min(0)] private int _firstFrame;
            [Tooltip("장마다 세 줄씩, 판의 점을 화면 자리(왼쪽 아래 0, 오른쪽 위 1)로 옮기는 원근 변환")]
            [SerializeField, HideInInspector] private Vector4[] _rows = new Vector4[0];

            internal Plate[] Plates => _plates;

            /// <summary>
            /// 영상의 frame번째 장에서 판의 점을 화면 자리로 옮기는 행렬을 toPicture에 담는다. frame이 두 장 사이면 두 장의 자리를 섞는다.
            /// 그 장에 이 묶음이 나오지 않으면 거짓을 반환한다.
            /// </summary>
            internal bool TryPlace(float frame, out Matrix4x4 toPicture)
            {
                toPicture = Matrix4x4.identity;
                int count = _rows.Length / ROWS;
                float at = frame - _firstFrame;
                if (at < -0.5f || at > count - 0.5f) return false;
                at = Mathf.Clamp(at, 0f, count - 1);
                int from = Mathf.FloorToInt(at);
                int to = Mathf.Min(from + 1, count - 1);
                toPicture.SetRow(0, Row(from, to, 0, at - from));
                toPicture.SetRow(1, Row(from, to, 1, at - from));
                toPicture.SetRow(3, Row(from, to, 2, at - from));
                return true;
            }

            /// <summary>from번째 장과 to번째 장의 row번째 줄을 share만큼 섞어 반환한다. _rows를 읽는다.</summary>
            private Vector4 Row(int from, int to, int row, float share)
            {
                return Vector4.Lerp(_rows[from * ROWS + row], _rows[to * ROWS + row], share);
            }
        }

        [Header("글자 판")]
        [SerializeField] private Group[] _groups = new Group[0];

        [Header("화면에 묻는 느낌")]
        [Tooltip("한 장을 찍는 동안 카메라가 움직인 몫(장). 영상이 빠르게 움직일 때 글자도 같은 만큼 번진다")]
        [SerializeField, Range(0f, 1f)] private float _shutter = 0.45f;
        [Tooltip("글자의 흐림. 클수록 흐리며, 영상의 초점과 화질에 맞춘다")]
        [SerializeField, Range(-1f, 4f)] private float _soft;
        [Tooltip("빛을 세게 받은 자리에서 글자가 하얗게 날아가는 정도. 0이면 어디서나 같은 진하기로 얹는다")]
        [SerializeField, Range(0f, 1.3f)] private float _glare;
        [Tooltip("바탕보다 어두운 글자에 잉크의 색이 남는 정도. 캠코더 화면은 작은 글자의 색이 바래므로 낮춘다")]
        [SerializeField, Range(0f, 1f)] private float _color = 1f;
        [Tooltip("바탕보다 어두운 글자에 바탕의 색이 짙게 비치는 정도. 누런 종이의 검은 글자가 갈색으로 보이는 만큼 올린다")]
        [SerializeField, Range(0f, 1f)] private float _rich;
        [Tooltip("글자 판을 비추는 불빛의 색과 세기. 바탕보다 밝은 글자에만 쓴다. 글자가 어두우면 세기를 올린다")]
        [SerializeField, ColorUsage(false, true)] private Color _lamp = UnityEngine.Color.white;

        internal Group[] Groups => _groups;
        internal float Shutter => _shutter;
        internal float Soft => _soft;
        internal float Glare => _glare;
        internal float Color => _color;
        internal float Rich => _rich;
        internal Color Lamp => _lamp;
    }
}
