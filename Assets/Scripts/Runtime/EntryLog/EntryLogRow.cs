using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>출입기록의 한 줄. 왼쪽에 시각을, 오른쪽에 이름과 문, 방향, 인증 결과를 칸을 맞춰 보이고, 줄 속의 이름은 링크로 가리킬 수 있다.</summary>
    [Serializable]
    public class EntryLogRow
    {
        private const int NONE = -1;

        [Tooltip("줄 전체의 바탕")]
        [SerializeField] private Image _back;
        [SerializeField] private TMP_Text _time;
        [Tooltip("이름, 문, 방향, 결과를 쓰는 글")]
        [SerializeField] private TMP_Text _line;

        /// <summary>
        /// 줄에 글을 쓴다. 같은 글이면 다시 그리지 않는다.
        /// time과 line(칸 태그와 링크를 넣은 글)을 사용하며, 두 글을 바꾼다.
        /// </summary>
        public void Write(string time, string line)
        {
            if (_time.text != time) _time.text = time;
            if (_line.text != line) _line.text = line;
        }

        /// <summary>
        /// 줄 바탕의 색을 정한다.
        /// color를 사용하며, 바탕의 색을 바꾼다.
        /// </summary>
        public void PaintBack(Color color)
        {
            if (_back.color != color) _back.color = color;
        }

        /// <summary>
        /// 화면의 한 점에 있는 링크를 찾는다.
        /// point(화면 자리)와 cam을 사용하며, 링크 id(없으면 -1)를 반환한다.
        /// </summary>
        public int FindLink(Vector3 point, Camera cam)
        {
            int link = TMP_TextUtilities.FindIntersectingLink(_line, point, cam);
            return link == NONE ? NONE : int.Parse(_line.textInfo.linkInfo[link].GetLinkID());
        }

        /// <summary>
        /// 줄의 첫 링크가 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        public Rect LinkArea(Transform space) => EntryLogScreen.LinkArea(_line, 0, space);
    }
}
