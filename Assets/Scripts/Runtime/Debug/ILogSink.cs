using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// LogManager가 받은 로그를 넘겨받아 어딘가에 남기는 출력처.
    /// 파일, 서버 전송 등을 이 인터페이스로 구현해 LogManager에 붙인다.
    /// </summary>
    public interface ILogSink
    {
        /// <summary>실행 시작 때 한 번 호출된다. 열기에 실패하면 예외를 던져도 된다.</summary>
        void Open();

        /// <summary>로그 한 건을 받는다. 호출 스레드가 메인이 아닐 수 있다.</summary>
        void Write(string condition, string stackTrace, LogType type);

        /// <summary>앱 종료 때 한 번 호출된다.</summary>
        void Close();
    }
}
