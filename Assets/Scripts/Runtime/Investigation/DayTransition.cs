using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>신원 확인 결과를 보여 주고, 업무 종료 시 게시판에 이름을 남긴 뒤 다음 날의 수사실을 연다.</summary>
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
        [SerializeField, Min(.01f)] private float _cutSeconds = .19f;
        [SerializeField, Min(.01f)] private float _focusSeconds = .68f;
        [SerializeField, Min(0f)] private float _nameHoldSeconds = 1.15f;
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
            if (result.Matched) _board.Record(result.Day, result.AllConfirmed);
            yield return _confirmation.Show(result, seconds);
            _cover.blocksRaycasts = false;
        }

        /// <summary>업무 종료를 한 번만 받아 게시판으로 시점을 옮기고 다음 날로 넘어간다.</summary>
        internal void Begin()
        {
            if (_cover.blocksRaycasts) return;
            LockInput();
            StartCoroutine(Leave());
        }

        /// <summary>마지막 이름을 고쳐 쓰고 조명을 끈다. 암전 뒤에만 달력과 저장을 넘기고 수사실을 다시 연다.</summary>
        private IEnumerator Leave()
        {
            // 책상과 게시판 사이의 장애물을 통과하는 모습은 암전으로 가린다.
            yield return Fade(0f, 1f, _cutSeconds);
            for (float t = 0f; t < 1f; t += PauseClock.DeltaTime / _focusSeconds)
            {
                _board.Focus(t);
                _cover.alpha = Mathf.SmoothStep(1f, 0f, t * 2f);
                yield return null;
            }
            _board.Focus(1f);
            _cover.alpha = 0f;
            yield return _board.WriteName();
            for (float t = 0f; t < _nameHoldSeconds; t += PauseClock.DeltaTime) yield return null;

            _board.LightsOut();
            GameSound.Play(SoundCue.ScopeReset, _switchVolume);
            GameSound.HushLoops(0f, _darkSeconds);
            yield return Fade(.62f, 1f, _darkSeconds);
            yield return null;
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
