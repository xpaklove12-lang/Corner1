using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 고른 책을 나란히 펼쳐 책마다 근거 문장에 밑줄을 긋게 한다. 모두 맞으면 다음으로 넘긴다.
    /// 근거 문장 번호는 LibraryEvidence.csv(scene, book, sentences)에서 읽는다.
    /// </summary>
    public class EvidenceBoard : MonoBehaviour
    {
        [Serializable]
        private class Page
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private TMP_Text _title;
            [SerializeField] private Button[] _sentences;

            public GameObject Root => _root;
            public TMP_Text Title => _title;
            public Button[] Sentences => _sentences;
        }

        // 마침표, 물음표, 느낌표(뒤에 닫는 따옴표가 붙어도) 다음의 빈칸에서 문장을 나눈다.
        private const string SENTENCE_BREAK = "(?<=[.?!][\"”]?)\\s+";

        [Header("데이터")]
        [SerializeField] private TextAsset _evidenceCsv;

        [Header("화면")]
        [SerializeField] private GameObject _window;
        [SerializeField] private RectTransform _pageGroup;
        [SerializeField] private Page[] _pages;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private string _markColor = "#E0A00066";

        private string[][] _texts;
        private string[] _books;
        private int[] _marked;
        private string _scene;
        private Action _onSolved;

        public bool IsOpen => _window.activeSelf;

        /// <summary>
        /// 고른 책의 글을 나란히 펼친다.
        /// scene(조합 장면 id), books(파편 id), onSolved(모두 맞았을 때 할 일)를 사용하며, 화면과 밑줄 상태를 바꾼다.
        /// </summary>
        public void Show(string scene, IReadOnlyList<string> books, Action onSolved)
        {
            _scene = scene;
            _onSolved = onSolved;
            _books = new string[books.Count];
            _texts = new string[books.Count][];
            _marked = new int[books.Count];
            _window.SetActive(true);
            _message.text = Strings.Get("book.mark");
            _confirmButton.GetComponentInChildren<TMP_Text>().text = Strings.Get("book.conclude");
            _closeButton.GetComponentInChildren<TMP_Text>().text = Strings.Get("book.close");

            for (int p = 0; p < _pages.Length; p++)
            {
                Page page = _pages[p];
                page.Root.SetActive(p < books.Count);
                if (p >= books.Count) continue;
                _books[p] = books[p];
                _texts[p] = Regex.Split(Flags.TextOf(books[p]), SENTENCE_BREAK);
                page.Title.text = Flags.TitleOf(books[p]);
                for (int s = 0; s < page.Sentences.Length; s++)
                {
                    Button button = page.Sentences[s];
                    button.gameObject.SetActive(s < _texts[p].Length);
                    button.onClick.RemoveAllListeners();
                    int pageIndex = p;
                    int number = s + 1;
                    button.onClick.AddListener(() => Mark(pageIndex, number));
                }
            }

            // 책이 적으면 남은 자리의 절반만큼 옮겨 가운데에 둔다.
            float step = _pageGroup.rect.width / _pages.Length;
            _pageGroup.anchoredPosition = new Vector2((_pages.Length - books.Count) * step * 0.5f, _pageGroup.anchoredPosition.y);
            Refresh();
        }

        void Awake()
        {
            _confirmButton.onClick.AddListener(Check);
            _closeButton.onClick.AddListener(() => _window.SetActive(false));
        }

        /// <summary>
        /// 한 책에서 근거 문장을 고르거나 푼다. 책마다 하나만 남는다.
        /// page와 number(1부터 센 문장 번호)를 사용하며, 밑줄 상태를 바꾼다.
        /// </summary>
        private void Mark(int page, int number)
        {
            _marked[page] = _marked[page] == number ? 0 : number;
            _message.text = Strings.Get("book.mark");
            Refresh();
        }

        /// <summary>
        /// 밑줄 상태를 글에 반영한다.
        /// _texts와 _marked를 사용하며, 문장 글과 확인 버튼 상태를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            for (int p = 0; p < _books.Length; p++)
                for (int s = 0; s < _texts[p].Length; s++)
                    _pages[p].Sentences[s].GetComponentInChildren<TMP_Text>().text =
                        _marked[p] == s + 1 ? $"<mark={_markColor}><u>{_texts[p][s]}</u></mark>" : _texts[p][s];
            _confirmButton.interactable = Array.IndexOf(_marked, 0) < 0;
        }

        /// <summary>
        /// 밑줄 친 문장이 모두 근거인지 본다.
        /// _scene, _books, _marked를 사용하며, 맞으면 화면을 닫고 다음으로 넘긴다.
        /// </summary>
        private void Check()
        {
            var errors = new List<string>();
            var answers = new Dictionary<string, string[]>();
            foreach (Csv.Row r in Csv.Read(_evidenceCsv, errors))
                if (r["scene"] == _scene) answers[r["book"]] = r["sentences"].Split('|');

            for (int p = 0; p < _books.Length; p++)
            {
                if (answers.TryGetValue(_books[p], out string[] numbers) && Array.IndexOf(numbers, _marked[p].ToString()) >= 0) continue;
                _message.text = Strings.Get("book.weak");
                return;
            }
            _window.SetActive(false);
            _onSolved();
        }
    }
}
