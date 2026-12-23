using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기에서 펼친 조각의 작은 기억 그림을 단서 글 왼쪽에 보인다. 그림이 있는 동안에는 글이 그림을 비켜 선다.
    /// </summary>
    public class EyeReaderPicture : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("조각마다의 기억 그림")]
        [SerializeField] private MemoryPictureSet _pictures;
        [SerializeField] private RawImage _image;
        [Tooltip("그림이 있는 동안 오른쪽으로 비켜 설 글들")]
        [SerializeField] private TMP_Text[] _texts = new TMP_Text[0];

        [Header("배치")]
        [Tooltip("글이 비켜 서는 거리. 그림의 너비에 사이를 더한 값이다")]
        [SerializeField, Min(0f)] private float _indent = 152f;

        /// <summary>
        /// 조각의 작은 그림을 보인다. 그림이 없는 조각이거나 조각이 없으면 숨기고 글을 제자리로 돌린다.
        /// flag(조각 플래그, 없으면 빈 글)를 사용하며, 그림과 글의 왼쪽 여백을 바꾼다.
        /// </summary>
        public void Show(string flag)
        {
            MemoryPictureSet.Entry entry = _pictures.Find(flag);
            bool shown = entry != null;
            _image.enabled = shown;
            if (shown) _image.texture = entry.Small;
            foreach (TMP_Text text in _texts) text.margin = new Vector4(shown ? _indent : 0f, 0f, 0f, 0f);
        }
    }
}
