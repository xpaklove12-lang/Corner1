using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>받은 편지함 창. 위의 목록에서 편지를 고르면 아래에 본문을 보여 준다.</summary>
    public sealed class MailWindow : MonoBehaviour
    {
        /// <summary>목록의 한 줄</summary>
        [Serializable]
        private sealed class Row
        {
            [SerializeField] private Button _button;
            [SerializeField] private Image _back;
            [SerializeField] private Image _envelope;
            [SerializeField] private TMP_Text _sender;
            [SerializeField] private TMP_Text _subject;
            [SerializeField] private TMP_Text _date;

            internal Button Button => _button;
            internal Image Back => _back;
            internal Image Envelope => _envelope;
            internal TMP_Text Sender => _sender;
            internal TMP_Text Subject => _subject;
            internal TMP_Text Date => _date;
        }

        [Header("목록")]
        [SerializeField] private DesktopWindow _window;
        [Tooltip("빈 편지 줄만큼 목록을 줄이고 본문을 넓힌다.")]
        [SerializeField] private bool _fitListToMail;
        [SerializeField] private RectTransform _list;
        [Tooltip("위에서 아래 순서. 편지가 줄보다 많으면 오래된 것부터 보이지 않는다")]
        [SerializeField] private Row[] _rows;
        [SerializeField] private Sprite _unread;
        [SerializeField] private Sprite _read;
        [SerializeField] private Color _selectedBack = new Color32(0, 0, 128, 255);
        [SerializeField] private Color _selectedText = Color.white;
        private float _collapsedHeight;

        [Header("본문")]
        [SerializeField] private RectTransform _border;
        [SerializeField] private RectTransform _paper;
        [SerializeField] private TMP_Text _body;

        [Header("새 편지 표시")]
        [Tooltip("읽지 않은 편지가 있을 때만 보이는 시작 메뉴의 느낌표")]
        [SerializeField] private GameObject _badge;

        // 받은 편지를 새것부터 담는다.
        private readonly List<(CaseDay day, CaseDay.Mail mail)> _mails = new List<(CaseDay day, CaseDay.Mail mail)>();
        private readonly HashSet<CaseDay.Mail> _opened = new HashSet<CaseDay.Mail>();
        private Color _back;
        private Color _text;
        private int _selected;

        internal DesktopWindow Window => _window;

        /// <summary>첫날부터 오늘까지의 날 days에 온 편지를 담는다. 지난 날의 편지는 이미 읽은 것으로 본다.</summary>
        internal void Receive(IEnumerable<CaseDay> days)
        {
            _back = _rows[0].Back.color;
            _text = _rows[0].Subject.color;
            foreach (CaseDay day in days)
            {
                _opened.UnionWith(_mails.Select(item => item.mail));
                _mails.InsertRange(0, day.Mails.Reverse().Select(mail => (day, mail)));
            }
            for (int i = 0; i < _rows.Length; i++)
            {
                int row = i;
                _rows[i].Button.onClick.AddListener(() => Select(row));
            }
            Refresh();
        }

        /// <summary>창을 열었을 때 고른 편지를 본문에 보이고 읽은 것으로 적는다.</summary>
        internal void Read() => Select(_selected);

        /// <summary>목록과 본문을 현재 언어로 다시 적는다.</summary>
        internal void Refresh()
        {
            FitList();
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Button.gameObject.SetActive(i < _mails.Count);
                if (i < _mails.Count) Write(_rows[i], i);
            }
            (CaseDay from, CaseDay.Mail shown) = _mails[_selected];
            _body.text = from.Text(shown.Body);
            _badge.SetActive(_mails.Any(item => !_opened.Contains(item.mail)));
        }

        /// <summary>받은 편지 수와 줄 간격으로 빈 줄 높이를 구해 목록 아래와 본문 위 경계를 함께 옮긴다.</summary>
        private void FitList()
        {
            if (!_fitListToMail || _rows.Length < 2) return;

            float spacing = _rows[0].Back.rectTransform.anchoredPosition.y - _rows[1].Back.rectTransform.anchoredPosition.y;
            float height = Mathf.Max(0, _rows.Length - _mails.Count) * spacing;
            if (height == _collapsedHeight) return;

            Vector2 change = Vector2.up * (height - _collapsedHeight);
            _list.offsetMin += change;
            _border.offsetMax += change;
            _paper.offsetMax += change;
            _collapsedHeight = height;
        }

        /// <summary>목록의 줄 row에 순서 index의 편지를 적는다. 읽은 편지는 봉투가 열려 있고, 고른 편지는 바탕이 짙다.</summary>
        private void Write(Row row, int index)
        {
            (CaseDay day, CaseDay.Mail mail) = _mails[index];
            row.Envelope.sprite = _opened.Contains(mail) ? _read : _unread;
            row.Back.color = index == _selected ? _selectedBack : _back;
            row.Sender.text = mail.Sender.GetLocalizedString();
            row.Subject.text = mail.Subject.GetLocalizedString();
            row.Date.text = day.TimeAt(day.StartTime).Date;
            foreach (TMP_Text text in new[] { row.Sender, row.Subject, row.Date })
                text.color = index == _selected ? _selectedText : _text;
        }

        /// <summary>순서 index의 편지를 골라 본문에 보이고 읽은 것으로 적는다.</summary>
        private void Select(int index)
        {
            _selected = index;
            _opened.Add(_mails[index].mail);
            Refresh();
        }
    }
}
