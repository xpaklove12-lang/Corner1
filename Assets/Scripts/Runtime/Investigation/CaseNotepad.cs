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
        private ForensicTabs _tabs;
        private ForensicTabs.Page _page;

        internal DesktopWindow Window => _window;
        internal CaseFile File { get; private set; }

        /// <summary>desktop의 창 조작을 이 문서의 제목줄 단추에 연결한다.</summary>
        internal void Bind(CaseDesktop desktop)
        {
            _minimize.onClick.AddListener(desktop.MinimizeWindow);
            _close.onClick.AddListener(desktop.CloseWindow);
            _tabs = _window.GetComponent<ForensicTabs>();
            _tabs.Bind(ShowPage);
        }

        /// <summary>파일 file을 열고 접수기록에는 추가 내용 suffix를 붙인다. 언어를 갱신할 때는 keepPage로 검안 쪽을 유지한다.</summary>
        internal void Read(CaseFile file, string suffix, bool keepPage)
        {
            File = file;
            _window.RefreshTitle(file.ShortName);
            _title.text = file.Name;
            if (file.Id == CaseFile.AUTOPSY)
                ShowPage(keepPage ? _page : ForensicTabs.Page.Summary);
            else
            {
                _tabs.Show(null);
                ShowBody(file.Body + suffix);
            }
        }

        /// <summary>고른 쪽 page를 현재 검안 파일에서 읽고 원문에 서식 용지가 있으면 해당 용지와 확대 도판을 연결한다.</summary>
        private void ShowPage(ForensicTabs.Page page)
        {
            _page = page;
            _tabs.Show(page);
            string body = page switch
            {
                ForensicTabs.Page.Exam => File.Exam,
                ForensicTabs.Page.Findings => File.Case.ExternalFindings,
                _ => File.Body
            };
            if (body.Contains("<line-height="))
            {
                bool findings = page == ForensicTabs.Page.Findings;
                _document.ShowText(body, findings ? File.Case.FindingsPaper : File.Case.ExamPaper,
                    findings ? File.Case.FindingPlates : null);
            }
            else ShowBody(body, page == ForensicTabs.Page.Summary);
        }

        /// <summary>본문 body를 제목과 항목으로 나누고 검안 요약이면 항목 사이의 간격을 줄여 표시한다.</summary>
        private void ShowBody(string body, bool summary = false)
        {
            string[] sections = body.Split(new[] { "<page>" }, StringSplitOptions.None);
            for (int i = 0; i < sections.Length; i++)
                sections[i] = FormatSection(sections[i], i == 0, summary);
            _document.ShowText(string.Join("\n\n", sections));
        }

        /// <summary>section의 첫 줄을 first에 따라 제목 또는 소제목으로 강조하고 값을 같은 열에 정렬한다. summary이면 빈 줄 없이 반환한다.</summary>
        private static string FormatSection(string section, bool first, bool summary)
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
            if (summary) return title + "\n<line-height=23>" + body + "</line-height>";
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
