using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기 장소 하나를 진행한다. 이 장소의 단어들을 띄우고, 두 단어가 만나 생긴 문장을 꺼낼 말 목록에 적고
    /// 맞는 짝이면 맞는 플래그를, 틀린 짝이면 틀린 플래그를 켜 이후 상담에서 그 문장이 선택지로 나오게 한다.
    /// 목록의 문장을 누르면 다시 두 단어로 되돌리고 켠 플래그를 끈다. 장소를 열 때마다 이 장소의 문장과 플래그를 비운다.
    /// </summary>
    public class SentencePlace : MonoBehaviour
    {
        [Header("글")]
        [Tooltip("질문과 문장이 있는 문장 만들기 CSV")]
        [SerializeField] private TextAsset _textsCsv;
        [Tooltip("장소 질문 글 id")]
        [SerializeField] private string _questionId;
        [Tooltip("이 장소의 꺼낼 말 줄 id. 이 순서대로 꺼낼 말 목록에 자리가 잡힌다")]
        [SerializeField] private string[] _sentenceIds;

        [Header("연결")]
        [SerializeField] private SentenceBoard _board;
        [SerializeField] private SentencePanel _panel;
        [SerializeField] private SentenceFace _face;
        [Tooltip("이 장소를 마치면 다음 씬(상담실)으로 넘어가는 화면 전환")]
        [SerializeField] private SceneTransition _transition;

        private SentenceTable _table;
        private string[] _lineIds = new string[0];
        private bool _finished;

        void Awake()
        {
            _table = new SentenceTable(_textsCsv);
        }

        void OnEnable()
        {
            _board.SentenceMade += OnSentenceMade;
            _board.SentenceReleased += OnSentenceReleased;
            _board.PairRefused += OnPairRefused;
            _panel.LinePressed += OnLinePressed;
            _panel.FinishPressed += Finish;
        }

        void OnDisable()
        {
            _board.SentenceMade -= OnSentenceMade;
            _board.SentenceReleased -= OnSentenceReleased;
            _board.PairRefused -= OnPairRefused;
            _panel.LinePressed -= OnLinePressed;
            _panel.FinishPressed -= Finish;
        }

        void Start()
        {
            _panel.SetQuestion(_table.TextOf(_questionId));
            _panel.SetStatus(Strings.Get("sent.guide"));
            var ids = new List<string>();
            foreach (string id in _sentenceIds)
            {
                if (_table.PairsOf(id).Count == 0)
                {
                    Debug.LogError($"문장 만들기 CSV에 '{id}' 줄이 없어 꺼낼 말 목록에서 뺀다.", this);
                    continue;
                }
                // 앞서 이 장소에서 만든 문장이 남아 있으면 지우고 새로 만든다.
                ForgetSentence(id);
                ids.Add(id);
            }
            var lines = new IReadOnlyList<SentenceTable.Pair>[ids.Count];
            for (int i = 0; i < ids.Count; i++) lines[i] = _table.PairsOf(ids[i]);
            _board.Setup(lines);
            _lineIds = ids.GetRange(0, _board.SentenceCount).ToArray();
            _panel.ResetLines(_board.SentenceCount);
        }

        /// <summary>
        /// 두 단어가 문장이 되면 그 문장을 담아 두고 맞음과 틀림에 따라 플래그를 켠 뒤 꺼낼 말 목록에 적는다. 그녀가 움찔한다.
        /// 다 만들면 마침 버튼을 보인다.
        /// line(꺼낼 말 줄 번호), text, correct와 _lineIds를 사용하며, MadeSentences, Flags, 목록 줄, 안내 글, 마침 버튼을 바꾼다.
        /// </summary>
        private void OnSentenceMade(int line, string text, bool correct)
        {
            string id = _lineIds[line];
            ForgetSentence(id);
            MadeSentences.Set(id, text);
            Flags.Set(correct ? _table.FlagOf(id) : _table.WrongFlagOf(id));
            _panel.SetLine(line, text);
            _panel.SetStatus(Strings.Get("sent.guide"));
            _face.Flinch();
            if (_board.MadeCount < _board.SentenceCount) return;
            _panel.SetStatus(Strings.Get("sent.allmade"));
            _panel.SetFinishVisible(true);
        }

        /// <summary>
        /// 문장을 다시 두 단어로 되돌리면 담아 둔 문장과 두 플래그를 지우고 줄을 비운다.
        /// line(꺼낼 말 줄 번호)과 _lineIds를 사용하며, MadeSentences, Flags, 목록 줄, 안내 글, 마침 버튼을 바꾼다.
        /// </summary>
        private void OnSentenceReleased(int line)
        {
            ForgetSentence(_lineIds[line]);
            _panel.ClearLine(line);
            _panel.SetStatus(Strings.Get("sent.guide"));
            _panel.SetFinishVisible(false);
        }

        /// <summary>
        /// 문장이 되지 않는 두 단어를 맞붙이면 안내 글로 알린다.
        /// 입력값은 없으며, 안내 글을 바꾼다.
        /// </summary>
        private void OnPairRefused()
        {
            _panel.SetStatus(Strings.Get("sent.no_pair"));
        }

        /// <summary>
        /// 문장 하나의 담아 둔 글과 맞는 플래그, 틀린 플래그를 지운다.
        /// id(문장 id)를 사용하며, MadeSentences와 Flags를 바꾼다.
        /// </summary>
        private void ForgetSentence(string id)
        {
            MadeSentences.Clear(id);
            Flags.Set(_table.FlagOf(id), false);
            Flags.Set(_table.WrongFlagOf(id), false);
        }

        /// <summary>
        /// 꺼낼 말 줄을 누르면 그 문장을 다시 두 단어로 되돌린다. 장소를 마친 뒤에는 받지 않는다.
        /// line(누른 줄 번호)과 _finished를 사용하며, 판의 Release를 부른다.
        /// </summary>
        private void OnLinePressed(int line)
        {
            if (_finished) return;
            _board.Release(line);
        }

        /// <summary>
        /// 장소를 마친다. 판과 목록을 더 바꿀 수 없게 막고, 화면을 어둡게 하며 다음 씬(상담실)으로 넘어간다.
        /// 입력값은 없으며, _finished, 판 조작, 마침 버튼, 안내 글, 화면 전환 상태를 바꾼다.
        /// </summary>
        private void Finish()
        {
            _finished = true;
            _board.SetInteractable(false);
            _panel.SetFinishVisible(false);
            _panel.SetStatus(Strings.Get("sent.done"));
            _transition.Begin(0f, false);
        }
    }
}
