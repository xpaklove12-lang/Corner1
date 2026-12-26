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

        /// <summary>파일 file의 이름을 제목줄에 표시하고 본문 body의 각 부분을 제목과 항목으로 나눠 메모장에 연다.</summary>
        internal void Read(CaseFile file, string body)
        {
            File = file;
            _window.RefreshTitle(file.ShortName);
            _title.text = file.Name;
            bool external = file.Id == CaseFile.EXTERNAL;
            if ((external || file.Id == CaseFile.AUTOPSY) && body.Contains("<line-height="))
            {
                _document.ShowText(body, external ? file.Case.FindingsPaper : file.Case.ExamPaper,
                    external ? file.Case.FindingPlates : null);
                return;
            }

            string[] sections = body.Split(new[] { "<page>" }, StringSplitOptions.None);
            for (int i = 0; i < sections.Length; i++)
                sections[i] = FormatSection(sections[i], i == 0);
            _document.ShowText(string.Join("\n\n", sections));
        }

        /// <summary>section의 첫 줄을 first에 따라 문서 제목 또는 소제목으로 강조하고 나머지 항목의 값이 같은 위치에서 시작하도록 정렬한다.</summary>
        private static string FormatSection(string section, bool first)
        {
            int end = section.IndexOf('\n');
            string heading = end < 0 ? section : section.Substring(0, end);
            string body = end < 0 ? "" : section.Substring(end).TrimStart('\r', '\n');
            string title = first ? FormatTitle(heading) : $"<size=125%><b><color=#224D70>{heading}</color></b></size>";
            if (body.Length == 0) return title;

            // 검안서의 두 번째 항목과 다음 줄로 이어진 설명도 원래 열을 따라간다.
            body = Regex.Replace(body, @"(?m)^([^\n<]+?)(?:<pos=110>| {3,}|　)", "<b><color=#304B60>$1</color></b> <pos=130>");
            body = body.Replace("<pos=110>", "<pos=130>").Replace("<pos=300>", "  <pos=330><b><color=#304B60>")
                .Replace("<pos=390>", "</color></b> <pos=445>");
            return title + "\n<size=45%>\n</size>" + body;
        }

        /// <summary>첫 줄 heading의 제목을 크게 표시하고 검안서 번호가 있으면 같은 줄 오른쪽에 본문 크기로 배치한다.</summary>
        private static string FormatTitle(string heading)
        {
            string[] parts = heading.Split(new[] { "<pos=365>" }, StringSplitOptions.None);
            string title = $"<size=145%><b><color=#172E4D>{parts[0]}</color></b></size>";
            return parts.Length == 1 ? title : title + $"  <pos=470><color=#455466>{parts[1]}</color>";
        }
    }
}
