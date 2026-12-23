using System;

using UnityEngine;

namespace EyeMaze
{
    public sealed class SteamAchievementSettings : ScriptableObject
    {
        [Serializable]
        private sealed class Binding
        {
            [Header("플래그와 업적")]
            [SerializeField] private string _flag = "";
            [SerializeField] private string _apiName = "";

            /// <summary>설정한 플래그가 켜져 있으면 연결된 API 이름으로 업적 해제를 요청한다.</summary>
            public void Apply()
            {
                if (!string.IsNullOrWhiteSpace(_flag) && Flags.IsOn(_flag))
                    SteamAchievementManager.Unlock(_apiName);
            }
        }

        [Header("Steam App ID (0이면 비활성화)")]
        [SerializeField] private uint _appId = 0;

        [Header("자동 해제")]
        [SerializeField] private Binding[] _bindings = Array.Empty<Binding>();

        public uint AppId => _appId;

        /// <summary>현재 플래그 상태를 설정 목록과 대조해 해당 업적들을 요청한다.</summary>
        internal void ApplyFlags()
        {
            foreach (Binding binding in _bindings)
                binding.Apply();
        }
    }
}
