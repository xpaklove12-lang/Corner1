#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System;
using System.Runtime.InteropServices;

namespace EyeMaze
{
    internal static class SteamApi
    {
        private const string LIBRARY = "steam_api64";

        [StructLayout(LayoutKind.Sequential)]
        internal struct Callback
        {
            private int _user;
            private int _type;
            private IntPtr _data;
            private int _size;

            /// <summary>앱 번호와 메시지 형식을 확인하고 해당 앱의 통계 저장 결과만 반환한다.</summary>
            internal int? StoredResult(uint appId)
            {
                if (_type != 1102 || _size < 12 || Marshal.ReadInt64(_data) != appId)
                    return null;

                return Marshal.ReadInt32(_data, 8);
            }
        }

        /// <summary>오류 버퍼를 받아 Steam을 초기화하고 결과 코드를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_InitFlat", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Init([Out] byte[] error);

        /// <summary>현재 Steam 연결을 종료하고 자원을 해제한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_Shutdown", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Shutdown();

        /// <summary>현재 Steam 유틸리티 인터페이스 주소를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_SteamUtils_v011", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr GetUtils();

        /// <summary>유틸리티 주소로 실행 중인 앱 번호를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ISteamUtils_GetAppID", CallingConvention = CallingConvention.Cdecl)]
        internal static extern uint GetAppId(IntPtr utils);

        /// <summary>현재 사용자의 통계 인터페이스 주소를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_SteamUserStats_v013", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr GetStats();

        /// <summary>통계 주소와 업적 이름으로 달성 상태를 채우고 조회 성공 여부를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ISteamUserStats_GetAchievement", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool GetAchievement(IntPtr stats, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, out byte achieved);

        /// <summary>통계 주소와 이름으로 업적을 해제하고 적용 여부를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ISteamUserStats_SetAchievement", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SetAchievement(IntPtr stats, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

        /// <summary>통계 주소로 저장을 요청하고 접수 여부를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ISteamUserStats_StoreStats", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool StoreStats(IntPtr stats);

        /// <summary>현재 연결의 수동 콜백 처리를 준비한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ManualDispatch_Init", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void InitDispatch();

        /// <summary>현재 연결의 콜백 파이프 번호를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_GetHSteamPipe", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int GetPipe();

        /// <summary>파이프 번호를 받아 대기 중인 콜백을 갱신한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ManualDispatch_RunFrame", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void RunFrame(int pipe);

        /// <summary>파이프의 다음 메시지를 채우고 수신 여부를 반환한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ManualDispatch_GetNextCallback", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool Next(int pipe, out Callback message);

        /// <summary>파이프에서 직전에 받은 메시지의 메모리를 해제한다.</summary>
        [DllImport(LIBRARY, EntryPoint = "SteamAPI_ManualDispatch_FreeLastCallback", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Release(int pipe);
    }
}
#endif
