using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 오류, 예외, 단언 실패를 분석용 기록 파일에 넘기는 출력처.
    /// 일반 로그와 경고는 넘기지 않으며, 파일 쓰기는 PlayMetrics가 맡는다.
    /// </summary>
    public class IssueLogSink : ILogSink
    {
        /// <summary>열 것이 없어 아무것도 하지 않는다.</summary>
        public void Open() { }

        /// <summary>
        /// 로그 한 건을 PlayMetrics에 넘긴다.
        /// condition, stackTrace, type을 그대로 전달한다.
        /// </summary>
        public void Write(string condition, string stackTrace, LogType type) => PlayMetrics.LogIssue(type, condition, stackTrace);

        /// <summary>닫을 것이 없어 아무것도 하지 않는다. 파일은 PlayMetrics가 닫는다.</summary>
        public void Close() { }
    }
}
