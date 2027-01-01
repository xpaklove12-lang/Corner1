using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>기록 창에서 메모 저장 알림과 CCTV 차단에 쓰는 시간을 정한다.</summary>
    [Serializable]
    internal sealed class FoundationExitTiming
    {
        [Header("판독실과 퇴실 인증")]
        [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.1f;
        [SerializeField, Min(1f)] private float _captureSeconds = 8f;

        [Header("괴이 수첩")]
        [SerializeField, Min(540f)] private float _notebookWidth = 660f;

        internal float NotebookWidth => _notebookWidth;
        internal float NoticeSeconds => _noticeSeconds;
        internal float CaptureSeconds => _captureSeconds;
    }
}
