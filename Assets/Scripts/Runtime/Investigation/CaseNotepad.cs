using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수신 문서 한 건의 창과 현재 읽는 쪽을 관리한다.</summary>
    [Serializable]
    internal sealed class CaseNotepad
    {
        [Header("수신 문서")]
        [SerializeField] private DesktopWindow _window;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _minimize;
        [SerializeField] private Button _close;
        [SerializeField] private Button _compare;

        [Header("쪽 넘김")]
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private TMP_Text _previousText;
        [SerializeField] private TMP_Text _nextText;
        private string _fileName;

        internal DesktopWindow Window => _window;
        internal string FileId { get; private set; }

        /// <summary>desktop의 창 조작과 이 문서의 쪽 넘김을 각 단추에 연결한다.</summary>
        internal void Bind(CaseDesktop desktop)
        {
            _minimize.onClick.AddListener(desktop.MinimizeWindow);
            _close.onClick.AddListener(desktop.CloseWindow);
            _compare.onClick.AddListener(() => desktop.CompareDocuments(_window));
            _previous.onClick.AddListener(() => ShowPage(_body.pageToDisplay - 1));
            _next.onClick.AddListener(() => ShowPage(_body.pageToDisplay + 1));
        }

        /// <summary>함께 볼 문서가 있는지 available에 따라 나란히 보기 단추를 활성화한다.</summary>
        internal void SetCompareEnabled(bool available) => _compare.interactable = available;

        /// <summary>id의 파일명 fileName과 내용 body를 표시하고 첫 쪽으로 돌린다.</summary>
        internal void Read(string id, string fileName, string body)
        {
            FileId = id;
            _fileName = fileName;
            _body.text = body;
            _body.pageToDisplay = 1;
            _body.ForceMeshUpdate();
            _previousText.text = Strings.Get("verb.previous");
            _nextText.text = Strings.Get("verb.next");
            ShowPage(1);
        }

        /// <summary>page에 해당하는 본문을 표시하고 제목의 쪽 번호와 단추 상태를 갱신한다.</summary>
        private void ShowPage(int page)
        {
            int count = Mathf.Max(1, _body.textInfo.pageCount);
            _body.pageToDisplay = Mathf.Clamp(page, 1, count);
            _title.text = _fileName + "  -  " + Strings.Get("case.notepad");
            if (count > 1) _title.text += $"   ({_body.pageToDisplay}/{count})";
            _previous.gameObject.SetActive(count > 1);
            _next.gameObject.SetActive(count > 1);
            _previous.interactable = _body.pageToDisplay > 1;
            _next.interactable = _body.pageToDisplay < count;
        }
    }
}
