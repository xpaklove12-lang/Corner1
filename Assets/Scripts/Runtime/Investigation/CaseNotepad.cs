using System;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수신 문서 한 건의 파일 이름과 읽기 전용 본문을 관리한다.</summary>
    [Serializable]
    internal sealed class CaseNotepad
    {
        [Header("수신 문서")]
        [SerializeField] private DesktopWindow _window;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private CrtDocumentField _document;
        [SerializeField] private Button _minimize;
        [SerializeField] private Button _close;

        internal DesktopWindow Window => _window;
        internal CaseFile File { get; private set; }

        /// <summary>desktop의 창 조작을 이 문서의 제목줄 단추에 연결한다.</summary>
        internal void Bind(CaseDesktop desktop)
        {
            _minimize.onClick.AddListener(desktop.MinimizeWindow);
            _close.onClick.AddListener(desktop.CloseWindow);
        }

        /// <summary>파일 file의 이름과 내용 body를 표시하고 검안서의 쪽 구분과 열 간격을 일반 텍스트로 변환한다.</summary>
        internal void Read(CaseFile file, string body)
        {
            File = file;
            _window.RefreshTitle(file.ShortName);
            _title.text = file.Name;
            string plain = Regex.Replace(body.Replace("<page>", "\n\n"), @"<pos=\d+>", "    ");
            _document.ShowText(plain);
        }
    }
}
