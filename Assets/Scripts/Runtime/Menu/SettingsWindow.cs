using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 언어, 소리 크기, 전체화면, 해상도를 바꾸는 설정 창.
    /// 열 때 지금 값으로 칸을 채우고, 칸을 바꾸면 바로 적용한다. "돌아가기"나 Esc로 닫는다.
    /// </summary>
    public class SettingsWindow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("켜고 끄는 설정 창. 처음에는 꺼 둔다")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Dropdown _languageDropdown;
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private Toggle _fullscreenToggle;
        [SerializeField] private Dropdown _resolutionDropdown;
        [SerializeField] private Button _backButton;

        private readonly List<string> _languageCodes = new List<string>();
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private Action _onClose;
        // 칸을 채우는 동안 바뀜 알림을 적용으로 받지 않는다.
        private bool _filling;

        /// <summary>설정 창이 떠 있는지</summary>
        public bool IsOpen => _window.activeSelf;

        void Awake()
        {
            _languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            _fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            _resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            _backButton.onClick.AddListener(Close);
        }

        void Update()
        {
            if (!IsOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        /// <summary>
        /// 지금 설정값으로 칸을 채우고 창을 띄운다.
        /// onClose(닫힐 때 부를 일)를 사용하며, 창 표시와 각 칸의 값을 바꾼다.
        /// </summary>
        public void Open(Action onClose)
        {
            _onClose = onClose;
            _filling = true;
            FillLanguages();
            _volumeSlider.value = PlayerOptions.MasterVolume;
            _fullscreenToggle.isOn = Screen.fullScreenMode != FullScreenMode.Windowed;
            FillResolutions();
            _filling = false;
            _window.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_languageDropdown.gameObject);
        }

        /// <summary>
        /// 창을 닫고 열 때 받은 일을 부른다.
        /// 입력값은 없으며, 창 표시와 닫힐 때 부를 일을 바꾼다.
        /// </summary>
        public void Close()
        {
            if (!IsOpen) return;
            _window.SetActive(false);
            Action onClose = _onClose;
            _onClose = null;
            onClose?.Invoke();
        }

        /// <summary>
        /// 언어 목록의 이름으로 언어 칸을 채우고 지금 언어를 고른다.
        /// Loc의 언어 설정과 지금 언어를 사용하며, _languageCodes와 언어 칸을 바꾼다.
        /// </summary>
        private void FillLanguages()
        {
            _languageCodes.Clear();
            var options = new List<string>();
            foreach (LocConfig.Language language in Loc.Config.Languages)
            {
                _languageCodes.Add(language.Code);
                options.Add(language.Name);
            }
            _languageDropdown.ClearOptions();
            _languageDropdown.AddOptions(options);
            _languageDropdown.SetValueWithoutNotify(Mathf.Max(0, _languageCodes.IndexOf(Loc.Current)));
        }

        /// <summary>
        /// 모니터가 지원하는 해상도를 크기별로 하나씩 칸에 채우고 지금 크기를 고른다.
        /// Screen.resolutions와 지금 창 크기를 사용하며, _resolutions와 해상도 칸을 바꾼다.
        /// </summary>
        private void FillResolutions()
        {
            _resolutions.Clear();
            var options = new List<string>();
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (_resolutions.Contains(size)) continue;
                _resolutions.Add(size);
                options.Add($"{r.width} x {r.height}");
            }
            _resolutionDropdown.ClearOptions();
            _resolutionDropdown.AddOptions(options);
            int current = _resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
            _resolutionDropdown.SetValueWithoutNotify(current >= 0 ? current : _resolutions.Count - 1);
        }

        /// <summary>
        /// 고른 언어로 바꾸고 저장한다.
        /// index와 _languageCodes를 사용하며, 지금 언어를 바꾼다.
        /// </summary>
        private void OnLanguageChanged(int index)
        {
            if (_filling) return;
            Loc.SetLanguage(_languageCodes[index]);
        }

        /// <summary>
        /// 막대 값으로 전체 소리 크기를 바꾼다.
        /// value(0~1)를 사용하며, 전체 음량과 저장값을 바꾼다.
        /// </summary>
        private void OnVolumeChanged(float value)
        {
            if (_filling) return;
            PlayerOptions.SetMasterVolume(value);
        }

        /// <summary>
        /// 전체화면을 켜고 끈다.
        /// on을 사용하며, 화면 모드를 바꾼다.
        /// </summary>
        private void OnFullscreenChanged(bool on)
        {
            if (_filling) return;
            PlayerOptions.SetFullscreen(on);
        }

        /// <summary>
        /// 고른 해상도로 바꾼다.
        /// index와 _resolutions를 사용하며, 화면 해상도를 바꾼다.
        /// </summary>
        private void OnResolutionChanged(int index)
        {
            if (_filling) return;
            Vector2Int size = _resolutions[index];
            PlayerOptions.SetResolution(size.x, size.y);
        }
    }
}
