using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 패널을 화면 가장자리(왼쪽 또는 아래)에서 밀려 나오게 하고, 숨길 때는 그 가장자리 밖으로 밀어 넣는다.
    /// 씬에 저장된 자리가 나온 자리이고, 숨은 자리는 그 자리에서 패널이 화면 밖으로 완전히 나가는 만큼 그 가장자리 쪽이다.
    /// </summary>
    public class SidePanel : MonoBehaviour
    {
        /// <summary>패널이 나오는 화면 가장자리</summary>
        // 오른쪽 위 단서 칸이 오른쪽에서 나오도록 오른쪽 가장자리 추가
        public enum Edge { Left, Bottom, Right }

        [Header("연결")]
        [Tooltip("밀어 내고 넣을 패널")]
        [SerializeField] private RectTransform _panel;

        [Header("움직임")]
        [Tooltip("패널이 나오는 화면 가장자리")]
        [SerializeField] private Edge _edge = Edge.Left;
        [Tooltip("다 나오거나 다 들어가는 데 걸리는 시간(초). 게임이 멈춰도 실제 시간으로 움직인다")]
        [SerializeField] private float _slideSeconds = 0.2f;
        [Tooltip("숨었을 때 화면 가장자리에서 더 들어가 있는 거리(캔버스 단위)")]
        [SerializeField] private float _hiddenMargin = 20f;

        private Vector2 _shownPos;
        private float _progress;

        /// <summary>패널을 보이게 하라고 한 상태인지</summary>
        public bool IsShown { get; private set; }
        // 단서 칸 높이를 줄 수에 맞출 수 있게 밀어 내는 패널을 공개함
        /// <summary>밀어 내고 넣는 패널</summary>
        public RectTransform Panel => _panel;

        void Awake()
        {
            _shownPos = _panel.anchoredPosition;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            _progress = Mathf.MoveTowards(_progress, IsShown ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, _slideSeconds));
            // 패널 끝에서 화면 가장자리까지의 거리와 패널 크기만큼 밀어야 화면 밖으로 나간다.
            RectTransform parent = (RectTransform)_panel.parent;
            // 오른쪽 가장자리는 패널 오른쪽 끝에서 화면 오른쪽 끝까지의 거리만큼 더 밀어 냄
            Vector2 hidden = _edge == Edge.Left
                ? new Vector2(-(_panel.rect.width + _panel.anchorMin.x * parent.rect.width + _hiddenMargin), 0f)
                : _edge == Edge.Right
                    ? new Vector2(_panel.rect.width + (1f - _panel.anchorMax.x) * parent.rect.width + _hiddenMargin, 0f)
                    : new Vector2(0f, -(_panel.rect.height + _panel.anchorMin.y * parent.rect.height + _hiddenMargin));
            Vector2 pos = _shownPos + Vector2.Lerp(hidden, Vector2.zero, Mathf.SmoothStep(0f, 1f, _progress));
            if (_panel.anchoredPosition != pos) _panel.anchoredPosition = pos;
        }

        /// <summary>
        /// 패널을 보일지 숨길지 정한다. 움직임은 Update에서 진행한다.
        /// shown을 사용하며, IsShown을 바꾼다.
        /// </summary>
        public void SetShown(bool shown)
        {
            // 패널이 나오거나 들어가기 시작하는 순간 창 소리를 낸다.
            if (shown != IsShown) GameSound.Play(shown ? SoundCue.PanelOpen : SoundCue.PanelClose);
            IsShown = shown;
        }
    }
}
