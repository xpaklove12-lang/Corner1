namespace EyeMaze
{
    /// <summary>메신저로 받는 파일 하나와 그 파일이 속한 사건</summary>
    [System.Serializable]
    internal struct CaseFile
    {
        internal const string PROFILE = "case.profile";
        internal const string AUTOPSY = "case.autopsy";
        internal const string BELONGINGS = "case.belongings";
        internal const string MESSAGES = "case.messages";
        internal const string WANTED = "case.wanted";
        internal const string JOURNAL = "case.journal";

        private bool _numbered;

        private string FileText => Id == JOURNAL ? FoundationExit.Text("journalFile") :
            (Id == PROFILE ? Case.DocumentOf(Id).Title : Case.DocumentOf(Id).File).GetLocalizedString();

        internal CaseDay Case { get; private set; }
        internal string Id { get; private set; }
        /// <summary>사건별 검안 파일 또는 소지품인지. 같은 곳에서 발견한 소지품은 그날의 눈이 함께 쓴다.</summary>
        internal bool OwnedByCase => Id == AUTOPSY || (Id == BELONGINGS && !Case.SharedMap);
        /// <summary>첨부와 목록, 창 제목에 적는 이름. 여러 사람의 검안 정보는 작업 표시줄과 같게 사건 번호만 적는다.</summary>
        internal string Name
        {
            get
            {
                if (!_numbered || !OwnedByCase) return FileText;
                return Id == AUTOPSY ? Case.Number + System.IO.Path.GetExtension(FileText) : Case.Number + "_" + FileText;
            }
        }
        /// <summary>작업 표시줄의 짧은 이름. 여러 사람의 검안 정보는 사건 번호 전체로 구분한다.</summary>
        internal string ShortName
        {
            get
            {
                if (_numbered && Id == AUTOPSY) return Case.Number;
                string label = System.IO.Path.GetFileNameWithoutExtension(FileText);
                label = label.Substring(label.LastIndexOf('_') + 1);
                // 사건 번호에서 마지막 줄표 뒤만 붙인다.
                return _numbered && OwnedByCase ? label + " " + Case.Number[(Case.Number.LastIndexOf('-') + 1)..] : label;
            }
        }
        internal string Body
        {
            get
            {
                if (Id == JOURNAL) return FoundationJournal.Summary(Case);
                string text = Case.Text(Case.DocumentOf(Id).Body, Id == AUTOPSY ? CaseStage.Discovery : CaseStage.Start);
                return Id == AUTOPSY ? text.Replace("[facility]", Case.Identity.FacilityAt(Case.Identity.Site).GetLocalizedString()) : text;
            }
        }

        /// <summary>사건 day의 파일 id를 가리킨다. numbered가 참이면 사건마다 따로 오는 파일의 이름 앞에 사건 번호를 붙인다.</summary>
        internal CaseFile(CaseDay day, string id, bool numbered)
        {
            Case = day;
            Id = id;
            _numbered = numbered;
        }

        /// <summary>파일 other와 사건, 식별자가 모두 같으면 참을 반환한다.</summary>
        internal bool Same(CaseFile other) => Case == other.Case && Id == other.Id;
    }
}
