using System;
using System.IO;
using System.Text.RegularExpressions;

namespace EyeMaze
{
    /// <summary>
    /// 가져오기 폴더에 놓인 소리 파일 하나를 담는다. 파일 이름 앞머리로 정한 갈래와 이벤트 이름,
    /// wav에서 읽은 채널 수와 길이, 사용자가 적은 출처, 가져올 수 없는 이유를 가진다.
    /// </summary>
    public class SoundImportItem
    {
        private const string NAME_PATTERN = @"^(BGM|SFX|AMB|UI)_([A-Za-z0-9_\-]+)$";

        public string SourcePath { get; }
        public string FileName => Path.GetFileName(SourcePath);
        public string TargetFileName => $"{Group}_{EventName}.wav";
        public string Group { get; } = "";
        public string EventName { get; } = "";
        public string EventPath => $"event:/{Group}/{EventName}";
        public bool Streams => Group == "BGM" || Group == "AMB";
        public bool IsValid => string.IsNullOrEmpty(Problem);

        public string Problem { get; set; } = "";
        public bool Overwrites { get; set; }
        public int Channels { get; set; }
        public int SampleRate { get; set; }
        public double Seconds { get; set; }
        public bool Loop { get; set; }
        /// <summary>반복 구간이 시작하는 지점(초). 0이면 처음부터 끝까지 돌고, 0보다 크면 그 앞부분은 처음 한 번만 난다</summary>
        public double LoopStartSeconds { get; set; }
        public int SourceIndex { get; set; }
        public string Origin { get; set; } = "";
        public string License { get; set; } = "";
        public bool NeedsCredit { get; set; }
        public string Author { get; set; } = "";
        public string CreditText { get; set; } = "";

        /// <summary>
        /// 파일 경로를 받아 이름 앞머리(BGM_, SFX_, AMB_, UI_)로 갈래와 이벤트 이름을 정한다.
        /// wav가 아니거나 이름 규칙에 맞지 않으면 Problem에 이유를 적는다. 음악과 환경음은 반복으로 둔다.
        /// </summary>
        public SoundImportItem(string sourcePath)
        {
            SourcePath = sourcePath;
            if (!string.Equals(Path.GetExtension(sourcePath), ".wav", StringComparison.OrdinalIgnoreCase))
            {
                Problem = "wav 파일이 아니라 가져오지 않습니다.";
                return;
            }

            Match match = Regex.Match(Path.GetFileNameWithoutExtension(sourcePath), NAME_PATTERN, RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                Problem = "이름이 BGM_, SFX_, AMB_, UI_ 중 하나로 시작하지 않거나, 영문·숫자·_·- 밖의 글자가 있어 가져오지 않습니다.";
                return;
            }

            Group = match.Groups[1].Value.ToUpperInvariant();
            EventName = match.Groups[2].Value;
            Loop = Streams;
        }
    }
}
