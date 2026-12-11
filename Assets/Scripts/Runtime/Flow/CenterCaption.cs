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
        [Tooltip("자막 전체의 투명도를 바꾸는 CanvasGroup. 플레이가 시작되면 투명하게 내린다")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _text;

        [Header("시간")]
        [Tooltip("나타나거나 사라지는 데 걸리는 시간(초)")]
        [SerializeField] private float _fadeSeconds = 0.3f;

        [Header("배경")]
        [Tooltip("글 뒤에 까는 배경. 글이 바뀌면 너비를 글 너비에 맞춘다. 비우면 맞추지 않는다")]
        [SerializeField] private RectTransform _backdrop;
        [Tooltip("배경이 글 양옆으로 더 나가는 너비(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _backdropPadding = 90f;

        private bool _shown;

        void Awake()
        {
            // 편집 모드에서 보이도록 프리팹은 불투명하게 저장하고, 플레이가 시작될 때 투명하게 내린다.
            _group.alpha = 0f;
        }

        void OnDisable()
        {
            // 꺼진 동안에는 사라지는 연출이 돌지 않으므로, 다시 켜질 때 남은 글이 천천히 사라지지 않게 바로 숨긴다.
            if (!Application.isPlaying) return;
            _shown = false;
            _group.alpha = 0f;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float alpha = Mathf.MoveTowards(_group.alpha, _shown ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, _fadeSeconds));
            if (_group.alpha != alpha) _group.alpha = alpha;
        }

        /// <summary>
        /// 자막을 보일지 정하고, 보일 때는 글을 바꾼다. 사라지는 동안에는 마지막 글을 그대로 둔다.
        /// shown, text, _backdropPadding을 사용하며, _shown과 글을 바꾸고 배경이 있으면 배경 너비를 글에 맞춘다.
        /// </summary>
        public void SetShown(bool shown, string text)
        {
            // 매 프레임 불리므로 보이기가 바뀌는 순간에만 창 소리를 낸다.
            if (shown != _shown) GameSound.Play(shown ? SoundCue.PanelOpen : SoundCue.PanelClose);
            _shown = shown;
            if (!shown || _text.text == text) return;
            _text.text = text;
            if (_backdrop != null) _backdrop.sizeDelta = new Vector2(_text.preferredWidth + _backdropPadding * 2f, _backdrop.sizeDelta.y);
        }
    }
}
