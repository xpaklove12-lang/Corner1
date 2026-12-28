using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>하루에 맡은 눈마다 이름과 진행 단계를 단추로 보여 주고, 누른 눈으로 바꾼다. 눈이 하나인 날에는 보이지 않는다.</summary>
    public sealed class CaseTabs : MonoBehaviour
    {
        /// <summary>눈 하나를 고르는 단추와 글, 선택 표시</summary>
        [Serializable]
        private sealed class Tab
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private GameObject _mark;
            private LocalizedString _stage;

            /// <summary>눈이 없는 단추를 숨긴다.</summary>
            internal void Hide() => _button.gameObject.SetActive(false);

            /// <summary>이름 name과 단계 문구 key stage를 적고, 고른 눈인지 chosen과 누를 수 있는지 usable에 맞춰 모양을 바꾼다. 글은 단계가 바뀔 때만 다시 적는다.</summary>
            internal void Show(string name, LocalizedString stage, bool chosen, bool usable, Color plain, Color picked)
            {
                _button.gameObject.SetActive(true);
                _button.interactable = usable || chosen;
                _mark.SetActive(chosen);
                Color color = chosen ? picked : plain;
                color.a = usable || chosen ? 1f : .45f;
                _label.color = color;
                if (_stage == stage) return;
                _stage = stage;
                _label.text = name + "  ·  " + stage.GetLocalizedString();
            }

            /// <summary>언어가 바뀌면 다음 표시 때 글을 다시 적게 한다.</summary>
            internal void Forget() => _stage = null;
        }

        [Header("눈 고르기")]
        [SerializeField] private CaseSwitch _switch;
        [Tooltip("수사 사진 창에서만 연결한다. 공유 지도 대조 중에는 사진 주인의 탭을 강조한다.")]
        [SerializeField] private PhotoInvestigation _photos;
        [Tooltip("그날의 눈 순서대로 놓은 단추")]
        [SerializeField] private Tab[] _tabs;
        [SerializeField] private Color _plainText = Color.black;
        [SerializeField] private Color _pickedText = Color.white;
        [Tooltip("옵토그래퍼의 단추처럼 바탕 화면의 단추 소리가 나지 않는 곳이면 켠다")]
        [SerializeField] private bool _playsSound;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshLanguage;
            RefreshLanguage();
        }

        void OnDisable() => Loc.LanguageChanged -= RefreshLanguage;

        void LateUpdate() => Refresh();

        /// <summary>눈 번호 index의 단추를 누르면 그 눈으로 바꾼다. Enter에 다시 눌리지 않게 단추 선택을 푼다.</summary>
        public void Press(int index)
        {
            EventSystem.current.SetSelectedGameObject(null);
            if (_playsSound) GameSound.Play(SoundCue.ScopeRingPick);
            _switch.Select(index);
        }

        /// <summary>모든 단추의 글을 현재 언어로 다시 적는다.</summary>
        private void RefreshLanguage()
        {
            foreach (Tab tab in _tabs) tab.Forget();
            Refresh();
        }

        /// <summary>눈의 수와 단계, 바꿀 수 있는지를 읽어 단추를 갱신한다.</summary>
        private void Refresh()
        {
            int count = _switch.Count;
            bool usable = count > 1 && !_switch.Locked;
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (count > 1 && i < count)
                {
                    bool chosen = _photos != null ? _photos.ShowsCase(i) : i == _switch.Index;
                    _tabs[i].Show(_switch.NameOf(i), _switch.StageOf(i), chosen, usable, _plainText, _pickedText);
                }
                else _tabs[i].Hide();
            }
        }
    }
}
