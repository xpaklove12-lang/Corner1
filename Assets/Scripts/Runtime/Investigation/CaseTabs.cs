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
            [Tooltip("단추의 가장 넓은 폭과 가장 좁은 폭")]
            [SerializeField] private LayoutElement _size;
            private LocalizedString _stage;
            private float _lastWidth;

            internal float Widest => _size.preferredWidth;
            internal float Narrowest => _size.minWidth;

            /// <summary>눈이 없는 단추를 숨긴다.</summary>
            internal void Hide() => _button.gameObject.SetActive(false);

            /// <summary>name과 stage를 표시하고 chosen과 usable에 맞춰 색을 정한다. 제목 줄에서는 탭 폭에 맞게 단계와 이름을 줄인다.</summary>
            internal void Show(string name, LocalizedString stage, bool chosen, bool usable, Color plain, Color picked, bool inTitle)
            {
                _button.gameObject.SetActive(true);
                _button.interactable = usable || chosen;
                _mark.SetActive(chosen);
                Color color = chosen ? picked : plain;
                color.a = usable || chosen ? 1f : .45f;
                _label.color = color;
                float width = _label.rectTransform.rect.width;
                if (_stage == stage && Mathf.Approximately(_lastWidth, width)) return;
                _stage = stage;
                _lastWidth = width;
                string text = name + "  ·  " + stage.GetLocalizedString();
                _label.text = inTitle ? FitLabel(text, name, width) : text;
            }

            /// <summary>width에 들어가는 전체 문구 text나 이름 name을 반환하고, 둘 다 길면 피해자 번호를 남긴다.</summary>
            private string FitLabel(string text, string name, float width)
            {
                if (_label.GetPreferredValues(text, Mathf.Infinity, Mathf.Infinity).x <= width) return text;
                if (_label.GetPreferredValues(name, Mathf.Infinity, Mathf.Infinity).x <= width) return name;
                int start = name.Length;
                while (start > 0 && char.IsDigit(name[start - 1])) start--;
                return start < name.Length ? name[start..] : name;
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

        [Header("창 제목 줄")]
        [Tooltip("탭과 같은 줄에 있는 창 제목. 창의 제목 줄에 놓은 탭이 아니면 비운다")]
        [SerializeField] private TMP_Text _title;
        [Tooltip("창이 좁아 탭을 줄일 때 제목에 남겨 두는 폭")]
        [SerializeField] private float _titleWidth = 100f;
        [Tooltip("탭과 탭, 제목과 탭 사이의 간격")]
        [SerializeField] private float _gap = 4f;
        private float _titleEnd;

        void Awake()
        {
            if (_title != null) _titleEnd = _title.rectTransform.offsetMax.x;
        }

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

        /// <summary>눈의 수와 단계, 바꿀 수 있는지를 읽어 단추를 갱신한다. 확대 사진에서 단서를 찾는 동안에는 안내를 가리지 않게 모두 숨긴다.</summary>
        private void Refresh()
        {
            int count = _photos != null && _photos.FindingClue ? 0 : _switch.Count;
            bool usable = count > 1 && !_switch.Locked;
            float widest = 0f, narrowest = 0f;
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (count > 1 && i < count)
                {
                    bool chosen = _photos != null ? _photos.ShowsCase(i) : i == _switch.Index;
                    _tabs[i].Show(_switch.NameOf(i), _switch.StageOf(i), chosen, usable, _plainText, _pickedText, _title != null);
                    widest += _tabs[i].Widest + _gap;
                    narrowest += _tabs[i].Narrowest + _gap;
                }
                else _tabs[i].Hide();
            }
            // 창이 아닌 곳에 놓은 탭은 줄일 제목이 없다.
            if (_title != null) FitTitleBar(widest, narrowest);
        }

        /// <summary>
        /// 창 너비에 맞춰 탭 줄의 폭을 가장 넓은 폭 widest와 가장 좁은 폭 narrowest 사이로 정하고, 제목은 탭 앞에서 끝나게 한다.
        /// 두 값이 0이면 탭이 없는 날로 보고 제목의 원래 끝자리를 되돌린다. 넘친 글은 각 글의 줄임 설정이 끝을 줄인다.
        /// </summary>
        private void FitTitleBar(float widest, float narrowest)
        {
            RectTransform row = (RectTransform)transform;
            RectTransform title = _title.rectTransform;
            // 탭은 창에, 제목은 안쪽으로 들어간 제목 표시줄에 붙어 있다.
            RectTransform bar = (RectTransform)title.parent;
            float end = row.anchoredPosition.x - bar.offsetMax.x;
            float room = bar.rect.width + end - title.offsetMin.x;
            float reserved = Mathf.Max(_titleWidth, Mathf.Ceil(_title.preferredWidth) + _gap);
            float width = Mathf.Clamp(room - reserved, narrowest, widest);
            if (!Mathf.Approximately(row.sizeDelta.x, width)) row.sizeDelta = new Vector2(width, row.sizeDelta.y);

            float titleEnd = Mathf.Min(_titleEnd, end - width);
            if (!Mathf.Approximately(title.offsetMax.x, titleEnd)) title.offsetMax = new Vector2(titleEnd, title.offsetMax.y);
        }
    }
}
