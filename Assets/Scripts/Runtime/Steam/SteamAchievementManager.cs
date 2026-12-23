#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
#define STEAM_WINDOWS
#endif
using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;

namespace EyeMaze
{
    public sealed class SteamAchievementManager : MonoBehaviour
    {
#if STEAM_WINDOWS
        private const float RETRY_SECONDS = 30f;
        private static SteamAchievementManager _instance;

        private readonly HashSet<string> _known = new HashSet<string>();
        private readonly HashSet<string> _pending = new HashSet<string>();
        private readonly List<string> _batch = new List<string>();
        private SteamAchievementSettings _settings;
        private IntPtr _stats;
        private int _pipe;
        private float _retryAt;
        private bool _saving;

        /// <summary>설정 자산의 앱 번호로 Steam을 시작하고 일치하는 앱에서만 플래그 감시를 등록한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SteamAchievementSettings settings = Resources.Load<SteamAchievementSettings>("SteamAchievements");
            if (!settings || settings.AppId == 0 || IntPtr.Size != 8) return;

            bool initialized = false;
            try
            {
                byte[] error = new byte[1024];
                if (SteamApi.Init(error) != 0)
                {
                    Debug.LogWarning($"[Steam] 초기화 실패 {Encoding.UTF8.GetString(error).TrimEnd('\0')}");
                    return;
                }

                initialized = true;
                IntPtr utils = SteamApi.GetUtils();
                uint actual = utils == IntPtr.Zero ? 0 : SteamApi.GetAppId(utils);
                IntPtr stats = SteamApi.GetStats();
                int pipe = SteamApi.GetPipe();
                if (actual != settings.AppId || stats == IntPtr.Zero || pipe == 0)
                {
                    Debug.LogWarning($"[Steam] 업적 연결 실패 (설정 {settings.AppId}, 실행 {actual})");
                    return;
                }

                SteamApi.InitDispatch();
                GameObject host = new GameObject(nameof(SteamAchievementManager));
                DontDestroyOnLoad(host);
                _instance = host.AddComponent<SteamAchievementManager>();
                _instance._settings = settings;
                _instance._stats = stats;
                _instance._pipe = pipe;
                Flags.Changed += settings.ApplyFlags;
                Debug.Log($"[Steam] 연결됨 {actual}");
                settings.ApplyFlags();
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
            {
                Debug.LogWarning($"[Steam] SDK 로드 실패 {e.Message}");
            }
            finally
            {
                if (initialized && !_instance) SteamApi.Shutdown();
            }
        }

        void Update()
        {
            if (_instance != this) return;

            SteamApi.RunFrame(_pipe);
            while (SteamApi.Next(_pipe, out SteamApi.Callback message))
            {
                try
                {
                    int? result = message.StoredResult(_settings.AppId);
                    if (!_saving || !result.HasValue) continue;

                    _saving = false;
                    if (result.Value == 1)
                    {
                        Debug.Log($"[Steam] 저장 완료 {string.Join(", ", _batch)}");
                        _batch.Clear();
                        _retryAt = 0;
                    }
                    else
                    {
                        ScheduleRetry(result.Value);
                    }
                }
                finally
                {
                    SteamApi.Release(_pipe);
                }
            }

            Flush();
        }

        /// <summary>대기 중인 API 이름을 Steam에 적용하고 저장 요청 상태를 갱신한다.</summary>
        private void Flush()
        {
            if (_saving || Time.realtimeSinceStartup < _retryAt) return;

            if (_batch.Count == 0)
            {
                if (_pending.Count == 0) return;
                _batch.AddRange(_pending);
                _pending.Clear();
            }

            for (int i = _batch.Count - 1; i >= 0; i--)
            {
                string name = _batch[i];
                if (SteamApi.SetAchievement(_stats, name)) continue;
                Debug.LogWarning($"[Steam] 업적 적용 실패 {name}");
                _known.Remove(name);
                _batch.RemoveAt(i);
            }

            if (_batch.Count == 0) return;

            _saving = SteamApi.StoreStats(_stats);
            if (!_saving) ScheduleRetry(0);
        }

        /// <summary>실패 코드를 로그에 남기고 다음 저장 시각을 늦춘다.</summary>
        private void ScheduleRetry(int result)
        {
            _retryAt = Time.realtimeSinceStartup + RETRY_SECONDS;
            Debug.LogWarning($"[Steam] 저장 실패 ({result}), 재시도 예정 {string.Join(", ", _batch)}");
        }

        void OnDestroy()
        {
            if (_instance != this) return;

            Flags.Changed -= _settings.ApplyFlags;
            Flush();
            _instance = null;
            SteamApi.Shutdown();
        }
#endif

        /// <summary>업적 API 이름을 받아 이미 달성했거나 요청을 접수했으면 true를 반환한다. 실제 저장은 비동기다.</summary>
        public static bool Unlock(string apiName)
        {
#if STEAM_WINDOWS
            if (!_instance || string.IsNullOrWhiteSpace(apiName)) return false;
            if (_instance._known.Contains(apiName)) return true;
            if (!SteamApi.GetAchievement(_instance._stats, apiName, out byte achieved))
            {
                Debug.LogWarning($"[Steam] 업적 조회 실패 {apiName}");
                return false;
            }

            _instance._known.Add(apiName);
            if (achieved == 0)
                _instance._pending.Add(apiName);
            return true;
#else
            return false;
#endif
        }
    }
}
