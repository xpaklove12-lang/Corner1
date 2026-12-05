using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 화면 가운데에 글 한 줄을 띄운다. 보이라고 하는 동안 서서히 나타나 머물고, 그만 보이라고 하면 서서히 사라진다.
    /// 게임 입력을 막지 않고, 게임이 멈춰도 실제 시간으로 진행한다.
    /// </summary>
    public class CenterCaption : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("자막 전체의 투명도를 바꾸는 CanvasGroup. 씬에서는 투명하게 둔다")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _text;

        [Header("시간")]
        [Tooltip("나타나거나 사라지는 데 걸리는 시간(초)")]
        [SerializeField] private float _fadeSeconds = 0.3f;

        private bool _shown;

        void Update()
        {
            if (!Application.isPlaying) return;
            float alpha = Mathf.MoveTowards(_group.alpha, _shown ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, _fadeSeconds));
            if (_group.alpha != alpha) _group.alpha = alpha;
        }

        /// <summary>
        /// 자막을 보일지 정하고, 보일 때는 글을 바꾼다. 사라지는 동안에는 마지막 글을 그대로 둔다.
        /// shown과 text를 사용하며, _shown과 글을 바꾼다.
        /// </summary>
        public void SetShown(bool shown, string text)
        {
            // 매 프레임 불리므로 보이기가 바뀌는 순간에만 창 소리를 낸다.
            if (shown != _shown) GameSound.Play(shown ? SoundCue.PanelOpen : SoundCue.PanelClose);
            _shown = shown;
            if (shown && _text.text != text) _text.text = text;
        }
    }
}
