namespace EyeMaze
{
    /// <summary>메신저로 받는 파일 하나와 그 파일이 속한 사건</summary>
    internal readonly struct CaseFile
    {
        internal const string PROFILE = "case.profile";
        internal const string AUTOPSY = "case.autopsy";
        internal const string EXTERNAL = "case.external";
        internal const string BELONGINGS = "case.belongings";
        internal const string SENT = "case.sent";
        internal const string INBOX = "case.inbox";

        private readonly bool _numbered;

        private string FileText => (Id == PROFILE ? Case.DocumentOf(Id).Title : Case.DocumentOf(Id).File).GetLocalizedString();

        internal CaseDay Case { get; }
        internal string Id { get; }
        /// <summary>사건마다 따로 오는 검안서, 외표 소견서 또는 소지품인지. 거짓이면 그날의 눈이 함께 쓰는 문서다. 같은 곳에서 찾은 시신들의 물건은 누구 것인지 모르므로 함께 쓴다</summary>
        internal bool OwnedByCase => Id == AUTOPSY || Id == EXTERNAL || (Id == BELONGINGS && !Case.SharedMap);
        internal string Name => (_numbered && OwnedByCase ? Case.Number + "_" : "") + FileText;
        internal string AttachmentName => Id == AUTOPSY ? Name + " + " + Case.DocumentOf(EXTERNAL).File.GetLocalizedString() : Name;
        /// <summary>작업 표시줄에 적는 짧은 이름. 번호를 붙이는 파일이면 사건 번호의 끝 두 자리로 어느 눈의 것인지 알린다</summary>
        internal string ShortName
        {
            get
            {
                string label = System.IO.Path.GetFileNameWithoutExtension(FileText);
                label = label.Substring(label.LastIndexOf('_') + 1);
                return _numbered && OwnedByCase ? label + " " + Case.Number[^2..] : label;
            }
        }
        internal string Body => Case.Text(Case.DocumentOf(Id).Body, Id switch
        {
            AUTOPSY => CaseStage.Discovery,
            EXTERNAL => CaseStage.AutopsyReceived,
            "case.lab" => CaseStage.FirstReading,
            _ => CaseStage.Start
        });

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
