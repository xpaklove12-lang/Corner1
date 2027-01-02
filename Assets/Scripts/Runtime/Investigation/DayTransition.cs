using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>단말의 신원 확인 결과를 보여 주고 업무가 끝나면 다음 날의 수사실을 연다.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class DayTransition : MonoBehaviour
    {
        private static bool _arriving;

        [Header("화면")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseBoard _board;
        [SerializeField] private CanvasGroup _cover;
        [SerializeField] private IdentityConfirmation _confirmation;

        [Header("하루 전환")]
        [Tooltip("마지막 날을 마치면 불러올 씬")]
        [SerializeField] private string _endScene = "Credits";
        [SerializeField, Min(.01f)] private float _cutSeconds = .19f;
        [SerializeField, Min(.01f)] private float _darkSeconds = .9f;
        [SerializeField, Min(.01f)] private float _brightSeconds = 1.2f;
        [SerializeField, Range(0f, 1f)] private float _switchVolume = .55f;

        /// <summary>에디터에서 재생할 때마다 넘어온 표시를 끈다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _arriving = false;

        void Awake()
        {
            bool entering = SceneTransition.ConsumeArrival(out _) || _arriving;
            _cover.alpha = entering ? 1f : 0f;
            _cover.blocksRaycasts = entering;
        }

        void Start()
        {
            if (!_cover.blocksRaycasts) return;
            StartCoroutine(Arrive(_arriving));
            _arriving = false;
        }

        void Update()
        {
            if (_cover.blocksRaycasts) OptionsWindow.ConsumeEscape();
        }

        /// <summary>전환 화면이 입력을 받게 하고 선택된 단추와 이번 프레임의 단축키를 해제한다.</summary>
        private void LockInput()
        {
            _cover.blocksRaycasts = true;
            OptionsWindow.ConsumeEscape();
            EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>단말에 결과 result를 seconds 동안 표시하며 입력을 막고, 일치한 사건만 게시판에 기록한다.</summary>
        internal IEnumerator Confirm(IdentityWindow.Result result, float seconds)
        {
            LockInput();
            yield return _confirmation.Show(result, seconds);
            if (result.Matched) _board.Record(result.Day);
            _cover.blocksRaycasts = false;
        }

        /// <summary>사건 day의 카드에 이름을 적어 게시판에 남긴다.</summary>
        internal void Pin(CaseDay day) => _board.Record(day);

        /// <summary>게시판에 걸린 카드에서 종결 기록과 함께 고친 글을 바꾼다.</summary>
        internal void CorrectBoard() => _board.Correct();

        /// <summary>화면을 amount만큼(1이면 캄캄하게) 가린다. 캄캄해지면 조작을 막고, 다시 다 밝아지면 푼다.</summary>
        internal void Shade(float amount)
        {
            _cover.alpha = amount;
            if (amount >= 1f) LockInput();
            else if (amount <= 0f) _cover.blocksRaycasts = false;
        }

        /// <summary>업무 종료를 한 번만 받아 조작을 잠그고 다음 날 전환을 시작한다.</summary>
        internal void Begin()
        {
            if (_cover.blocksRaycasts) return;
            LockInput();
            StartCoroutine(Leave());
        }

        /// <summary>조명을 끄고 암전 뒤에 달력을 한 번 넘겨 저장한 다음 수사실을 다시 연다. 다음 날이 없으면 저장한 날을 그대로 두고 마지막 씬을 연다.</summary>
        private IEnumerator Leave()
        {
            _board.LightsOut();
            GameSound.Play(SoundCue.ScopeReset, _switchVolume);
            GameSound.HushLoops(0f, _darkSeconds);
            yield return Fade(0f, 1f, _darkSeconds);
            yield return null;
            if (!_calendar.HasNext)
            {
                Flags.ResetAll();
                SceneManager.LoadScene(_endScene);
                yield break;
            }
            _calendar.Advance();
            Flags.ResetAll();
            _arriving = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>새 수사실을 밝히고 조작을 허용한다. nextDay이면 스탠드 소리와 함께 책상을 빠르게 드러낸다.</summary>
        private IEnumerator Arrive(bool nextDay)
        {
            yield return null;
            if (nextDay) GameSound.Play(SoundCue.ScopeReset, _switchVolume);
            yield return Fade(1f, 0f, nextDay ? _cutSeconds : _brightSeconds);
            _cover.blocksRaycasts = false;
        }

        /// <summary>화면 가림막의 불투명도를 seconds 동안 from에서 to까지 바꾼다.</summary>
        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += PauseClock.DeltaTime / seconds)
            {
                _cover.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            _cover.alpha = to;
        }
    }
}
