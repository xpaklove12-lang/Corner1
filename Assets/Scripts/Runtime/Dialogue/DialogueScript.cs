using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv)에서 scene, choice, reply 줄을 읽은 결과.
    /// scene 줄이 장면 하나를 열고 text 칸이 그 장면의 상황 글이다. 그 아래 choice 줄이 선택지 하나, choice 바로 아래 reply 줄이 그 선택지의 반응 한 줄이다.
    /// scene 열: id, text, back, trigger, speaker. choice 열: id(비우거나 장면 id), text, need, set, dilation, goto, ending, ending_need, emotion. reply 열: text, speaker.
    /// scene과 reply의 speaker가 player면 그 상황 글이나 반응 줄은 주인공의 생각이다.
    /// 첫 장면 중 trigger가 없는 장면이 시작 장면이다. trigger가 있는 장면은 미로 스테이지에서 그 계기가 생길 때 들어오고, 선택지가 없으면 상황 글을 한마디로 보여 준다.
    /// 자세한 규칙은 Data/README.md에 있다.
    /// </summary>
    public class DialogueScript
    {
        /// <summary>시작 장면이 아닌 곳에서 자동으로 붙는 뒤로가기 말</summary>
        public const string DefaultBackLabel = "다른 질문을 해볼까요?";

        /// <summary>back 칸에 이 값을 쓰면 그 장면에선 뒤로가기를 붙이지 않는다</summary>
        public const string NoBack = "-";

        /// <summary>back 칸에 이 값을 쓰면 그 장면에선 뒤로가기도, 처음 이야기로 돌아가는 공통 선택지도 붙이지 않는다</summary>
        public const string NoExit = "none";

        /// <summary>goto 칸에 이 값을 쓰면 그 선택지의 반응 뒤에 미로 스테이지를 시작한다</summary>
        public const string MazeGoto = "@maze";

        /// <summary>goto 칸에 이 값을 쓰면 그 선택지의 반응 뒤에 화면이 어두워지고 다음 씬으로 넘어간다</summary>
        public const string NextSceneGoto = "@next";

        /// <summary>한마디 장면의 speaker 칸에 이 값을 쓰면 주인공의 말로 기록한다</summary>
        public const string PlayerSpeaker = "player";

        /// <summary>선택지 하나</summary>
        public class Choice
        {
            public string Text;
            public string Response;
            public string[] Need = Array.Empty<string>();
            public string[] Set = Array.Empty<string>();
            public float Dilation;
            public string Goto;
            public string Ending;
            /// <summary>고른 뒤 ending으로 갈지 가르는 조건. 비면 고르는 즉시 ending으로 간다.</summary>
            public string[] EndingNeed = Array.Empty<string>();
            // 고른 뒤 내담자의 감정 추가 (비었거나 정해지지 않은 값이면 null)
            public ClientEmotion? Emotion;
            public int Line;
        }

        /// <summary>장면 하나</summary>
        public class Node
        {
            public string Id;
            /// <summary>상황 글의 마지막 줄 (선택지와 함께 보이는 줄). 한 줄 장면이면 그 줄이다.</summary>
            public string Situation;
            /// <summary>상황 글의 모든 줄 (순서대로 한 줄씩 넘긴 뒤 마지막 줄에서 선택지를 보인다)</summary>
            public readonly List<string> SituationLines = new List<string>();
            public string BackLabel;
            /// <summary>미로 스테이지에서 이 장면에 들어오는 계기. 비면 시작 대화나 goto로 이어지는 장면이다.</summary>
            public string Trigger = "";
            /// <summary>한마디를 하는 사람. 비면 서술, player면 주인공, 그 밖에는 그 인물의 원래 이름이다.</summary>
            public string Speaker = "";
            public int Line;
            public readonly List<Choice> Choices = new List<Choice>();

            /// <summary>선택지 없이 situation만 한마디로 보여 주는 장면인지</summary>
            public bool IsBark => Choices.Count == 0;
        }

        private readonly List<Node> _nodes = new List<Node>();
        private readonly Dictionary<string, Node> _byId = new Dictionary<string, Node>();
        // speaker 칸에 player를 적은 상황 글과 반응 줄. 책상 화면에서 손님 그림을 어둡게 할 줄이다.
        private readonly HashSet<string> _thoughtLines = new HashSet<string>();
        private readonly Dictionary<string, string> _poses = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _replyTriggers = new Dictionary<string, string>();

        public string Name { get; private set; }
        public IReadOnlyList<Node> Nodes => _nodes;
        /// <summary>시작 장면. trigger가 없는 첫 장면이다.</summary>
        public Node Root => _nodes.Find(n => n.Trigger.Length == 0);
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// id로 장면을 찾는다.
        /// id를 사용하며, 찾은 장면 또는 null을 반환한다.
        /// </summary>
        public Node Find(string id) => !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out Node n) ? n : null;

        /// <summary>
        /// 계기로 들어오는 장면을 찾는다. 같은 계기의 장면이 여럿이면 CSV에서 먼저 나온 장면이다.
        /// trigger를 사용하며, 찾은 장면 또는 null을 반환한다.
        /// </summary>
        public Node FindTrigger(string trigger) => string.IsNullOrEmpty(trigger) ? null : _nodes.Find(n => n.Trigger == trigger);

        /// <summary>
        /// 대사 파일에서 주인공의 생각(speaker=player)으로 표시한 상황 글이나 반응 줄인지 본다.
        /// line(대화 칸에 뜬 한 줄)을 사용하며, 생각 줄이면 true를 반환한다.
        /// </summary>
        public bool IsThought(string line) => _thoughtLines.Contains(line);

        /// <summary>대화 칸의 line에 지정된 인물 표정 키를 반환한다. 지정이 없으면 빈 문자열을 반환한다.</summary>
        internal string PoseFor(string line) => !string.IsNullOrEmpty(line) && _poses.TryGetValue(line, out string pose) ? pose : "";

        /// <summary>반응 줄 line을 표시하기 전에 보낼 소리 신호를 반환한다. 지정하지 않은 줄은 빈 문자열을 반환한다.</summary>
        internal string ReplyTriggerFor(string line) =>
            !string.IsNullOrEmpty(line) && _replyTriggers.TryGetValue(line, out string trigger) ? trigger : "";

        /// <summary>
        /// 이 대화에서 선택지가 켜는 플래그를 모두 모은다.
        /// 입력값은 없으며, 플래그 id 집합을 반환한다.
        /// </summary>
        public HashSet<string> FlagsSet()
        {
            var set = new HashSet<string>();
            foreach (Node n in _nodes) foreach (Choice c in n.Choices) foreach (string f in c.Set) set.Add(f);
            return set;
        }

        // 읽은 결과를 TextAsset마다 기억한다. 에디터에서 CSV가 다시 임포트되면 Invalidate로 지운다.
        private static readonly Dictionary<TextAsset, DialogueScript> Cache = new Dictionary<TextAsset, DialogueScript>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        /// <summary>
        /// 기억해 둔 대화를 모두 지운다. 다음에 Get을 부르면 CSV를 다시 읽는다.
        /// </summary>
        public static void Invalidate() => Cache.Clear();

        /// <summary>
        /// CSV를 읽은 대화를 가져온다. 처음 한 번만 읽고 그다음부터는 기억해 둔 것을 쓴다.
        /// asset을 사용하며, 대화 또는 null을 반환한다. 오류는 Console에 한 번 보여준다.
        /// </summary>
        public static DialogueScript Get(TextAsset asset)
        {
            if (asset == null) return null;
            if (Cache.TryGetValue(asset, out DialogueScript s)) return s;
            s = Parse(asset);
            Cache[asset] = s;
            foreach (string e in s.Errors) Debug.LogError($"[대화 CSV] {asset.name}: {e}", asset);
            return s;
        }

        /// <summary>
        /// CSV를 읽어 장면과 선택지를 만들고 틀린 곳을 찾는다.
        /// asset을 사용하며, 새 대화를 반환한다.
        /// </summary>
        public static DialogueScript Parse(TextAsset asset)
        {
            var s = new DialogueScript { Name = asset != null ? asset.name : "" };
            List<Csv.Row> all = Csv.Read(asset, s.Errors);
            if (all.Count > 0 && !all[0].Has(Csv.SECTION)) s.Errors.Add($"머리글에 {Csv.SECTION} 열이 없다.");

            Node node = null;
            Choice choice = null;
            foreach (Csv.Row r in all)
            {
                string section = r[Csv.SECTION].ToLowerInvariant();
                if (r["pose"].Length > 0 && r["text"].Length > 0) s._poses[Text(r["text"])] = r["pose"];
                if (section == Csv.SECTION_SCENE)
                {
                    if (node != null && node.Choices.Count == 0 && r["id"] == node.Id)
                    {
                        AddSceneLine(s, r, node);
                    }
                    else
                    {
                        node = ReadScene(s, r);
                        choice = null;
                    }
                }
                else if (section == Csv.SECTION_CHOICE)
                {
                    choice = ReadChoice(s, r, node);
                }
                else if (section == Csv.SECTION_REPLY)
                {
                    AddReply(s, r, choice);
                }
                else
                {
                    if (section == Csv.SECTION_OLD_DIALOGUE) s.Errors.Add($"{r.Line}행 dialogue 줄은 옛 형식이다. scene, choice, reply 줄로 나눠 쓴다.");
                    // 다른 종류의 줄이 끼면 위의 장면과 선택지는 거기서 끝난다.
                    node = null;
                    choice = null;
                }
            }

            foreach (Node n in s._nodes)
            {
                // 선택지 없는 장면은 trigger가 있을 때만 한마디로 쓴다.
                if (n.Choices.Count == 0 && n.Trigger.Length == 0) s.Errors.Add($"{n.Line}행 '{n.Id}' 장면에 선택지가 없다.");
                if (n.IsBark && n.Trigger.Length > 0 && string.IsNullOrEmpty(n.Situation)) s.Errors.Add($"{n.Line}행 '{n.Id}' 한마디 장면의 scene 줄에 상황 글(text)이 없다.");
                if (n.Choices.Count > 3) s.Errors.Add($"{n.Line}행 '{n.Id}' 장면의 선택지가 {n.Choices.Count}개다. 뒤로가기를 빼고 3개까지 넣을 수 있다.");
                foreach (Choice c in n.Choices)
                {
                    if (c.Goto.Length > 0 && c.Goto != MazeGoto && c.Goto != NextSceneGoto && s.Find(c.Goto) == null) s.Errors.Add($"{c.Line}행 goto '{c.Goto}' 장면이 없다.");
                    // 결과 분기 조건이 있으면 조건이 맞지 않을 때 goto로 가므로 함께 쓸 수 있다.
                    if (c.Goto.Length > 0 && c.Ending.Length > 0 && c.EndingNeed.Length == 0) s.Errors.Add($"{c.Line}행 goto와 ending을 함께 쓸 수 없다 (ending이 먼저 실행된다). 함께 쓰려면 ending_need를 채운다.");
                    if (c.EndingNeed.Length > 0 && c.Ending.Length == 0) s.Errors.Add($"{c.Line}행 ending_need는 ending이 있는 선택지에만 쓴다.");
                }
            }
            return s;
        }

        /// <summary>
        /// scene 줄을 읽어 새 장면을 연다.
        /// s와 r(id, text, back, trigger, speaker 칸)을 사용하며, 만든 장면을 s에 더해 반환하고 문제가 있으면 null을 반환한다.
        /// </summary>
        private static Node ReadScene(DialogueScript s, Csv.Row r)
        {
            string id = r["id"];
            if (id.Length == 0) { s.Errors.Add($"{r.Line}행 scene 줄의 id 칸이 비어 있다."); return null; }
            if (s._byId.TryGetValue(id, out Node old)) { s.Errors.Add($"{r.Line}행 '{id}' 장면이 이미 {old.Line}행에 있다."); return null; }

            var node = new Node
            {
                Id = id,
                Situation = Text(r["text"]),
                Trigger = r["trigger"],
                Speaker = r["speaker"],
                Line = r.Line,
            };
            if (r["back"].Length > 0) node.BackLabel = Text(r["back"]);
            if (node.Situation.Length > 0) node.SituationLines.Add(node.Situation);
            if (node.Speaker == PlayerSpeaker && node.Situation.Length > 0) s._thoughtLines.Add(node.Situation);
            s._byId[id] = node;
            s._nodes.Add(node);
            return node;
        }

        /// <summary>
        /// 바로 위 장면과 같은 id로 이어지는 scene 줄을 그 장면의 다음 상황 글 줄로 더한다.
        /// s, r, node를 사용하며, node.SituationLines와 node.Situation을 갱신한다.
        /// </summary>
        private static void AddSceneLine(DialogueScript s, Csv.Row r, Node node)
        {
            if (r["back"].Length > 0 || r["trigger"].Length > 0)
                s.Errors.Add($"{r.Line}행 '{node.Id}' 장면의 back/trigger는 첫 줄({node.Line}행)에만 쓴다.");
            string line = Text(r["text"]);
            if (line.Length == 0) return;
            node.SituationLines.Add(line);
            node.Situation = line;
            string speaker = r["speaker"].Length > 0 ? r["speaker"] : node.Speaker;
            if (speaker == PlayerSpeaker) s._thoughtLines.Add(line);
        }

        /// <summary>
        /// choice 줄을 읽어 바로 위 장면에 선택지를 더한다.
        /// s, r(id, text, need, set, dilation, goto, ending, ending_need, emotion 칸), node를 사용하며, 만든 선택지를 반환하고 문제가 있으면 null을 반환한다.
        /// </summary>
        private static Choice ReadChoice(DialogueScript s, Csv.Row r, Node node)
        {
            if (node == null) { s.Errors.Add($"{r.Line}행 choice 줄 위에 scene 줄이 없다."); return null; }
            if (r["id"].Length > 0 && r["id"] != node.Id) { s.Errors.Add($"{r.Line}행 choice 줄의 id '{r["id"]}'가 위 장면 '{node.Id}'와 다르다."); return null; }
            if (r["text"].Length == 0) { s.Errors.Add($"{r.Line}행 choice 줄의 text 칸이 비어 있다."); return null; }

            var choice = new Choice
            {
                Text = Text(r["text"]),
                Response = "",
                Need = r.List("need"),
                Set = r.List("set"),
                Dilation = r.Float("dilation", s.Errors),
                Goto = r["goto"],
                Ending = r["ending"],
                EndingNeed = r.List("ending_need"),
                Emotion = ReadEmotion(r, s.Errors),
                Line = r.Line,
            };
            node.Choices.Add(choice);
            return choice;
        }

        /// <summary>
        /// reply 줄의 글을 바로 위 선택지의 반응 끝에 한 줄로 붙인다. speaker 칸이 player면 그 줄을 주인공의 생각으로 기억한다.
        /// s, r(text, speaker 칸), choice를 사용하며, choice.Response와 생각 줄 목록을 바꾸고 문제가 있으면 s.Errors에 남긴다.
        /// </summary>
        private static void AddReply(DialogueScript s, Csv.Row r, Choice choice)
        {
            if (choice == null) { s.Errors.Add($"{r.Line}행 reply 줄 위에 choice 줄이 없다."); return; }
            string line = Text(r["text"]);
            if (line.Length == 0) { s.Errors.Add($"{r.Line}행 reply 줄의 text 칸이 비어 있다."); return; }
            string speaker = r["speaker"];
            if (speaker.Length > 0 && speaker != PlayerSpeaker) s.Errors.Add($"{r.Line}행 reply 줄의 speaker는 비우거나 {PlayerSpeaker}(주인공의 생각)만 쓴다: {speaker}");
            if (speaker == PlayerSpeaker) s._thoughtLines.Add(line);
            if (r["trigger"].Length > 0) s._replyTriggers[line] = r["trigger"];
            choice.Response = choice.Response.Length == 0 ? line : choice.Response + "\n" + line;
        }

        /// <summary>
        /// 칸 글을 화면용으로 다듬는다. 칸 안에 직접 적은 \n은 줄바꿈으로 바꾼다.
        /// s를 사용하며, 바뀐 글을 반환한다.
        /// </summary>
        private static string Text(string s) => s.Replace("\\n", "\n");

        /// <summary>
        /// 선택지 행의 emotion 칸을 감정으로 읽는다. 정해지지 않은 값은 오류로 남기고 감정을 바꾸지 않는다.
        /// r과 errors를 사용하며, 감정 또는 (비었거나 틀린 값이면) null을 반환한다.
        /// </summary>
        private static ClientEmotion? ReadEmotion(Csv.Row r, List<string> errors)
        {
            string v = r["emotion"];
            if (v.Length == 0) return null;
            if (ClientEmotionCsv.TryParse(v, out ClientEmotion e)) return e;
            errors.Add($"{r.Line}행 emotion '{v}'는 정해진 값({ClientEmotionCsv.VALUES})이 아니다.");
            return null;
        }
    }
}
