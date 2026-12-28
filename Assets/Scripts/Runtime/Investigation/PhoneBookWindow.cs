using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>숫자를 눌러 일곱 자리 전화번호를 넣고 그 번호를 쓰는 업체를 찾는 컴퓨터 창.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class PhoneBookWindow : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textPrompt;
        [SerializeField] private LocalizedString _textShort;
        [SerializeField] private LocalizedString _textNone;

        [Header("번호")]
        [SerializeField] private PhoneBook _book;
        [SerializeField] private TMP_Text _number;

        [Header("결과")]
        [Tooltip("업체를 찾았을 때만 보이는 묶음")]
        [SerializeField] private GameObject _result;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _trade;
        [SerializeField] private TMP_Text _address;
        [Tooltip("업체명, 업종, 주소 순서로 놓은 항목 이름. 그 줄의 글이 찍히기 시작할 때 나온다")]
        [SerializeField] private TMP_Text[] _labels;
        [Tooltip("업체가 보이지 않을 때 나오는 안내")]
        [SerializeField] private TMP_Text _notice;

        [Header("글이 찍히는 속도")]
        [Tooltip("글자 하나가 찍히는 시간(초). 0이면 한 번에 나온다")]
        [SerializeField, Min(0f)] private float _charSeconds = 0.05f;
        [Tooltip("한 줄이 다 찍힌 뒤 다음 줄로 넘어가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _rowPause = 0.25f;

        [Header("Backspace를 누르고 있을 때")]
        [Tooltip("누른 뒤 이어서 지우기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _eraseDelay = 0.4f;
        [Tooltip("이어서 지울 때 숫자 하나마다의 간격(초)")]
        [SerializeField, Min(0f)] private float _eraseInterval = 0.07f;

        private PhoneBook.Entry _found;
        private LocalizedString _message;
        private string _digits = "";
        // 찾기를 누른 뒤 글을 찍어 온 시간. 다 찍었으면 _typing이 거짓이다.
        private float _elapsed;
        private bool _typing;
        // 이 창에서 누른 Backspace를 아직 떼지 않았으면 참이다. 다음 숫자는 _nextErase에 지운다.
        private bool _erasing;
        private float _nextErase;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            // 찍는 도중에 창을 내리면 다시 열 때 다 찍힌 글을 보인다.
            _typing = false;
        }

        void Update()
        {
            if (!_typing) return;
            _elapsed += Time.deltaTime;
            ShowTyped();
        }

        /// <summary>창이 맨 앞일 때 키보드의 숫자, Backspace, Enter를 읽어 번호를 바꾸거나 업체를 찾는다. 숫자와 Backspace는 누를 때 화면 단추와 같은 단추 소리를 낸다.</summary>
        internal void HandleInput()
        {
            if (GameInputManager.TryReadDigit(out int digit))
            {
                GameSound.Play(SoundCue.DeskClick);
                Type(digit);
            }
            HandleErase();
            if (GameInputManager.TryConsumeConfirm()) Search();
        }

        /// <summary>Backspace를 누르면 숫자 하나를 지우고, 누르고 있으면 _eraseDelay 뒤부터 _eraseInterval마다 이어서 지운다. 소리는 누를 때 한 번만 낸다.</summary>
        private void HandleErase()
        {
            if (GameInputManager.ErasePressed)
            {
                GameSound.Play(SoundCue.DeskClick);
                Erase();
                _erasing = true;
                _nextErase = Time.time + _eraseDelay;
                return;
            }
            _erasing &= GameInputManager.EraseHeld;
            if (!_erasing || Time.time < _nextErase) return;
            Erase();
            _nextErase = Time.time + _eraseInterval;
        }

        /// <summary>숫자 digit을 번호 뒤에 붙이고 지난 결과를 지운다. 일곱 자리가 찼으면 받지 않는다.</summary>
        public void Type(int digit)
        {
            if (_digits.Length >= PhoneBook.NUMBER_LENGTH) return;
            Write(_digits + digit);
        }

        /// <summary>번호의 마지막 숫자와 지난 결과를 지운다. 빈 번호는 그대로 둔다.</summary>
        public void Erase()
        {
            if (_digits.Length > 0) Write(_digits.Substring(0, _digits.Length - 1));
        }

        /// <summary>입력한 번호로 업체를 찾아 결과나 안내를 한 글자씩 찍기 시작하고 알맞은 소리를 낸다. 찍는 중이면 남은 글을 한 번에 보인다.</summary>
        public void Search()
        {
            if (_typing)
            {
                _typing = false;
                ShowTyped();
                return;
            }
            bool complete = _digits.Length == PhoneBook.NUMBER_LENGTH;
            _found = complete ? _book.Find(_digits) : null;
            _message = complete ? _textNone : _textShort;
            GameSound.Play(_found != null ? SoundCue.LookupDone : SoundCue.LookupFail);
            _elapsed = 0f;
            _typing = true;
            Refresh();
        }

        /// <summary>번호를 digits로 바꾸고 지난 결과를 지운 뒤 화면을 갱신한다.</summary>
        private void Write(string digits)
        {
            _digits = digits;
            _found = null;
            _message = null;
            _typing = false;
            Refresh();
        }

        /// <summary>입력한 번호와 찾은 업체 또는 안내를 현재 언어로 표시한다.</summary>
        private void Refresh()
        {
            _number.text = _digits.Length > PhoneBook.EXCHANGE_LENGTH ? _digits.Insert(PhoneBook.EXCHANGE_LENGTH, "-") : _digits;
            _result.SetActive(_found != null);
            _notice.text = _found != null ? "" : (_message ?? _textPrompt).GetLocalizedString();
            if (_found != null)
            {
                _name.text = _found.Name.GetLocalizedString();
                _trade.text = _found.Trade.GetLocalizedString();
                _address.text = _found.Address.GetLocalizedString();
            }
            ShowTyped();
        }

        /// <summary>찍어 온 시간 _elapsed에 맞춰 안내나 업체 정보를 위에서부터 보인다. 모두 찍었으면 _typing을 끈다.</summary>
        private void ShowTyped()
        {
            float start = 0f;
            bool typed;
            if (_found == null) typed = TypeRow(_notice, ref start);
            else
            {
                TMP_Text[] values = { _name, _trade, _address };
                typed = true;
                for (int i = 0; i < values.Length; i++)
                {
                    _labels[i].enabled = !_typing || _elapsed >= start;
                    typed &= TypeRow(values[i], ref start);
                }
            }
            if (typed) _typing = false;
        }

        /// <summary>
        /// start초부터 찍기 시작하는 글 row를 지금까지 찍힌 글자만 보인다.
        /// _elapsed를 사용하며, start를 다음 줄이 시작하는 때로 바꾸고 다 찍혔으면 true를 반환한다.
        /// </summary>
        private bool TypeRow(TMP_Text row, ref float start)
        {
            float end = start + row.text.Length * _charSeconds;
            bool typed = !_typing || _elapsed >= end;
            row.maxVisibleCharacters = typed ? int.MaxValue : Mathf.Max(0, Mathf.FloorToInt((_elapsed - start) / _charSeconds));
            start = end + _rowPause;
            return typed;
        }
    }
}
