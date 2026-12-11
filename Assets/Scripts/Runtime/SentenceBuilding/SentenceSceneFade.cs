using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기 씬의 화면 덮개. 앞 씬에서 어두운 화면으로 넘어왔으면 어둠에서 밝아지고, 다음 씬으로 넘어갈 때는 화면 전환의 어두운 정도를 따른다.
    /// 덮개가 조금이라도 보이는 동안에는 아래 조작을 막는다. 밝아지는 시간은 화면 전환의 어두워지는 시간과 같다.
    /// </summary>
    public class SentenceSceneFade : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("다음 씬으로 넘어가는 화면 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("화면 전체를 덮는 검은 그림")]
        [SerializeField] private Image _cover;

        private float _alpha;

        void Awake()
        {
            _alpha = SceneTransition.ConsumeArrival(out _) ? 1f : 0f;
            Apply();
        }

        void Update()
        {
            _alpha = _transition.IsLoading ? _transition.Fade : Mathf.MoveTowards(_alpha, 0f, Time.deltaTime / _transition.FadeSeconds);
            Apply();
        }

        /// <summary>
        /// 덮개 투명도를 화면에 적용하고, 보이는 동안만 클릭을 막는다.
        /// _alpha를 사용하며, 덮개 색과 클릭 막기 여부를 바꾼다.
        /// </summary>
        private void Apply()
        {
            Color color = _cover.color;
            color.a = _alpha;
            _cover.color = color;
            _cover.raycastTarget = _alpha > 0f;
        }
    }
}
