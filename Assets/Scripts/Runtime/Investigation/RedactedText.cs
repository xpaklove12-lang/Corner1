using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>이름이 드러나기 전까지 이름을 가려 두는 신문 글</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class RedactedText : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("{0}에 이름이 들어간다")]
        [SerializeField] private LocalizedString _text;
        [SerializeField] private LocalizedString _name;

        [Tooltip("이름이 드러나기 전에 이름 대신 적는 글")]
        [SerializeField] private string _hidden = "<cspace=-0.12em>■■■</cspace>";
        private bool _shown;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        /// <summary>shown이 참이면 이름을 드러내고, 거짓이면 _hidden으로 가린다.</summary>
        internal void Show(bool shown)
        {
            _shown = shown;
            Refresh();
        }

        /// <summary>_shown에 맞춰 이름을 넣은 글을 현재 언어로 다시 쓴다.</summary>
        private void Refresh()
        {
            GetComponent<TMP_Text>().text = string.Format(_text.GetLocalizedString(), _shown ? _name.GetLocalizedString() : _hidden);
        }
    }
}
