using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 조각 조사 글을 아래 대화창 대신 화면의 한 칸에 적는다. 문장마다 한 장씩 한 글자씩 나오고, 넘기기 입력으로 다음 장을 본다. 마지막 장을 넘기면 글을 지운다.
    /// 적은 글은 대화 기록에도 남긴다.
    /// </summary>
    public class FragmentNote : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("조사 글을 적는 칸")]
        [SerializeField] private TMP_Text _text;

        [Header("글")]
        [Tooltip("1초에 나오는 글자 수. 대화 배속을 곱한다")]
        [SerializeField, Min(1f)] private float _lettersPerSecond = 25f;
        [Tooltip("한 장이 다 나온 뒤 글 끝에 붙여, 넘길 수 있다고 알리는 표시")]
        [SerializeField] private string _nextMark = "▼";

        private List<string> _pages = new List<string>();
        private int _page;
        private float _letters;
        // 글을 쓴 프레임. 글을 쓰게 한 누름이 바로 글을 넘기지 않게 그 프레임의 누름은 무시한다.
        private int _writtenFrame = -1;

        /// <summary>조사 글이 떠 있어 넘기기를 기다리는지</summary>
        public bool IsOpen { get; private set; }

        private bool IsTyping => _letters < _pages[_page].Length;

        void Awake() => _text.text = "";

        void Update()
        {
            if (!IsOpen || Time.frameCount == _writtenFrame || ModalInput.Blocks(Modal.Encounter | Modal.Clues)) return;
            if (IsTyping) Type();
            if (!FragmentDialogue.SubmitPressed()) return;
            if (IsTyping)
            {
                _letters = _pages[_page].Length;
                ShowLetters();
                return;
            }
            GameSound.Play(SoundCue.Advance);
            if (_page + 1 < _pages.Count) WritePage(_page + 1);
            else Close();
        }

        /// <summary>
        /// 조각의 조사 글을 첫 장부터 적기 시작한다.
        /// flag와 Flags의 글을 사용하며, IsOpen, 장들, 칸의 글, 대화 기록을 바꾼다.
        /// </summary>
        public void Open(string flag)
        {
            _pages = FragmentDialogue.SplitPages(Flags.TextOf(flag));
            IsOpen = true;
            WritePage(0);
        }

        /// <summary>
        /// 조사 글을 지우고 끝낸다.
        /// 입력값은 없으며, IsOpen과 칸의 글을 바꾼다.
        /// </summary>
        public void Close()
        {
            IsOpen = false;
            _text.text = "";
        }

        /// <summary>
        /// 글 한 장을 숨긴 채 칸에 쓰고 대화 기록에 남긴다.
        /// page(장 번호)를 사용하며, _page, _letters, _writtenFrame, 칸의 글, 대화 기록을 바꾼다.
        /// </summary>
        private void WritePage(int page)
        {
            _page = page;
            _letters = 0f;
            _writtenFrame = Time.frameCount;
            // 표시를 처음부터 붙여 두고 숨겨, 다 나온 뒤에 줄이 다시 나뉘지 않게 한다.
            // 한글은 단어 중간에서도 줄이 바뀌므로 단어마다 묶어 띄어쓰기에서만 바뀌게 한다.
            _text.text = "<nobr>" + _pages[page].Replace(" ", "</nobr> <nobr>") + "\u00A0" + _nextMark + "</nobr>";
            ShowLetters();
            if (_pages[page].Length > 0) DialogueLog.Add("", _pages[page]);
        }

        /// <summary>
        /// 글자를 시간만큼 더 보이고 새 글자가 나오면 글자 소리를 낸다.
        /// _lettersPerSecond와 대화 배속을 사용하며, _letters와 보이는 글자 수를 바꾼다.
        /// </summary>
        private void Type()
        {
            int before = Mathf.FloorToInt(_letters);
            _letters += _lettersPerSecond * TextSpeed.Multiplier * Time.unscaledDeltaTime;
            if (Mathf.FloorToInt(_letters) == before) return;
            GameSound.TryPlayTextBlip(TextSpeed.Level);
            ShowLetters();
        }

        /// <summary>
        /// 지금까지 나온 글자만 보이게 한다. 한 장이 다 나왔으면 넘김 표시까지 보인다.
        /// _letters와 장의 길이를 사용하며, 칸의 보이는 글자 수를 바꾼다.
        /// </summary>
        private void ShowLetters() => _text.maxVisibleCharacters = IsTyping ? Mathf.FloorToInt(_letters) : _text.text.Length;
    }
}
