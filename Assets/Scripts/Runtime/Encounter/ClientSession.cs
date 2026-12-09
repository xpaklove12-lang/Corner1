using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 지금 만나는 손님을 맡는다. 케이스 불러오기, 이름과 이름 숨기기, 문구의 손님 이름 채우기, 손님별 문구, 결말 목록이다.
    /// 손님이 없으면 디렉터 Inspector의 기본 문구를 쓴다.
    /// </summary>
    public class ClientSession
    {
        /// <summary>공용 문구의 손님 이름 칸</summary>
        private const string CLIENT_VAR = "client";
        /// <summary>공용 문구의 손님 3인칭 칸</summary>
        private const string CLIENT_PRONOUN_VAR = "client_pron";

        private readonly EncounterContext _ctx;
        // 케이스의 회차 CSV에서 읽은 열쇠 파편 Flag ID (비면 파편 조건 없음)
        private string _keyFlag = "";
        // 손님이 자기 이름을 말하기 전이라 이름을 ???로 보이는 중인지
        private bool _nameHidden;

        /// <summary>
        /// 손님 정보를 읽을 묶음을 받아 만든다.
        /// ctx를 사용하며, 읽을 대상을 정한다.
        /// </summary>
        public ClientSession(EncounterContext ctx) => _ctx = ctx;

        private IEncounterSetup Setup => _ctx.Setup;

        /// <summary>지금 눈 속에 불러온 손님</summary>
        public ClientCase ActiveCase => Setup.ActiveCase;

        /// <summary>지금 손님의 대화 (CSV를 읽은 것)</summary>
        public DialogueScript Script => ActiveCase != null ? ActiveCase.Script : null;

        /// <summary>지금 손님의 결말 목록 (엔딩 CSV가 바뀌면 바로 반영된다)</summary>
        public List<EndingDef> Endings => ActiveCase != null ? ActiveCase.Endings : Setup.Endings;

        /// <summary>손님의 의심이 풀려 숨은 벽을 보여 줄 때인지. 의심 플래그가 없는 손님은 처음부터 풀린 것으로 본다.</summary>
        public bool DoubtCleared => ActiveCase == null || string.IsNullOrEmpty(ActiveCase.DoubtFlag) || Flags.IsOn(ActiveCase.DoubtFlag);

        public string IdleSituation => ActiveCase != null && !string.IsNullOrEmpty(ActiveCase.IdleSituation) ? ActiveCase.IdleSituation : Setup.IdleSituation;
        public string IntroText => ActiveCase != null && !string.IsNullOrEmpty(ActiveCase.IntroMessage) ? ActiveCase.IntroMessage : Setup.IntroMessage;
        public string AbyssText => ActiveCase != null && !string.IsNullOrEmpty(ActiveCase.AbyssMessage) ? ActiveCase.AbyssMessage : Setup.AbyssMessage;

        /// <summary>문구에 쓰는 손님 이름</summary>
        public string Name => _ctx.Person != null ? _ctx.Person.DisplayName : ActiveCase != null ? ActiveCase.PersonName : "그 사람";

        /// <summary>대화창 이름 칸에 쓸 지금 손님 이름(원래 이름). 자기 이름을 말하기 전이면 ???이다.</summary>
        public string SpeakerName => _nameHidden ? Strings.UNKNOWN_SPEAKER : _ctx.Person != null ? _ctx.Person.DisplayName : ActiveCase != null ? ActiveCase.PersonName : "";

        /// <summary>지금 손님이 자기 이름을 말하기 전이라 대화창 이름을 숨기는 중인지</summary>
        public bool NameHidden => _nameHidden;

        /// <summary>
        /// 지금 상담의 설정대로 이름 숨김을 처음 상태로 둔다.
        /// ActiveCase를 사용하며, _nameHidden을 바꾼다.
        /// </summary>
        public void ResetNameHidden() => _nameHidden = ActiveCase != null && ActiveCase.HideNameUntilIntro;

        /// <summary>
        /// 손님 한 명의 데이터(이름, 결말, 열쇠 파편, 손님별 문구)를 읽고 그 손님의 파편 묶음만 켠다. 미로와 만남 되돌리기는 디렉터가 한다.
        /// c를 사용하며, 지금 손님, 이름 표시, 결말과 열쇠 파편, 손님별 문구, 파편 묶음의 활성 상태를 바꾼다.
        /// </summary>
        public void Load(ClientCase c)
        {
            Setup.ActiveCase = c;
            if (_ctx.Person != null) _ctx.Person.DisplayName = c.PersonName;
            _nameHidden = c.HideNameUntilIntro;
            Setup.Endings = c.Endings;
            // 엔딩 판정 기준은 열쇠 파편만 읽는다. 열쇠 파편을 못 찾으면 알리고, 파편 조건은 충족되지 않은 것으로 본다.
            _keyFlag = c.KeyFlag;
            Setup.KeyFragment = c.FindKeyFragment(out string keyError);
            if (keyError.Length > 0) Debug.LogError($"[엔딩 판정] {keyError} truth 엔딩은 나오지 않는다.", c);
            if (!string.IsNullOrEmpty(c.IntroMessage)) Setup.IntroMessage = c.IntroMessage;
            if (!string.IsNullOrEmpty(c.IdleSituation)) Setup.IdleSituation = c.IdleSituation;
            if (!string.IsNullOrEmpty(c.AbyssMessage)) Setup.AbyssMessage = c.AbyssMessage;

            ClientCase[] all = UnityEngine.Object.FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ClientCase other in all)
                foreach (GameObject g in other.FragmentGroups)
                    if (g != null && g.activeSelf != (other == c)) g.SetActive(other == c);
        }

        /// <summary>
        /// 진짜 결말에 필요한 열쇠 파편을 주웠는지 판단한다. key_flag가 정해져 있으면 그 파편을 주웠을 때만 충족되고, 파편을 못 찾았으면 충족되지 않는다.
        /// _keyFlag와 열쇠 파편을 사용하며, 충족되면 true를 반환한다.
        /// </summary>
        public bool KeyFragmentCollected()
        {
            MemoryFragment key = Setup.KeyFragment;
            return string.IsNullOrEmpty(_keyFlag) ? key == null || key.Collected : key != null && key.Collected;
        }

        /// <summary>
        /// 결말 목록에서 id로 결말을 찾는다.
        /// id를 사용하며, 찾은 EndingDef 또는 null을 반환한다.
        /// </summary>
        public EndingDef FindEnding(string id)
        {
            List<EndingDef> list = Endings;
            if (list == null || string.IsNullOrEmpty(id)) return null;
            foreach (EndingDef e in list) if (e != null && e.Id == id) return e;
            return null;
        }

        /// <summary>
        /// 공용 문구 속 {client}(손님 이름)와 {client_pron}(손님 3인칭) 칸을 지금 손님의 현재 언어 값으로 채운다.
        /// s와 지금 케이스를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public string Personalize(string s) => PersonalizeFor(ActiveCase, s);

        /// <summary>
        /// Personalize와 같지만 지금 손님 대신 c의 이름과 3인칭으로 채운다. {client|이/가}처럼 조사를 함께 적으면 이름 받침에 맞춰 붙인다.
        /// 대화 기록처럼 나중에 다시 그리는 글이, 그 뒤에 바뀐 손님 이름을 쓰지 않게 할 때 쓴다.
        /// c와 s를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public static string PersonalizeFor(ClientCase c, string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            // 대사 파일의 거짓말 부분 표시는 글에 보이지 않게 지운다.
            s = s.Replace("<lie>", "").Replace("</lie>", "");
            if (c == null) return s;
            string name = c.PersonName;
            s = Strings.Fill(s, CLIENT_PRONOUN_VAR, Strings.Get(Strings.PRONOUN_PREFIX + name, c.Pronoun));
            return Strings.Fill(s, CLIENT_VAR, Strings.Name(name));
        }

        /// <summary>
        /// 대화 기록에 남길 글을 가져오는 방법을 만든다. 남기는 때의 손님을 붙잡아 두고, 기록 창이 그릴 때마다 현재 언어로 다시 채운다.
        /// text(글을 돌려주는 방법)와 지금 손님을 사용하며, 기록용 글 가져오기를 반환한다.
        /// </summary>
        public Func<string> LogText(Func<string> text)
        {
            ClientCase c = ActiveCase;
            return () => PersonalizeFor(c, text());
        }

        /// <summary>
        /// 이름을 숨긴 동안 line이 손님이 자기 이름을 말하는 줄이면 이름을 보이게 한다.
        /// line과 지금 손님 이름을 사용하며, _nameHidden을 바꾼다.
        /// </summary>
        public void RevealNameIfSaid(string line)
        {
            if (_nameHidden && SaysName(line)) _nameHidden = false;
        }

        /// <summary>
        /// line이 지금 손님이 하는 말이고 그 안에 손님 이름(원래 이름이나 지금 언어 이름)이 들어 있는지 돌려준다.
        /// line과 지금 케이스의 이름을 사용하며, 이름을 말하는 줄이면 true를 반환한다.
        /// </summary>
        private bool SaysName(string line)
        {
            if (ActiveCase == null || string.IsNullOrEmpty(line) || !IsSpokenLine(line)) return false;
            string name = ActiveCase.PersonName;
            return line.Contains(name) || line.Contains(Strings.Name(name));
        }

        /// <summary>
        /// 대화 칸의 줄이 손님이 소리 내어 한 말인지 판단한다. 첫 줄이 큰따옴표로 시작하면 말이다.
        /// text를 사용하며, 말이면 true를 반환한다.
        /// </summary>
        public static bool IsSpokenLine(string text)
        {
            string first = text.Split('\n')[0].TrimStart();
            return first.StartsWith("\"") || first.StartsWith("“");
        }

        /// <summary>
        /// text의 첫 줄이 지금 손님 대사 파일에서 주인공의 생각으로 표시한 줄인지 본다. 첫 줄 뒤에 붙는 안내 문구는 보지 않는다.
        /// text와 지금 케이스의 대화, 엔딩 문구를 사용하며, 생각 줄이면 true를 반환한다.
        /// </summary>
        public bool IsPlayerThought(string text)
        {
            DialogueScript script = Script;
            if (script == null || string.IsNullOrEmpty(text)) return false;
            string first = text.Split('\n')[0];
            return script.IsThought(first) || ActiveCase.EndingData.IsThought(first);
        }

        /// <summary>
        /// text의 첫 줄이 지금 손님 대사 파일에서 손님의 거짓말(speaker=lie)로 표시한 줄인지 본다.
        /// text와 지금 케이스의 대화를 사용하며, 거짓말 줄이면 true를 반환한다.
        /// </summary>
        public bool IsLieLine(string text)
        {
            DialogueScript script = Script;
            if (script == null || string.IsNullOrEmpty(text)) return false;
            return script.IsLie(text.Split('\n')[0]);
        }

        /// <summary>
        /// 계산 플래그의 condition에서 쓰는 수치를 알려준다. 신뢰(trust)는 값을 주지 않아 신뢰로 계산하는 플래그는 늘 꺼져 있다.
        /// name(dilation)을 사용하며, 지금 상대의 값 또는 null을 반환한다.
        /// </summary>
        public float? FlagValue(string name)
        {
            switch (name)
            {
                case "dilation": return _ctx.Person != null ? _ctx.Person.Dilation : (float?)null;
                default: return null;
            }
        }
    }
}
