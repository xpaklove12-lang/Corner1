using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 내담자와 대화하는 동안 눈 자리에 내담자 그림을 보인다. 눈을 덮는 그림이 먼저 짙어지고 내담자 그림이 서서히 나타나며, 대화가 끝나면 함께 사라진다.
    /// 씬에 저장된 두 그림의 색이 다 나타났을 때의 색이고, 자리와 크기는 씬의 Transform을 그대로 쓴다.
    /// </summary>
    public class TalkPortrait : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("진행 중인 동안 그림을 보일 내담자와의 대화")]
        [SerializeField] private ClientTalk _talk;
        [Tooltip("눈 자리에 보일 내담자 그림")]
        [SerializeField] private SpriteRenderer _portrait;
        [Tooltip("내담자 뒤에서 눈을 덮는 그림. 배경과 같은 색으로 둔다")]
        [SerializeField] private SpriteRenderer _cover;

        [Header("움직임")]
        [Tooltip("내담자 그림이 투명에서 다 나타나기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 2.5f;
        [Tooltip("눈을 덮는 그림이 다 짙어지기까지의 시간(초). 내담자 그림보다 짧아야 눈이 내담자에 비쳐 보이지 않는다")]
        [SerializeField, Min(0.01f)] private float _coverSeconds = 1f;
        [Tooltip("대화가 끝난 뒤 두 그림이 다 사라지기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _disappearSeconds = 0.5f;

        private Color _portraitColor;
        private Color _coverColor;
        // 내담자 그림과 눈을 덮는 그림이 나타난 정도 (0~1)
        private float _portraitShown;
        private float _coverShown;

        void Awake()
        {
            _portraitColor = _portrait.color;
            _coverColor = _cover.color;
            Apply();
        }

        void Update()
        {
            bool show = _talk.IsPlaying;
            float target = show ? 1f : 0f;
            if (_portraitShown == target && _coverShown == target) return;
            _portraitShown = Mathf.MoveTowards(_portraitShown, target, Time.deltaTime / (show ? _appearSeconds : _disappearSeconds));
            _coverShown = Mathf.MoveTowards(_coverShown, target, Time.deltaTime / (show ? _coverSeconds : _disappearSeconds));
            Apply();
        }

        /// <summary>
        /// 나타난 정도를 두 그림에 칠한다. 하나도 나타나지 않은 그림은 그리지 않는다.
        /// _portraitShown, _coverShown과 씬에 저장된 두 그림의 색을 사용하며, 두 그림의 색과 보이는지를 바꾼다.
        /// </summary>
        private void Apply()
        {
            Paint(_portrait, _portraitColor, Mathf.SmoothStep(0f, 1f, _portraitShown));
            Paint(_cover, _coverColor, Mathf.SmoothStep(0f, 1f, _coverShown));
        }

        /// <summary>
        /// 그림 하나를 원래 색에 진하기를 곱해 칠한다.
        /// target, color(다 나타났을 때의 색), alpha(0~1)를 사용하며, target의 색과 보이는지를 바꾼다.
        /// </summary>
        private static void Paint(SpriteRenderer target, Color color, float alpha)
        {
            color.a *= alpha;
            target.color = color;
            target.enabled = alpha > 0f;
        }
    }
}
