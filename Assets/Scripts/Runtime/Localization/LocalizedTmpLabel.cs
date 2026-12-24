using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>씬과 프리팹의 고정 문구를 선택한 언어로 표시한다.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class LocalizedTmpLabel : MonoBehaviour
    {
        [Header("고정 문구")]
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _key;
        private string _lastText;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        /// <summary>연결한 키와 현재 언어로 Game 표를 읽어 라벨의 글을 바꾼다.</summary>
        private void Refresh()
        {
            // 다른 화면이 진행 상황에 맞춰 넣은 글은 그 화면에서 갱신한다.
            if (_lastText != null && _label.text != _lastText) return;
            _lastText = Strings.Get(_key);
            _label.text = _lastText;
        }
    }
}
