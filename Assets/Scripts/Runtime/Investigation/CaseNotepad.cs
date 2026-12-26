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

        /// <summary>파일 file의 제목과 본문을 메모장에 표시하고 접수기록에는 추가 내용 suffix를 붙인다.</summary>
        internal void Read(CaseFile file, string suffix)
        {
            File = file;
            _window.RefreshTitle(file.ShortName);
            _title.text = file.Name;

            string[] sections = (file.Body + suffix).Split(new[] { "<page>" }, StringSplitOptions.None);
            for (int i = 0; i < sections.Length; i++)
                sections[i] = FormatSection(sections[i], i == 0, file.Id == CaseFile.AUTOPSY);
            _document.ShowText(string.Join("\n\n", sections));
        }

        /// <summary>section의 첫 줄을 first에 따라 제목 또는 소제목으로 강조하고 compact이면 단서 대조용으로 줄 간격을 좁힌 본문을 반환한다.</summary>
        private static string FormatSection(string section, bool first, bool compact)
        {
            int end = section.IndexOf('\n');
            string heading = end < 0 ? section : section.Substring(0, end);
            string body = end < 0 ? "" : section.Substring(end).TrimStart('\r', '\n');
            string title = first
                ? $"<size=145%><b><color=#172E4D>{heading}</color></b></size>"
                : $"<size=125%><b><color=#224D70>{heading}</color></b></size>";
            if (body.Length == 0) return title;

            body = Regex.Replace(body, @"(?m)^([^\n<]+?)(?: {3,}|　)", "<b><color=#304B60>$1</color></b> <pos=130>");
            if (compact) return title + "\n<line-height=23>" + body + "</line-height>";
            return title + "\n<size=45%>\n</size>" + body;
        }
    }
}
