using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>대사 실행 지점과 사건 시작일 기준 날짜 차이, 자정 이후 분을 보관한다.</summary>
    [Serializable]
    public struct CaseClockNode
    {
        [SerializeField] private string _point;
        [SerializeField] private int _dayOffset;
        [SerializeField] private int _minutes;

        public string Point => _point;

        /// <summary>대사 지점 point에 시작일 start 기준으로 일시 value를 저장한다.</summary>
        public CaseClockNode(string point, DateTime start, DateTime value)
        {
            _point = point;
            _dayOffset = (value.Date - start.Date).Days;
            _minutes = value.Hour * 60 + value.Minute;
        }

        /// <summary>시작 일시 start를 기준으로 이 대사 지점의 일시를 반환한다.</summary>
        public DateTime At(DateTime start) => CaseSchedule.Resolve(start, _dayOffset, _minutes);
    }

    /// <summary>번역 문구와 무관하게 도표와 게임에서 같은 대사를 가리키는 연결 이름이다.</summary>
    public static class ClockCue
    {
        public const string LENS = "handover.lens";
        public const string FINISH = "handover.finish";
        public const string REPORT = "dispatch.report";
        public const string CHECK = "dispatch.check";
        public const string AGREE = "dispatch.agree";
        public const string STANDBY = "dispatch.standby";
        public const string RECONSIDER = "dispatch.reconsider";
        public const string ORDER = "field.order";
        public const string ACKNOWLEDGE = "field.acknowledge";
        public const string SENT = "dispatch.sent";
        public const string SEARCH = "dispatch.search";
        public const string FOUND = "dispatch.found";
        public const string AUTOPSY = "dispatch.autopsy";
        public const string EMPTY = "dispatch.empty";
        public const string RETRY = "dispatch.retry";
        public const string REMOVED = "dispatch.removed";

        /// <summary>인계 순번 index로 강연수의 수신 지점을 반환한다.</summary>
        public static string Message(int index) => "handover.message." + index;

        /// <summary>인계 순번 index로 수사관의 답장 지점을 반환한다.</summary>
        public static string Answer(int index) => "handover.answer." + index;

        /// <summary>문서 id에 대응하는 첫 연락 지점을 반환한다.</summary>
        public static string Offer(string id) => id + ".offer";

        /// <summary>문서 id에 대응하는 수신 완료 지점을 반환한다.</summary>
        public static string Saved(string id) => id + ".saved";

        /// <summary>문서 id에 대응하는 거절 지점을 반환한다.</summary>
        public static string Rejected(string id) => id + ".rejected";

        /// <summary>문서 id에 대응하는 다시 받기 지점을 반환한다.</summary>
        public static string Reopen(string id) => id + ".reopen";
    }
}
