using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 글자를 얹을 그림 판을 모아 두고, 창이 쓰려는 그림을 글자가 얹힌 그림으로 바꿔 준다.
    /// 언어가 바뀌면 이미 넘겨준 그림의 글자를 다시 찍는다.
    /// </summary>
    public sealed class PicturePrinter : MonoBehaviour
    {
        private static PicturePrinter _current;

        [Header("그림 판")]
        [Tooltip("글자를 얹을 그림마다 하나씩 둔 판. 판이 없는 그림은 원래 그림을 그대로 쓴다.")]
        [SerializeField] private PictureSheet[] _sheets;

        void OnEnable()
        {
            _current = this;
            Loc.LanguageChanged += Reprint;
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Reprint;
            if (_current == this) _current = null;
        }

        /// <summary>그림 picture에 지금 언어의 글자를 얹은 그림을 반환한다. 씬에 인쇄대가 없거나 picture의 판이 없으면 picture를 그대로 반환한다.</summary>
        internal static Texture Of(Texture picture)
        {
            if (_current == null) return picture;
            foreach (PictureSheet sheet in _current._sheets)
            {
                if (sheet.Blank == picture) return sheet.Take();
            }
            return picture;
        }

        /// <summary>이미 찍은 그림 판을 바뀐 언어의 글로 다시 찍는다. 창이 받아 간 그림도 함께 바뀐다.</summary>
        private void Reprint()
        {
            foreach (PictureSheet sheet in _sheets)
            {
                if (sheet.Printed) sheet.Print();
            }
        }
    }
}
