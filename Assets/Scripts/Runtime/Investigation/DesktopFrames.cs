using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 사용자가 크기를 바꾼 창의 자리와 크기를 창 이름마다 저장한다. 소리 크기 설정처럼 PlayerPrefs에 남겨 게임을 껐다 이어 해도 쓴다.
    /// </summary>
    internal static class DesktopFrames
    {
        private const string PREF_KEY = "desktop.windows";

        /// <summary>창 하나의 이름과 바탕 화면에 보이는 영역</summary>
        [Serializable]
        private struct Entry
        {
            public string window;
            public float x;
            public float y;
            public float width;
            public float height;
            public bool autoHeight;
        }

        /// <summary>저장하는 내용 전체</summary>
        [Serializable]
        private sealed class Data
        {
            public List<Entry> windows = new List<Entry>();
        }

        /// <summary>
        /// 이름이 window인 창의 저장된 영역을 찾는다. 저장이 없거나 값이 망가졌으면 없는 것으로 본다.
        /// window를 사용하며, area에 저장 영역과 autoHeight에 자동 높이 여부를 넣고 찾았으면 true를 반환한다.
        /// </summary>
        internal static bool TryLoad(string window, out Rect area, out bool autoHeight)
        {
            Entry entry = Read().windows.Find(item => item.window == window);
            autoHeight = entry.autoHeight;
            area = new Rect(entry.x, entry.y, entry.width, entry.height);
            // 숫자가 아닌 값은 비교가 모두 거짓이 되어 함께 걸러진다.
            return entry.width >= 1f && entry.height >= 1f && Mathf.Abs(entry.x) < 1e5f && Mathf.Abs(entry.y) < 1e5f
                && entry.width < 1e5f && entry.height < 1e5f;
        }

        /// <summary>
        /// 이름이 window인 창의 영역 area를 저장한다. 앞에 저장한 값은 바꿔 넣는다.
        /// window와 area, 자동 높이 여부 autoHeight를 PlayerPrefs에 기록한다.
        /// </summary>
        internal static void Store(string window, Rect area, bool autoHeight)
        {
            Data data = Read();
            data.windows.RemoveAll(item => item.window == window);
            data.windows.Add(new Entry { window = window, x = area.x, y = area.y, width = area.width, height = area.height, autoHeight = autoHeight });
            PlayerPrefs.SetString(PREF_KEY, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 새 게임을 시작할 때 저장한 창의 크기를 모두 지운다.
        /// 입력값은 없으며, PlayerPrefs를 바꾼다.
        /// </summary>
        internal static void ResetForNewGame()
        {
            PlayerPrefs.DeleteKey(PREF_KEY);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 저장된 내용을 읽는다. 입력값은 없으며, 저장이 없거나 읽을 수 없으면 빈 내용을 반환한다.
        /// </summary>
        private static Data Read()
        {
            try
            {
                Data data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(PREF_KEY, ""));
                return data?.windows == null ? new Data() : data;
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning("저장된 창 크기를 읽지 못해 처음 크기로 엽니다. " + error.Message);
                return new Data();
            }
        }
    }
}
