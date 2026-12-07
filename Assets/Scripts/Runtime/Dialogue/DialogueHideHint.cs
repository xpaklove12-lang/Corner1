using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 대화 칸의 숨기기 안내 글. Enter로 대화 칸을 내릴 수 있을 때만 보인다.
    /// </summary>
    public class DialogueHideHint : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Text _label;

        void LateUpdate()
        {
            if (_label.enabled != DialogueHide.OwnsEnter) _label.enabled = DialogueHide.OwnsEnter;
        }
    }
}
