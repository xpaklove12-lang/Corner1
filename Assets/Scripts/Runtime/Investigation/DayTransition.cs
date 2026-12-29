using System.Collections;

using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>하루를 마치면 화면을 어둡게 하고 다음 날짜를 보여 준 뒤 수사실을 다음 날로 다시 연다. 제목 화면에서 들어올 때도 검은 화면에서 서서히 밝힌다.</summary>
    // 다른 조작보다 먼저 실행해 화면이 바뀌는 동안의 키 입력을 막는다.
    [DefaultExecutionOrder(-100)]
    public sealed class DayTransition : MonoBehaviour
    {
        // 앞 날이나 제목 화면에서 검은 화면으로 넘어왔는지. 새로 열린 씬이 읽고 끈다.
        private static bool _arriving;

        [Header("화면")]
        [SerializeField] private CaseCalendar _calendar;
        [Tooltip("화면 전체를 덮는 검은 그림")]
        [SerializeField] private CanvasGroup _cover;
        [SerializeField] private TMP_Text _date;

        [Header("연출 시간")]
        [SerializeField, Min(0.01f)] private float _darkSeconds = 0.9f;
        [SerializeField, Min(0.01f)] private float _dateFadeSeconds = 0.6f;
        [SerializeField, Min(0f)] private float _dateHoldSeconds = 1.6f;
        [SerializeField, Min(0.01f)] private float _brightSeconds = 1.2f;

        /// <summary>에디터에서 재생할 때마다 넘어온 표시를 끈다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _arriving = false;

        void Awake()
        {
            _arriving |= SceneTransition.ConsumeArrival(out _);
            _date.alpha = 0f;
            _cover.alpha = _arriving ? 1f : 0f;
            _cover.blocksRaycasts = _arriving;
        }

        void Start()
        {
            if (!_arriving) return;
            _arriving = false;
            StartCoroutine(Arrive());
        }

        void Update()
        {
            if (_cover.blocksRaycasts) OptionsWindow.ConsumeEscape();
        }

        /// <summary>오늘 일을 마치고 다음 날로 넘어가기 시작한다. 이미 넘어가는 중이면 아무것도 하지 않는다.</summary>
        internal void Begin()
        {
            if (_cover.blocksRaycasts) return;
            _cover.blocksRaycasts = true;
            // 뒤에 가려진 단추나 글 칸이 선택된 채 남아 Enter와 글자를 받지 않게 선택을 푼다.
            EventSystem.current.SetSelectedGameObject(null);
            StartCoroutine(Leave());
        }

        /// <summary>화면을 어둡게 하면서 방 소리를 없애고, 오늘을 다음 날로 넘긴 뒤, 날짜를 보여 주고 지금 씬을 다시 부른다.</summary>
        private IEnumerator Leave()
        {
            // 어두워지는 동안 방 소리를 없앤다. 다음 날 씬이 열리면 새로 깔린 소리가 서서히 올라온다.
            GameSound.HushLoops(0f, _darkSeconds);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _darkSeconds)
            {
                _cover.alpha = t;
                yield return null;
            }
            _cover.alpha = 1f;
            _calendar.Advance();
            // 플래그는 씬을 다시 불러도 남으므로 전날 것을 지운다.
            Flags.ResetAll();
            _date.text = _calendar.Today.TimeAt(CaseStage.Start).Date;
            yield return FadeDate(0f, 1f);
            yield return new WaitForSecondsRealtime(_dateHoldSeconds);
            yield return FadeDate(1f, 0f);
            _arriving = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>새로 열린 수사실을 어둠에서 밝히고 조작을 허용한다.</summary>
        private IEnumerator Arrive()
        {
            // 씬을 불러오느라 길어진 첫 프레임의 시간이 밝아지는 연출을 건너뛰지 않게 한 프레임 쉰다.
            yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _brightSeconds)
            {
                _cover.alpha = 1f - t;
                yield return null;
            }
            _cover.alpha = 0f;
            _cover.blocksRaycasts = false;
        }

        /// <summary>날짜 글의 투명도를 from에서 to로 바꾼다.</summary>
        private IEnumerator FadeDate(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _dateFadeSeconds)
            {
                _date.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            _date.alpha = to;
        }
    }
}
