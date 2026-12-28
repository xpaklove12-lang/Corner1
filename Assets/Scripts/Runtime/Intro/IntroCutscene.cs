using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 게임을 시작하면 나오는 인트로 장면의 흐름. 장면이 끝나거나 플레이어가 건너뛰면 첫 상담 씬을 불러온다.
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("인트로 장면의 순서와 시간")]
        [SerializeField] private StreetIntro _timeline;
        [Tooltip("누르고 있으면 장면을 건너뛰는 입력")]
        [SerializeField] private IntroSkip _skip;
        [Tooltip("다음 씬을 불러오는 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("씬 전환의 어두운 정도를 칠할 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;

        [Header("씬")]
        [Tooltip("인트로 뒤에 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene = "Investigation";

        void Start()
        {
            // 장면이 검은 화면에서 시작하므로 앞 씬에서 넘어온 방식은 읽어서 지우기만 한다.
            SceneTransition.ConsumeArrival(out _);
            PlayMetrics.PrologueBegin();
        }

        void Update()
        {
            _fadeOverlay.color = new Color(0f, 0f, 0f, _transition.Fade);
            if (_transition.IsLoading) return;
            // 마지막 장면에 제목 글이 떠 있어, 끝까지 봤을 때도 서서히 어두워진 뒤 넘어간다.
            if (_timeline.Finished || _skip.Skipped) LoadNext(0f);
        }

        /// <summary>
        /// 첫 상담 씬을 불러오기 시작한다.
        /// fromFade(지금 어두운 정도)와 _nextScene을 사용하며, 씬 전환의 불러오기 상태를 바꾼다.
        /// </summary>
        private void LoadNext(float fromFade)
        {
            _skip.enabled = false;
            PlayMetrics.PrologueEnd();
            _transition.BeginLoad(_nextScene, fromFade, false);
        }
    }
}
