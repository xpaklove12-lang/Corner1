using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>옵션 창에서 고르는 화면 모드. 옵션 창에 보이는 순서와 같다.</summary>
    public enum DisplayMode
    {
        Windowed,
        Borderless,
        Fullscreen,
    }

    /// <summary>
    /// 화면 모드와 해상도를 맡는다. 고른 값은 PlayerPrefs에 저장하고 첫 씬이 열리기 전에 다시 적용한다. 수직 동기화는 늘 켠다.
    /// 한 번도 고르지 않은 화면 모드와 해상도는 Unity가 정한 값을 그대로 둔다. 편집기에서는 프로젝트 설정이 바뀌지 않게 저장만 한다.
    /// </summary>
    public static class DisplaySettings
    {
        private const string PREF_MODE = "EyeMaze.Display.Mode";
        private const string PREF_WIDTH = "EyeMaze.Display.Width";
        private const string PREF_HEIGHT = "EyeMaze.Display.Height";

        private static readonly Vector2Int[] Candidates =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1366, 768),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160),
        };

        private static readonly List<Vector2Int> _sizes = new List<Vector2Int>();

        /// <summary>지금 화면 모드. 고른 적이 없으면 지금 화면을 따른다</summary>
        public static DisplayMode Mode => PlayerPrefs.HasKey(PREF_MODE) ? (DisplayMode)PlayerPrefs.GetInt(PREF_MODE) : CurrentMode;

        /// <summary>지금 화면 모드에서 고를 수 있는 해상도. 작은 것부터 놓는다. 테두리 없는 창은 모니터를 채우므로 모니터 크기 하나뿐이다</summary>
        public static IReadOnlyList<Vector2Int> Sizes
        {
            get
            {
                CollectSizes(Mode);
                return _sizes;
            }
        }

        /// <summary>고를 수 있는 해상도 가운데 지금 해상도의 번호. 꼭 맞는 것이 없으면 그보다 작은 것 가운데 가장 큰 것이다</summary>
        public static int SizeIndex => FindSize(new Vector2Int(PlayerPrefs.GetInt(PREF_WIDTH, Screen.width), PlayerPrefs.GetInt(PREF_HEIGHT, Screen.height)));

        private static DisplayMode CurrentMode => Screen.fullScreenMode switch
        {
            FullScreenMode.ExclusiveFullScreen => DisplayMode.Fullscreen,
            FullScreenMode.Windowed => DisplayMode.Windowed,
            _ => DisplayMode.Borderless,
        };

        // 편집기에서는 Display가 Game 창 크기를 내므로 바탕 화면 해상도를 대신 쓴다.
        private static Vector2Int Native => Application.isEditor
            ? new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height)
            : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);

        /// <summary>
        /// 첫 씬이 열리기 전에 수직 동기화를 켜고, 저장된 값이 있으면 화면에 적용한다.
        /// 저장된 화면 모드와 해상도를 사용하며, 화면과 품질 설정의 수직 동기화를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            // 화면을 모니터보다 빨리 그리지 않아 그래픽카드가 쉬지 않고 도는 것을 막는다.
            if (!Application.isEditor) QualitySettings.vSyncCount = 1;
            if (PlayerPrefs.HasKey(PREF_MODE)) ApplySize();
        }

        /// <summary>
        /// 화면 모드를 바꾼다. 창 모드로 가면 제목 줄까지 보이도록 모니터보다 작은 것 가운데 가장 큰 크기로, 나머지는 모니터 크기로 맞춘다.
        /// mode를 사용하며, 저장된 화면 모드와 해상도, 화면을 바꾼다.
        /// </summary>
        public static void SetMode(DisplayMode mode)
        {
            PlayerPrefs.SetInt(PREF_MODE, (int)mode);
            CollectSizes(mode);
            int last = _sizes.Count - 1;
            SaveSize(_sizes[mode == DisplayMode.Windowed ? Mathf.Max(last - 1, 0) : last]);
        }

        /// <summary>
        /// 해상도를 고를 수 있는 목록의 index번째로 바꾼다. 범위를 벗어나면 처음이나 끝으로 맞춘다.
        /// index와 지금 화면 모드를 사용하며, 저장된 해상도와 화면을 바꾼다.
        /// </summary>
        public static void SetSize(int index)
        {
            DisplayMode mode = Mode;
            PlayerPrefs.SetInt(PREF_MODE, (int)mode);
            CollectSizes(mode);
            SaveSize(_sizes[Mathf.Clamp(index, 0, _sizes.Count - 1)]);
        }

        /// <summary>
        /// 고를 수 있는 해상도를 모은다. 모니터보다 작은 것과 모니터 크기를 넣고, 전체 화면에서는 모니터가 보여 줄 수 있는 것만 남긴다.
        /// mode와 모니터 크기를 사용하며, _sizes를 바꾼다.
        /// </summary>
        private static void CollectSizes(DisplayMode mode)
        {
            Vector2Int native = Native;
            _sizes.Clear();
            if (mode != DisplayMode.Borderless)
                foreach (Vector2Int size in Candidates)
                    if (size.x <= native.x && size.y <= native.y && size != native && (mode == DisplayMode.Windowed || IsSupported(size))) _sizes.Add(size);
            _sizes.Add(native);
        }

        /// <summary>모니터가 전체 화면으로 보여 줄 수 있는 크기인지 확인한다. size와 모니터의 해상도 목록을 사용하며, 있으면 true를 반환한다.</summary>
        private static bool IsSupported(Vector2Int size)
        {
            foreach (Resolution resolution in Screen.resolutions)
                if (resolution.width == size.x && resolution.height == size.y) return true;
            return false;
        }

        /// <summary>
        /// 고를 수 있는 해상도에서 size와 같거나 그보다 작은 것 가운데 가장 큰 것을 찾는다.
        /// size와 지금 화면 모드를 사용하며, 목록의 번호를 반환한다.
        /// </summary>
        private static int FindSize(Vector2Int size)
        {
            CollectSizes(Mode);
            for (int i = _sizes.Count - 1; i > 0; i--)
                if (_sizes[i].x <= size.x && _sizes[i].y <= size.y) return i;
            return 0;
        }

        /// <summary>
        /// 해상도 size를 저장하고 화면에 적용한다.
        /// size를 사용하며, 저장된 해상도와 화면을 바꾼다.
        /// </summary>
        private static void SaveSize(Vector2Int size)
        {
            PlayerPrefs.SetInt(PREF_WIDTH, size.x);
            PlayerPrefs.SetInt(PREF_HEIGHT, size.y);
            PlayerPrefs.Save();
            ApplySize();
        }

        /// <summary>
        /// 저장된 화면 모드와 해상도를 화면에 적용한다. 모니터를 바꿔 저장된 크기가 맞지 않으면 고를 수 있는 크기로 맞춘다.
        /// 저장된 값을 사용하며, 화면을 바꾼다.
        /// </summary>
        private static void ApplySize()
        {
            if (Application.isEditor) return;
            Vector2Int size = _sizes[SizeIndex];
            FullScreenMode screenMode = Mode switch
            {
                DisplayMode.Windowed => FullScreenMode.Windowed,
                DisplayMode.Borderless => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.ExclusiveFullScreen,
            };
            Screen.SetResolution(size.x, size.y, screenMode);
        }
    }
}
