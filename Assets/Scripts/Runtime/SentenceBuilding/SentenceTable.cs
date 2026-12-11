using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기 CSV(id, word, with, text, flag, wrong, memo)를 읽는다.
    /// 한 줄은 두 단어(word, with)가 만나면 생기는 문장(text)이다. 같은 id의 줄들이 꺼낼 말 한 줄을 이루고, word는 그 줄을 정하는 단어로 모두 같다.
    /// flag와 wrong을 적은 줄이 맞는 짝이고, 나머지는 틀린 짝이다. 장소 질문은 word 없이 text만 둔다.
    /// </summary>
    public class SentenceTable
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _flags = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _wrongFlags = new Dictionary<string, string>();
        private readonly Dictionary<string, List<Pair>> _pairs = new Dictionary<string, List<Pair>>();

        /// <summary>두 단어와 그 둘이 만나 생기는 문장</summary>
        public class Pair
        {
            public string Word { get; }
            public string With { get; }
            public string Text { get; }
            public bool Correct { get; }

            /// <summary>
            /// 짝 하나를 만든다.
            /// word(줄을 정하는 단어), with(짝 단어), text(문장), correct(맞는 짝인지)를 사용하며, 각 값을 담는다.
            /// </summary>
            public Pair(string word, string with, string text, bool correct)
            {
                Word = word;
                With = with;
                Text = text;
                Correct = correct;
            }
        }

        /// <summary>
        /// CSV를 읽어 표를 만든다. 읽기 오류, 줄마다 맞는 짝이 하나가 아니거나 줄을 정하는 단어가 다른 것,
        /// 두 줄이 같은 줄 단어를 쓰는 것, 맞는 짝에 wrong 플래그가 없는 것은 경고로 남긴다.
        /// csv를 사용하며, _texts, _flags, _wrongFlags, _pairs를 채운다.
        /// </summary>
        public SentenceTable(TextAsset csv)
        {
            var errors = new List<string>();
            foreach (Csv.Row row in Csv.Read(csv, errors))
            {
                string id = row["id"];
                if (string.IsNullOrEmpty(id)) continue;
                string word = row["word"];
                if (string.IsNullOrEmpty(word))
                {
                    _texts[id] = row["text"];
                    continue;
                }
                bool correct = !string.IsNullOrEmpty(row["flag"]);
                if (correct)
                {
                    _flags[id] = row["flag"];
                    _wrongFlags[id] = row["wrong"];
                    if (string.IsNullOrEmpty(row["wrong"])) errors.Add($"{row.Line}행 '{id}' 맞는 짝에 wrong 플래그가 없다. 틀린 짝으로 만든 문장이 상담에서 ???로 남는다.");
                }
                if (!_pairs.TryGetValue(id, out List<Pair> pairs)) _pairs[id] = pairs = new List<Pair>();
                pairs.Add(new Pair(word, row["with"], row["text"], correct));
            }
            var lineOfWord = new Dictionary<string, string>();
            foreach (KeyValuePair<string, List<Pair>> line in _pairs)
            {
                string lineWord = line.Value[0].Word;
                if (lineOfWord.TryGetValue(lineWord, out string other)) errors.Add($"'{other}' 줄과 '{line.Key}' 줄이 같은 word '{lineWord}'를 쓴다. 판에는 그 단어가 하나만 떠서 두 줄을 다 채울 수 없다.");
                else lineOfWord[lineWord] = line.Key;
                int correctCount = 0;
                foreach (Pair pair in line.Value)
                {
                    if (pair.Correct) correctCount++;
                    if (pair.Word != lineWord) errors.Add($"'{line.Key}' 줄의 word가 '{lineWord}'와 '{pair.Word}'로 다르다. 한 줄의 word는 모두 같아야 한다.");
                }
                if (correctCount != 1) errors.Add($"'{line.Key}' 줄에 flag를 적은 맞는 짝이 {correctCount}개다. 한 줄에 하나만 둔다.");
            }
            foreach (string e in errors) Debug.LogWarning($"[{csv.name}] {e}", csv);
        }

        /// <summary>
        /// id의 글을 찾는다. 장소 질문처럼 word 없이 적은 줄의 글이다.
        /// id를 사용하며, 글을 반환한다. 없으면 빈 글이다.
        /// </summary>
        public string TextOf(string id) => !string.IsNullOrEmpty(id) && _texts.TryGetValue(id, out string s) ? s : "";

        /// <summary>
        /// id 줄에서 맞는 짝으로 문장을 만들면 켤 플래그를 찾는다.
        /// id를 사용하며, 플래그 id를 반환한다. 없으면 빈 글이다.
        /// </summary>
        public string FlagOf(string id) => !string.IsNullOrEmpty(id) && _flags.TryGetValue(id, out string s) ? s : "";

        /// <summary>
        /// id 줄에서 틀린 짝으로 문장을 만들면 켤 플래그를 찾는다.
        /// id를 사용하며, 플래그 id를 반환한다. 없으면 빈 글이다.
        /// </summary>
        public string WrongFlagOf(string id) => !string.IsNullOrEmpty(id) && _wrongFlags.TryGetValue(id, out string s) ? s : "";

        /// <summary>
        /// id 줄의 짝 목록을 찾는다.
        /// id를 사용하며, 짝 목록을 반환한다. 없으면 빈 목록이다.
        /// </summary>
        public IReadOnlyList<Pair> PairsOf(string id) => !string.IsNullOrEmpty(id) && _pairs.TryGetValue(id, out List<Pair> s) ? s : (IReadOnlyList<Pair>)Array.Empty<Pair>();
    }
}
