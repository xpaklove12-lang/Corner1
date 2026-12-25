using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 옵션 창의 소리 크기 한 줄. 슬라이더 값을 소리 크기로 넘기고, 이름과 크기(0~100)를 글로 보인다.
    /// 슬라이더는 정수 단계이고, 한 단계가 최대값에 대한 비율만큼의 크기다.
    /// </summary>
    public class VolumeOption : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("크기를 고르는 슬라이더. Whole Numbers를 켜고 최소 0, 최대는 단계 수로 둔다")]
        [SerializeField] private Slider _slider;
        [Tooltip("소리 종류 이름을 넣을 글")]
        [SerializeField] private TMP_Text _nameLabel;
        [Tooltip("지금 크기(0~100)를 넣을 글")]
        [SerializeField] private TMP_Text _valueLabel;

        [Header("소리")]
        [Tooltip("이 줄이 조절하는 소리 종류")]
        [SerializeField] private SoundChannel _channel;

        [Header("글")]
        [Tooltip("소리 종류 이름")]
        [SerializeField] private LocalizedString _nameText;

        private Coroutine _localization;

        /// <summary>초기화된 번역 설정을 사용해 현재 문구를 표시하고 언어 변경을 구독한다.</summary>
        private void BindLanguage()
        {
            Loc.LanguageChanged += RefreshName;
            RefreshName();
        }

        void OnEnable()
        {
            _localization = StartCoroutine(Loc.WhenReady(BindLanguage));
            _slider.SetValueWithoutNotify(Mathf.Round(SoundVolume.Get(_channel) * _slider.maxValue));
            RefreshValue();
            _slider.onValueChanged.AddListener(ChangeVolume);
        }

        void OnDisable()
        {
            if (_localization != null) StopCoroutine(_localization);
            Loc.LanguageChanged -= RefreshName;
            _slider.onValueChanged.RemoveListener(ChangeVolume);
        }

        /// <summary>
        /// 슬라이더 값을 소리 크기로 넘기고 크기 글을 고친다.
        /// value와 슬라이더 최대값을 사용하며, 소리 크기와 _valueLabel을 바꾼다.
        /// </summary>
        private void ChangeVolume(float value)
        {
            SoundVolume.Set(_channel, value / _slider.maxValue);
            RefreshValue();
        }

        /// <summary>
        /// 지금 슬라이더 값을 0~100 크기 글로 보인다.
        /// _slider를 사용하며, _valueLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshValue()
        {
            _valueLabel.text = Mathf.RoundToInt(_slider.normalizedValue * 100f).ToString();
        }

        /// <summary>
        /// 소리 종류 이름을 현재 언어로 넣는다.
        /// _nameText를 사용하며, _nameLabel의 글을 바꾼다.
        /// </summary>
        private void RefreshName()
        {
            _nameLabel.text = _nameText.GetLocalizedString();
        }
    }
}
