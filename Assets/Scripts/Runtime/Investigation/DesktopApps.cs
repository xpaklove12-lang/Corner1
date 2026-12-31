using System;

namespace EyeMaze
{
    /// <summary>날마다 골라 켜는 바탕 화면 추가 기능. 메신저, 수사 사진, 신원 확인, 사건 기록은 늘 있으므로 넣지 않는다.</summary>
    [Flags]
    public enum DesktopApps
    {
        None = 0,
        PhoneBook = 1 << 0,
        WantedList = 1 << 1,
        Archive = 1 << 2,
        Submission = 1 << 3,
    }
}
