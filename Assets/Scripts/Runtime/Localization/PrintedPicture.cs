using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>프리팹이나 씬에 고정해 둔 그림을 지금 언어의 글자가 적힌 그림으로 바꿔 보인다. 창이 그림을 직접 바꾸는 칸에는 붙이지 않는다.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class PrintedPicture : MonoBehaviour
    {
        void Start()
        {
            RawImage image = GetComponent<RawImage>();
            image.texture = PicturePrinter.Of(image.texture);
        }
    }
}
