using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 게임을 시작하면 나오는 인트로 장면의 흐름. 장면이 끝나거나 플레이어가 건너뛰면 첫 상담 씬을 불러온다.
    /// 첫 누름에는 건너뛰기 안내를 보이고, 안내가 떠 있는 동안 다시 누르면 건너뛴다.
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("인트로 장면을 재생하는 타임라인")]
        [SerializeField] private SteppedTimeline _timeline;
        [Tooltip("다음 씬을 불러오는 씬 전환")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("씬 전환의 어두운 정도를 칠할 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;
        [Tooltip("건너뛰기 안내 글")]
        [SerializeField] private TMP_Text _skipLabel;

        [Header("씬")]
        [Tooltip("인트로 뒤에 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene = "FacilityCall";

        [Header("건너뛰기")]
        [Tooltip("건너뛰기 안내가 떠 있는 시간(초). 이 동안 다시 누르면 건너뛴다")]
        [SerializeField, Min(0.1f)] private float _skipHintSeconds = 2.5f;
        [Tooltip("건너뛰기 안내 글")]
        [SerializeField, SceneText] private string _skipText = "scene.introcutscene.skip.0";

        private float _hintLeft;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshText;
            RefreshText();
            _skipLabel.enabled = false;
        }

        void Start()
        {
            // 장면이 검은 화면에서 시작하므로 앞 씬에서 넘어온 방식은 읽어서 지우기만 한다.
            SceneTransition.ConsumeArrival(out _);
            PlayMetrics.PrologueBegin();
        }

        void OnDisable() => Loc.LanguageChanged -= RefreshText;

        void Update()
        {
            _fadeOverlay.color = new Color(0f, 0f, 0f, _transition.Fade);
            if (_transition.IsLoading) return;
            if (_timeline.Finished)
            {
                // 장면이 검은 화면으로 끝나므로 더 어둡게 하지 않고 바로 넘어간다.
                LoadNext(1f);
                return;
            }

            _hintLeft -= Time.deltaTime;
            if (OpeningMonologue.Pressed())
            {
                if (_hintLeft > 0f)
                {
                    LoadNext(0f);
                    return;
                }
                _hintLeft = _skipHintSeconds;
            }
            _skipLabel.enabled = _hintLeft > 0f;
        }

        /// <summary>
        /// 건너뛰기 안내를 현재 언어로 넣는다.
        /// _skipText를 사용하며, _skipLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshText() => _skipLabel.text = Strings.Scene(_skipText);

        /// <summary>
        /// 안내를 숨기고 첫 상담 씬을 불러오기 시작한다.
        /// fromFade(지금 어두운 정도)와 _nextScene을 사용하며, 씬 전환의 불러오기 상태를 바꾼다.
        /// </summary>
        private void LoadNext(float fromFade)
        {
            _skipLabel.enabled = false;
            PlayMetrics.PrologueEnd();
            _transition.BeginLoad(_nextScene, fromFade, false);
        }
    }
}
