using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 글의 거짓말 부분 표시(&lt;lie&gt;…&lt;/lie&gt;)를 다룬다.
    /// </summary>
    public static class LieMarkup
    {
        /// <summary>
        /// 거짓말 부분을 붉은 글자 태그로 바꾼다. 표시가 없고 줄 전체가 거짓말이면 줄 전체를 붉게 한다.
        /// raw(거짓말 표시가 들어 있을 수 있는 글), wholeLine(줄 전체가 거짓말인지), color(붉은색)를 사용하며, 색 태그가 들어간 글을 반환한다.
        /// </summary>
        public static string Colorize(string raw, bool wholeLine, Color color)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            string open = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">";
            if (raw.Contains("<lie>")) return raw.Replace("<lie>", open).Replace("</lie>", "</color>");
            return wholeLine ? open + raw + "</color>" : raw;
        }
    }
}
