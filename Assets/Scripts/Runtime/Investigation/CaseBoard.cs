using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>게시판에 오늘까지의 사건을 걸고 하루를 마칠 때 마지막으로 이름을 찾은 카드에 다가간다.</summary>
    public sealed class CaseBoard : MonoBehaviour
    {
        [Header("게시판")]
        [SerializeField] private CaseCalendar _calendar;
        [Tooltip("날짜 순으로 놓는다. 같은 날의 다른 피해자는 첫 피해자 바로 다음 칸을 쓴다.")]
        [SerializeField] private CaseNameCard[] _cards;
        [SerializeField] private Light[] _lamps;
        private CaseNameCard _last;

        [Header("카드 근접 구도")]
        [SerializeField] private Camera _camera;
        [SerializeField, Range(10f, 70f)] private float _fieldOfView = 30f;
        [Tooltip("화면의 가로와 세로 중 먼저 차는 쪽에 맞춘 카드 비율")]
        [SerializeField, Range(.5f, .95f)] private float _fill = .84f;
        [SerializeField, Min(1f)] private float _startDistanceRatio = 1.24f;

        [Header("필기 연출")]
        [SerializeField, Min(.01f)] private float _strikeSeconds = .28f;
        [SerializeField, Min(.01f)] private float _writeSeconds = 1.2f;
        [SerializeField, Range(0f, 1f)] private float _pencilVolume = .65f;

        void Start()
        {
            int slot = 0;
            foreach (CaseDay day in _calendar.DaysSoFar)
            {
                bool past = day != _calendar.Today;
                _cards[slot++].Show(day, past);
                foreach (CaseDay other in day.Others) _cards[slot++].Show(other, past);
            }
            for (; slot < _cards.Length; slot++) _cards[slot].gameObject.SetActive(false);
        }

        /// <summary>방금 신원이 확정된 사건 day를 기억한다. allConfirmed이고 다음 날이 있으면 마지막 이름은 업무 종료 때 적는다.</summary>
        internal void Record(CaseDay day, bool allConfirmed)
        {
            foreach (CaseNameCard card in _cards)
            {
                if (card.Subject != day) continue;
                _last = card;
                if (!allConfirmed || !_calendar.HasNext) card.Show(day, true);
                return;
            }
        }

        /// <summary>접근 진행률 progress와 마지막 카드의 실제 크기를 사용해 카메라를 정면에 놓고 화면비에 맞게 거리를 맞춘다.</summary>
        internal void Focus(float progress)
        {
            RectTransform card = (RectTransform)_last.transform;
            float width = card.rect.width * card.lossyScale.x;
            float height = card.rect.height * card.lossyScale.y;
            float span = Mathf.Max(height, width / _camera.aspect);
            float distance = span / (2f * _fill * Mathf.Tan(_fieldOfView * .5f * Mathf.Deg2Rad));
            distance *= Mathf.SmoothStep(_startDistanceRatio, 1f, progress);
            _camera.transform.SetPositionAndRotation(card.position - transform.forward * distance, transform.rotation);
            _camera.fieldOfView = _fieldOfView;
        }

        /// <summary>마지막 카드에 설정된 시간 동안 정정선과 이름을 적고, 필기가 끝나면 연필 소리를 멈춘다.</summary>
        internal IEnumerator WriteName()
        {
            GameSound.Play(SoundCue.SurveyWrite, _pencilVolume);
            try
            {
                yield return _last.Write(_strikeSeconds, _writeSeconds);
            }
            finally
            {
                GameSound.Stop(SoundCue.SurveyWrite);
            }
        }

        /// <summary>하루가 끝나면 게시판과 책상을 비추는 스탠드의 불을 끈다. 다음 날에는 씬에 저장한 조명이 켜진다.</summary>
        internal void LightsOut()
        {
            foreach (Light lamp in _lamps) lamp.enabled = false;
        }
    }
}
