using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization Locale를 설정창에서 바꾼다.
    /// _languageDropdown의 선택값과 Loc의 현재 언어를 사용하며, Locale 변경을 저장한다.
    /// </summary>
    public class LanguageOption : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textTitlescreenLanguage0;

        [Header("연결")]
        [SerializeField] private TMP_Dropdown _languageDropdown;
        [SerializeField] private TMP_Text _nameLabel;

        private readonly List<Locale> _locales = new List<Locale>();

        private Coroutine _localization;

        /// <summary>초기화된 번역 설정을 사용해 현재 문구를 표시하고 언어 변경을 구독한다.</summary>
        private void BindLanguage()
        {
            _locales.Clear();
            _locales.AddRange(LocalizationSettings.AvailableLocales.Locales);
            _languageDropdown.ClearOptions();
            _languageDropdown.AddOptions(_locales.ConvertAll(locale => locale.LocaleName));
            _languageDropdown.onValueChanged.AddListener(SelectLanguage);
            Loc.LanguageChanged += RefreshSelection;
            RefreshSelection();
        }

        void OnEnable()
        {
            _localization = StartCoroutine(Loc.WhenReady(BindLanguage));
        }

        void OnDisable()
        {
            if (_localization != null) StopCoroutine(_localization);
            _languageDropdown.onValueChanged.RemoveListener(SelectLanguage);
            Loc.LanguageChanged -= RefreshSelection;
        }

        /// <summary>
        /// 선택한 언어를 Unity Localization에 적용한다.
        /// index를 사용하며, Loc.SetLanguage를 호출해 Locale과 저장값을 변경한다.
        /// </summary>
        private void SelectLanguage(int index)
        {
            if (index < 0 || index >= _locales.Count) return;
            if (!Loc.SetLanguage(_locales[index].Identifier.Code)) RefreshSelection();
        }

        /// <summary>
        /// 저장된 Unity Locale에 맞춰 드롭다운 선택을 갱신한다.
        /// Loc.Current를 사용하며, 사용자 입력 이벤트를 발생시키지 않고 선택값을 변경한다.
        /// </summary>
        private void RefreshSelection()
        {
            _nameLabel.text = _textTitlescreenLanguage0.GetLocalizedString();
            int index = _locales.IndexOf(LocalizationSettings.SelectedLocale);
            if (index >= 0) _languageDropdown.SetValueWithoutNotify(index);
        }
    }
}
