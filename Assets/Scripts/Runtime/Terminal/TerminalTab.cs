using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>터미널에서 볼 수 있는 쪽. 탭이 놓인 순서와 같다</summary>
    public enum TerminalView { Talk, Map, Roster, Ledger }

    /// <summary>
    /// 터미널 위쪽의 탭 하나. 누르면 볼 쪽과 그 쪽을 보는 동안의 조작 안내를 함께 담는다.
    /// </summary>
    [Serializable]
    public class TerminalTab
    {
        [SerializeField] private Button _button;
        [Tooltip("탭을 고르는 숫자 키")]
        [SerializeField] private TMP_Text _key;
        [SerializeField] private TMP_Text _name;
        [Tooltip("보지 않은 새 내용이 있으면 켜지는 점")]
        [SerializeField] private Image _news;
        [Tooltip("이 탭으로 보는 쪽. 대화는 터미널 화면이 직접 다루므로 비워 둔다")]
        [SerializeField] private TerminalPage _page;
        [SerializeField, SceneText] private string _label;
        [Tooltip("이 쪽을 보는 동안 화면 아래에 나오는 조작 안내")]
        [SerializeField, SceneText] private string _hint;

        public Button Button => _button;
        public TerminalPage Page => _page;
        public string Hint => Strings.Scene(_hint);

        /// <summary>이 탭의 쪽이 끝날 때까지 떠날 수 없는 일을 하는 중인지</summary>
        public bool IsBusy => _page != null && _page.IsBusy;

        /// <summary>
        /// 탭 이름을 지금 언어로 쓴다.
        /// _label을 사용하며, 탭의 글을 바꾼다.
        /// </summary>
        public void Write() => _name.text = Strings.Scene(_label);

        /// <summary>
        /// 보이는 쪽의 탭은 밝은 바탕에 검은 글로, 다른 탭은 흐린 글로 칠한다. 새 내용이 있는 탭은 글을 밝히고 점을 켠다.
        /// selected(보이는 쪽인지), ink(밝은 글자색), dim(흐린 글자색)을 사용하며, 탭의 바탕과 글의 색, 점이 보이는지를 바꾼다.
        /// </summary>
        public void Paint(bool selected, Color ink, Color dim)
        {
            bool news = !selected && _page != null && _page.HasNews;
            _button.image.color = selected ? ink : Color.clear;
            _name.color = selected ? Color.black : news ? ink : dim;
            _key.color = selected ? Color.black : dim;
            _news.enabled = news;
        }
    }
}
