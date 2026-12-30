using System;
using System.Text;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 그림 판에 놓은 글자 하나. 글꼴과 잉크는 글씨 프리팹(인쇄 글씨, 손글씨 등)에서 한 번에 바꾸고,
    /// 자리, 기울기, 크기, 색은 그림 판에 놓은 글자에서 고친다.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class PictureText : MonoBehaviour
    {
        /// <summary>언어 하나에서만 쓰는 글꼴</summary>
        [Serializable]
        private sealed class LanguageFont
        {
            [Tooltip("언어 코드(ko, en, ja)")]
            [SerializeField] private string _language;
            [SerializeField] private TMP_FontAsset _font;

            internal string Language => _language;
            internal TMP_FontAsset Font => _font;
        }

        /// <summary>손으로 쓰거나 칠한 글씨처럼 한 글자만 다르게 놓는 값</summary>
        [Serializable]
        private sealed class LetterShape
        {
            [Tooltip("이 글자만 다른 글꼴로 쓸 때 채운다")]
            [SerializeField] private TMP_FontAsset _font;
            [Tooltip("가지런히 놓은 자리에서 옮긴 거리. 1이 글자 크기만큼이다")]
            [SerializeField] private Vector2 _shift;
            [Tooltip("글자의 가로세로 배율")]
            [SerializeField] private Vector2 _scale = Vector2.one;
            [Tooltip("왼쪽으로 돌린 각도")]
            [SerializeField] private float _tilt;
            [Tooltip("옆으로 눕힌 정도. 위쪽이 왼쪽으로 가는 쪽이 +다")]
            [SerializeField] private float _slant;
            [Tooltip("이 글자만 굵거나 가늘게 칠한 정도. 0이면 잉크 재질의 굵기 그대로다")]
            [SerializeField, Range(-1f, 1f)] private float _weight;

            internal TMP_FontAsset Font => _font;
            internal Vector2 Shift => _shift;
            internal float Weight => _weight;

            /// <summary>글자 가운데에서 잰 점 point를 이 글자의 눕힘과 돌림만큼 바꾼 자리를 반환한다. sized가 참이면 크기도 바꾼다.</summary>
            internal Vector2 Bend(Vector2 point, bool sized)
            {
                if (sized) point = Vector2.Scale(point, _scale);
                point.x -= point.y * _slant;
                return Quaternion.Euler(0f, 0f, _tilt) * point;
            }
        }

        [Header("글")]
        [Tooltip("그림에 적을 번역 표의 글")]
        [SerializeField] private LocalizedString _text;

        [Header("글꼴")]
        [Tooltip("이 언어에서만 다른 글꼴을 쓸 때 채운다. 여기에 없는 언어는 글자(TextMeshPro)에 지정한 글꼴을 쓴다.")]
        [SerializeField] private LanguageFont[] _languageFonts;

        [Header("잉크")]
        [Tooltip("종이에 묻는 느낌. 종이가 비치는 정도, 굵기, 번짐, 결을 이 재질에서 고친다.")]
        [SerializeField] private Material _ink;

        [Header("글자마다 다르게 놓기")]
        [Tooltip("보이는 글자 순서대로 하나씩 적용한다. 비우면 글꼴 그대로 가지런히 놓는다. 글자 수가 이 칸의 수와 같을 때만 쓴다. 한국어 글자에 맞춘 값이라 다른 언어에서는 쓰지 않는다.")]
        [SerializeField] private LetterShape[] _shapes = new LetterShape[0];
        [Tooltip("글자 수가 다른 말에서는 기울기만 차례로 되풀이한다. 손글씨에 켠다.")]
        [SerializeField] private bool _repeatShapes;

        [Header("둥근 통에 두르기")]
        [Tooltip("글자를 두른 통의 반지름(그림의 픽셀). 0이면 평평한 곳에 쓴 글자다.")]
        [SerializeField, Min(0f)] private float _barrelRadius;
        [Tooltip("통을 위에서 내려다본 정도. 클수록 줄의 양 끝이 위로 휜다. 올려다본 통은 음수로 둔다.")]
        [SerializeField, Range(-1f, 1f)] private float _barrelTilt;

        [Header("볼록한 글자")]
        [Tooltip("앞면 옆으로 보이는 옆면의 방향과 길이. 1이 글자 크기만큼이다. 0이면 옆면이 없는 평평한 글자다.")]
        [SerializeField] private Vector2 _side;
        [SerializeField] private Color _sideColor = Color.white;
        [Tooltip("글자가 바탕에 드리운 그늘의 방향과 길이. 1이 글자 크기만큼이다. 0이면 그늘이 없다.")]
        [SerializeField] private Vector2 _shade;
        [SerializeField] private Color _shadeColor = Color.black;
        [Tooltip("그늘을 칠하는 재질. 바탕보다 어두운 글씨의 잉크를 넣는다.")]
        [SerializeField] private Material _shadeInk;

        private TMP_FontAsset _font;
        private string _written;

        internal Material Ink => _ink;
        internal Vector2 Side => _side;
        internal Color SideColor => _sideColor;
        internal Vector2 Shade => _shade;
        internal Color ShadeColor => _shadeColor;
        internal Material ShadeInk => _shadeInk;

        /// <summary>사건 번호처럼 게임이 정하는 글 text를 번역 표의 글 대신 적게 한다. 다음에 그림을 합칠 때부터 _written으로 나온다.</summary>
        internal void Write(string text) => _written = text;

        /// <summary>_written이나 _text의 지금 언어 글을 그 언어의 글꼴로 적고 모양을 바로 만들어, 그 글자를 반환한다.</summary>
        internal TMP_Text Fill()
        {
            TMP_Text label = GetComponent<TMP_Text>();
            if (_font == null) _font = label.font;
            LanguageFont own = Array.Find(_languageFonts, item => item.Language == Loc.Current);
            string text = _written ?? _text.GetLocalizedString();
            label.font = own != null ? own.Font : _font;
            label.text = text;
            label.ForceMeshUpdate(true);
            // 글자마다 정한 글꼴과 자리는 한국어 글자에 맞춘 값이다. 다른 언어는 글자 수가 같아도 가지런히 놓는다.
            bool placed = Loc.IsSource && _shapes.Length > 0 && CountLetters(label) == _shapes.Length;
            if (placed && own == null)
            {
                label.text = MixFonts(text);
                label.ForceMeshUpdate(true);
            }
            if (placed || _repeatShapes) Reshape(label, placed);
            // 글자마다 자리를 맞춘 글은 통의 휨까지 그 자리에 들어 있다.
            if (_barrelRadius > 0f && !placed) WrapAround(label);
            return label;
        }

        /// <summary>글자 label에서 화면에 보이는 글자의 수를 세어 반환한다. 띄어쓰기는 세지 않는다.</summary>
        private static int CountLetters(TMP_Text label)
        {
            int count = 0;
            for (int i = 0; i < label.textInfo.characterCount; i++)
            {
                if (label.textInfo.characterInfo[i].isVisible) count++;
            }
            return count;
        }

        /// <summary>글 text의 글자마다 _shapes에 정한 글꼴을 쓰라는 표시를 붙여 반환한다. 띄어쓰기와 이미 있는 표시는 그대로 둔다.</summary>
        private string MixFonts(string text)
        {
            var mixed = new StringBuilder();
            bool insideTag = false;
            int letter = 0;
            foreach (char c in text)
            {
                if (c == '<') insideTag = true;
                TMP_FontAsset font = insideTag || char.IsWhiteSpace(c) ? null : _shapes[letter++].Font;
                if (c == '>') insideTag = false;
                if (font == null)
                {
                    mixed.Append(c);
                    continue;
                }
                // 이름으로 글꼴을 찾는 표시이므로 먼저 그 이름을 등록해 둔다.
                MaterialReferenceManager.AddFontAsset(font);
                mixed.Append("<font=\"").Append(font.name).Append("\">").Append(c).Append("</font>");
            }
            return mixed.ToString();
        }

        /// <summary>
        /// 글자 label의 글자마다 기울기를 _shapes대로 바꾼다. 글자가 더 많으면 _shapes를 처음부터 되풀이한다.
        /// placed가 참이면 크기와 자리, 굵기도 바꾼다. label의 메시에서 점의 자리와 잉크 재질이 읽는 굵기 값을 바꾼다.
        /// </summary>
        private void Reshape(TMP_Text label, bool placed)
        {
            int letter = 0;
            for (int i = 0; i < label.textInfo.characterCount; i++)
            {
                TMP_CharacterInfo character = label.textInfo.characterInfo[i];
                if (!character.isVisible) continue;
                LetterShape shape = _shapes[letter++ % _shapes.Length];
                TMP_MeshInfo info = label.textInfo.meshInfo[character.materialReferenceIndex];
                Vector3[] vertices = info.vertices;
                int first = character.vertexIndex;
                Vector2 middle = (vertices[first] + vertices[first + 2]) / 2f;
                Vector2 goal = placed ? middle + shape.Shift * label.fontSize : middle;
                for (int v = first; v < first + 4; v++)
                {
                    vertices[v] = goal + shape.Bend((Vector2)vertices[v] - middle, placed);
                    if (placed) info.uvs0[v].z = shape.Weight;
                }
            }
            foreach (TMP_MeshInfo info in label.textInfo.meshInfo)
            {
                if (info.mesh == null) continue;
                info.mesh.vertices = info.vertices;
                info.mesh.SetUVs(0, info.uvs0);
            }
        }

        /// <summary>
        /// 글자 label의 모양을 둥근 통에 두른 듯 휜다. 통의 가운데는 글자 칸의 가운데다.
        /// _barrelRadius와 _barrelTilt를 사용하며, label의 메시에서 점의 자리를 바꾼다.
        /// </summary>
        private void WrapAround(TMP_Text label)
        {
            float middle = label.rectTransform.rect.center.x;
            for (int i = 0; i < label.textInfo.materialCount; i++)
            {
                TMP_MeshInfo info = label.textInfo.meshInfo[i];
                for (int v = 0; v < info.vertexCount; v++)
                {
                    float angle = Mathf.Clamp((info.vertices[v].x - middle) / _barrelRadius, -Mathf.PI / 2f, Mathf.PI / 2f);
                    info.vertices[v].x = middle + Mathf.Sin(angle) * _barrelRadius;
                    info.vertices[v].y += (1f - Mathf.Cos(angle)) * _barrelRadius * _barrelTilt;
                }
                info.mesh.vertices = info.vertices;
            }
        }
    }
}
