using System;

using UnityEngine;

namespace EyeMaze
{
    public enum CaseStage { Start, FirstReading, Dispatch, Discovery, AutopsyReceived }

    /// <summary>사건 시작일을 기준으로 각 진행 단계의 날짜 차이와 시각을 보관한다.</summary>
    [Serializable]
    public struct CaseSchedule
    {
        [Serializable]
        private struct Stamp
        {
            [SerializeField, Min(0), InspectorName("시작일 이후 일수")] private int _dayOffset;
            [SerializeField, Range(0, 23)] private int _hour;
            [SerializeField, Range(0, 59)] private int _minute;

            /// <summary>시작 일시 start에 대한 단계 일시 value의 날짜 차이와 시·분을 저장한다.</summary>
            internal Stamp(DateTime start, DateTime value)
            {
                _dayOffset = (value.Date - start.Date).Days;
                _hour = value.Hour;
                _minute = value.Minute;
            }

            /// <summary>시작 일시 start에 저장한 날짜 차이와 시·분을 적용한 일시를 반환한다.</summary>
            internal DateTime At(DateTime start) =>
                Resolve(start, _dayOffset, Mathf.Clamp(_hour, 0, 23) * 60 + Mathf.Clamp(_minute, 0, 59));
        }

        [SerializeField, InspectorName("첫 판독")] private Stamp _firstReading;
        [SerializeField, InspectorName("파견")] private Stamp _dispatch;
        [SerializeField, InspectorName("시신 발견")] private Stamp _discovery;
        [SerializeField, InspectorName("검안 정보 수신")] private Stamp _autopsyReceived;

        /// <summary>시작일 start에서 dayOffset일 떨어진 날짜와 자정 이후 minutes분을 달력 범위 안의 일시로 반환한다.</summary>
        internal static DateTime Resolve(DateTime start, int dayOffset, int minutes)
        {
            DateTime date = start.Date;
            int days = Mathf.Clamp(dayOffset, (DateTime.MinValue - date).Days, (DateTime.MaxValue - date).Days);
            return date.AddDays(days).AddMinutes(minutes);
        }

        /// <summary>시작 일시 start와 단계 stage로 해당 사건에 설정된 날짜와 시각을 반환한다.</summary>
        public DateTime At(DateTime start, CaseStage stage)
        {
            return stage switch
            {
                CaseStage.FirstReading => _firstReading.At(start),
                CaseStage.Dispatch => _dispatch.At(start),
                CaseStage.Discovery => _discovery.At(start),
                CaseStage.AutopsyReceived => _autopsyReceived.At(start),
                _ => start
            };
        }

        /// <summary>시작 일시 start를 기준으로 단계 stage의 일시만 value로 바꾸고 다른 단계는 유지한다.</summary>
        public void Set(CaseStage stage, DateTime start, DateTime value)
        {
            var stamp = new Stamp(start, value);
            switch (stage)
            {
                case CaseStage.FirstReading: _firstReading = stamp; break;
                case CaseStage.Dispatch: _dispatch = stamp; break;
                case CaseStage.Discovery: _discovery = stamp; break;
                case CaseStage.AutopsyReceived: _autopsyReceived = stamp; break;
            }
        }
    }
}
