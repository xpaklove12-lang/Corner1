using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 서재의 사건 진행. 책 읽기, 고른 책 조합, 알아낸 뒤의 대화, 마지막 질문과 결말을 잇는다.
    /// 글과 조건은 Flags.csv와 대사 CSV를 그대로 읽는다.
    /// </summary>
    public class LibraryCase : MonoBehaviour
    {
        private const string COMBINE_PREFIX = "combine:";
        private const string GATE_PREFIX = "gate:";
        private const string QUESTION_PREFIX = "gate_question:";

        [Header("데이터")]
        [SerializeField] private TextAsset _stringsCsv;
        [SerializeField] private TextAsset _flagsCsv;
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("층 순서대로의 문 플래그. 마지막 것은 마지막 질문을 맞히면 켜진다")]
        [SerializeField] private string[] _gateFlags;

        [Header("연결")]
        [SerializeField] private LibraryPanel _panel;
        [SerializeField] private EvidenceBoard _board;
        [SerializeField] private OpenBook _openBook;
        [SerializeField] private Button _actionButton;
        [SerializeField] private MemoryBook[] _books;
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private SceneTransition _transition;
        [SerializeField] private Image _fade;

        private DialogueScript _script;

        /// <summary>
        /// 책을 눈앞으로 가져와 기억을 보인다. 닫으면 읽은 책이 된다.
        /// book을 사용하며, 파편 플래그를 바꾼다.
        /// </summary>
        public void Read(MemoryBook book)
        {
            book.Hold(_holdPoint);
            _openBook.Show(Flags.TitleOf(book.Flag), Flags.TextOf(book.Flag), Strings.Get("book.close"), () =>
            {
                book.Hold(null);
                Flags.Set(book.Flag);
            });
        }

        void Awake()
        {
            Strings.Load(_stringsCsv);
            Flags.LoadDefinitions(_flagsCsv);
            Flags.ResetAll();
            _script = DialogueScript.Get(_dialogueCsv);
            _actionButton.onClick.AddListener(() =>
            {
                if (SelectedBooks().Count >= 2) Combine();
                else ShowFinal();
            });
        }

        void Update()
        {
            bool canCombine = SelectedBooks().Count >= 2;
            bool show = !_panel.IsOpen && !_openBook.IsOpen && !_transition.IsLoading && (canCombine || IsFinalReady());
            _actionButton.gameObject.SetActive(show);
            if (show) _actionButton.GetComponentInChildren<TMP_Text>().text = Strings.Get(canCombine ? "book.combine" : "book.final");
            _fade.color = new Color(0f, 0f, 0f, _transition.Fade);
        }

        /// <summary>
        /// 버튼 하나짜리 칸을 연다.
        /// title, body, label, action을 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        private void ShowOne(string title, string body, string label, Action action) =>
            _panel.Show(title, body, new List<(string, Action)> { (label, action) });

        /// <summary>
        /// 지금 고른 책의 파편 id를 모은다.
        /// _books를 사용하며, 파편 id 집합을 반환한다.
        /// </summary>
        private HashSet<string> SelectedBooks()
        {
            var selected = new HashSet<string>();
            foreach (MemoryBook book in _books)
                if (book.IsSelected) selected.Add(book.Flag);
            return selected;
        }

        /// <summary>
        /// 조합 재료를 책의 파편 id로 풀어 모은다. 알아낸 것이 재료면 그것을 만든 책들로 바꾼다.
        /// clue를 사용하며, into에 책의 파편 id를 더한다.
        /// </summary>
        private void CollectBooks(string clue, HashSet<string> into)
        {
            DialogueScript.Node source = FindSource(clue);
            if (source == null)
            {
                into.Add(clue);
                return;
            }
            foreach (string part in source.Trigger.Substring(COMBINE_PREFIX.Length).Split('+')) CollectBooks(part, into);
        }

        /// <summary>
        /// 알아낸 것을 만드는 조합 장면을 찾는다.
        /// clue를 사용하며, 장면 또는 (책의 기억이면) null을 반환한다.
        /// </summary>
        private DialogueScript.Node FindSource(string clue)
        {
            foreach (DialogueScript.Node node in _script.Nodes)
                if (node.Trigger.StartsWith(COMBINE_PREFIX) && node.Choices.Exists(c => Array.IndexOf(c.Set, clue) >= 0))
                    return node;
            return null;
        }

        /// <summary>
        /// 고른 책들과 맞는 조합이 있으면 근거 대조를 열고, 맞히면 조합 질문을 연다. 재료를 아직 알아내지 못했거나 맞는 조합이 없으면 알린다.
        /// 고른 책을 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        private void Combine()
        {
            HashSet<string> selected = SelectedBooks();
            foreach (DialogueScript.Node node in _script.Nodes)
            {
                if (!node.Trigger.StartsWith(COMBINE_PREFIX)) continue;
                string[] parts = node.Trigger.Substring(COMBINE_PREFIX.Length).Split('+');
                var books = new HashSet<string>();
                foreach (string part in parts) CollectBooks(part, books);
                if (!books.SetEquals(selected) || !Flags.AllSet(parts)) continue;
                var ordered = new List<string>();
                foreach (MemoryBook book in _books)
                    if (book.IsSelected) ordered.Add(book.Flag);
                DialogueScript.Node question = node;
                _board.Show(question.Id, ordered, () => Ask(question));
                return;
            }
            ShowOne("", Strings.Get("book.unrelated"), Strings.Get("book.close"), _panel.Close);
        }

        /// <summary>
        /// 조합 질문과 답을 보인다. 맞으면 알아낸 것을 켜고 고른 책을 푼다.
        /// node를 사용하며, 플래그와 책의 선택 상태를 바꾼다.
        /// </summary>
        private void Ask(DialogueScript.Node node)
        {
            var options = new List<(string, Action)>();
            foreach (DialogueScript.Choice choice in node.Choices)
            {
                DialogueScript.Choice picked = choice;
                options.Add((picked.Text, () =>
                {
                    bool correct = picked.Set.Length > 0;
                    if (correct)
                    {
                        foreach (string flag in picked.Set) Flags.Set(flag);
                        foreach (MemoryBook book in _books) book.SetSelected(false);
                    }
                    string result = correct && string.IsNullOrEmpty(picked.Response) ? picked.Text : picked.Response;
                    ShowLines("", result, () =>
                    {
                        if (correct) Advance();
                        else Ask(node);
                    });
                }));
            }
            options.Add((Strings.Get("book.close"), _panel.Close));
            _panel.Show("", node.Situation, options);
        }

        /// <summary>
        /// 다음 층의 문을 열 만큼 알아냈으면 그 대화를 시작하고, 마지막 문이면 질문을 연다.
        /// 플래그를 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        private void Advance()
        {
            int gate = NextGate();
            if (gate < 0 || !IsGateReady(_gateFlags[gate])) _panel.Close();
            else if (gate == _gateFlags.Length - 1) ShowFinal();
            else ShowTalk(_script.FindTrigger(GATE_PREFIX + _gateFlags[gate]));
        }

        /// <summary>
        /// 아직 열지 않은 첫 문의 순번을 구한다.
        /// _gateFlags를 사용하며, 순번 또는 (모두 열었으면) -1을 반환한다.
        /// </summary>
        private int NextGate() => Array.FindIndex(_gateFlags, flag => !Flags.IsOn(flag));

        /// <summary>
        /// 마지막 질문에 답할 차례인지 본다.
        /// 플래그를 사용하며, 차례면 true를 반환한다.
        /// </summary>
        private bool IsFinalReady()
        {
            int gate = NextGate();
            return gate == _gateFlags.Length - 1 && IsGateReady(_gateFlags[gate]);
        }

        /// <summary>
        /// 문 플래그를 여는 단서를 가졌는지 본다.
        /// gateFlag를 사용하며, 가졌으면 true를 반환한다.
        /// </summary>
        private bool IsGateReady(string gateFlag)
        {
            DialogueScript.Node node = _script.FindTrigger(GATE_PREFIX + gateFlag);
            return node != null && node.Choices.Exists(c => Flags.AllSet(c.Need));
        }

        /// <summary>
        /// 마지막 질문을 보이고 알아낸 것 중 하나를 고르게 한다.
        /// 플래그를 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        private void ShowFinal()
        {
            DialogueScript.Node question = _script.FindTrigger(QUESTION_PREFIX + _gateFlags[_gateFlags.Length - 1]);
            var options = new List<(string, Action)>();
            foreach (DialogueScript.Node node in _script.Nodes)
            {
                if (!node.Trigger.StartsWith(COMBINE_PREFIX)) continue;
                foreach (DialogueScript.Choice choice in node.Choices)
                    foreach (string clue in choice.Set)
                    {
                        string id = clue;
                        if (Flags.IsOn(id)) options.Add((Flags.TitleOf(id), () => Answer(id)));
                    }
            }
            options.Add((Strings.Get("book.close"), _panel.Close));
            _panel.Show("", question.Situation, options);
        }

        /// <summary>
        /// 알아낸 뒤의 대화 장면을 보인다. goto가 있으면 다음 장면으로 잇는다.
        /// node를 사용하며, 고른 선택지의 플래그를 켠다.
        /// </summary>
        private void ShowTalk(DialogueScript.Node node)
        {
            var options = new List<(string, Action)>();
            foreach (DialogueScript.Choice choice in node.Choices)
            {
                if (!Flags.AllSet(choice.Need)) continue;
                DialogueScript.Choice picked = choice;
                options.Add((picked.Text, () =>
                {
                    foreach (string flag in picked.Set) Flags.Set(flag);
                    ShowLines("", picked.Response, () =>
                    {
                        DialogueScript.Node next = _script.Find(picked.Goto);
                        if (next != null) ShowTalk(next);
                        else Advance();
                    });
                }));
            }
            _panel.Show("", node.Situation, options);
        }

        /// <summary>
        /// 여러 줄 글을 한 줄씩 넘겨 보인다.
        /// title, text(줄바꿈으로 나눈 글), done(다 넘긴 뒤 할 일)을 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        private void ShowLines(string title, string text, Action done)
        {
            if (string.IsNullOrEmpty(text))
            {
                done();
                return;
            }
            string[] lines = text.Split('\n');
            int index = 0;
            void Next()
            {
                if (index >= lines.Length) done();
                else ShowOne(title, lines[index++], Strings.Get("book.next"), Next);
            }
            Next();
        }

        /// <summary>
        /// 마지막 질문의 답을 확인한다. 맞으면 결말 글을 보인 뒤 다음 씬으로 넘어간다.
        /// clue를 사용하며, 마지막 문 플래그를 켜고 씬 전환을 시작한다.
        /// </summary>
        private void Answer(string clue)
        {
            string gateFlag = _gateFlags[_gateFlags.Length - 1];
            DialogueScript.Choice answer = _script.FindTrigger(GATE_PREFIX + gateFlag).Choices[0];
            if (Array.IndexOf(answer.Need, clue) < 0)
            {
                ShowOne("", Strings.Get("book.wrong"), Strings.Get("book.close"), ShowFinal);
                return;
            }

            foreach (string flag in answer.Set) Flags.Set(flag);
            EndingScript endings = EndingScript.Get(_dialogueCsv);
            var lines = new List<string> { endings.Text(EndingScript.Abyss) };
            EndingDef truth = endings.Endings.Find(e => e.Id == EndingScript.TRUTH);
            lines.AddRange(truth.Lines);
            ShowLines("", string.Join("\n", lines), () =>
            {
                _panel.Show("", "", new List<(string, Action)>());
                if (_transition.HasNextScene) _transition.Begin(0f, false);
            });
        }
    }
}
