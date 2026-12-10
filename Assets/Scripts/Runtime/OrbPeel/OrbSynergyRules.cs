using System;
using System.Collections.Generic;
using System.Globalization;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 선택한 구슬들의 점수를 시너지까지 붙여 계산한다. 시너지는 네 가지다.
    /// 같은 색 구슬이 둘 이상이면 그 색 구슬 점수의 합에 개수에 따른 배수를 곱하고, 같은 숫자 구슬이 둘 이상이면 정해진 수를 더한다.
    /// 여기까지를 소계로 두고, 같은 숫자가 서로 다른 감정으로 있으면 감정 수에 따른 배수를, 1씩 이어지는 숫자가 여럿이면 숫자 수에 따른 배수를, 감정 바퀴에서 이웃한 두 감정이 함께 있으면(복합 감정) 그 수에 따른 배수를 소계에 곱한다.
    /// 점수가 어떻게 만들어졌는지는 한 줄씩 적은 계산 글과, 연출에 쓰는 단계 목록(Step)으로 알려 준다.
    /// </summary>
    [Serializable]
    public class OrbSynergyRules
    {
        /// <summary>점수 연출 단계의 종류. 구슬 하나 더하기, 보너스 더하기, 배수 곱하기</summary>
        public enum StepKind { Orb, Bonus, Multiply }

        /// <summary>점수 연출의 한 단계. 무엇을 더하거나 곱했는지와 그 단계 뒤의 점수다.</summary>
        public readonly struct Step
        {
            /// <summary>단계 종류</summary>
            public StepKind Kind { get; }
            /// <summary>구슬 단계면 눈 속 구슬 번호, 아니면 -1</summary>
            public int OrbIndex { get; }
            /// <summary>화면에 띄울 글(예: "+10.5", "×1.45")</summary>
            public string Text { get; }
            /// <summary>이 단계까지 계산한 점수</summary>
            public int Total { get; }

            /// <summary>
            /// 단계를 만든다.
            /// kind, orbIndex, text, total을 사용하며, 각 값을 정한다.
            /// </summary>
            public Step(StepKind kind, int orbIndex, string text, int total)
            {
                Kind = kind;
                OrbIndex = orbIndex;
                Text = text;
                Total = total;
            }
        }

        // 감정(색) 종류 수
        private const int EMOTION_COUNT = OrbCard.EMOTION_COUNT;
        // 시너지표의 같은 숫자 예(7 + 7)의 숫자 합
        private const int SAME_NUMBER_EXAMPLE_SUM = 14;
        // 시너지표의 같은 색 예(5 + 7)의 숫자 합
        private const int COLOR_EXAMPLE_SUM = 12;
        // 시너지표의 이어진 숫자 예(4 + 5 + 6)의 숫자 수와 합
        private const int RUN_EXAMPLE_COUNT = 3;
        private const int RUN_EXAMPLE_SUM = 15;
        // 시너지 글에서 구슬 이름을 잇는 글자
        private const string JOINER = "·";
        // 계산 글에서 구슬 숫자를 잇는 글자
        private const string PLUS = " + ";

        // 감정 순서대로의 화면 색. 계산 글의 감정 이름에 색을 입히는 데 쓴다. 화면이 한 번 알려 준다.
        private static Color[] s_emotionColors = new Color[0];

        [Header("같은 색")]
        [Tooltip("같은 색(감정) 구슬이 둘 이상이면 그 색 구슬 숫자의 합에 배수를 곱한다")]
        [SerializeField] private bool _multiplySameEmotion = true;
        [Tooltip("같은 색 구슬이 하나 늘 때마다 늘어나는 배수. 배수는 1 + (개수 - 1) x 이 값이다. 1이면 개수만큼 곱해진다")]
        [SerializeField, Range(0f, 2f)] private float _colorStep = 0.75f;

        [Header("같은 숫자")]
        [Tooltip("같은 숫자 구슬이 둘 이상이면 숫자 종류마다 한 번 더하는 점수 (0이면 쓰지 않음)")]
        [SerializeField, Min(0)] private int _sameNumberBonus = 10;
        [Tooltip("같은 숫자가 서로 다른 감정으로 모이면 최종 점수 배수에 숫자마다 (서로 다른 감정 수 - 1) x 이 값을 더한다 (0이면 쓰지 않음)")]
        [SerializeField, Min(0f)] private float _sameNumberColorStep = 0.25f;

        [Header("이어진 숫자")]
        [Tooltip("1씩 이어지는 서로 다른 숫자가 이만큼 이상인 덩어리만 이어진 숫자로 센다 (2 미만이면 쓰지 않음)")]
        [SerializeField, Min(0)] private int _runLength = 3;
        [Tooltip("이어진 숫자 하나마다 최종 점수 배수가 커지는 폭. 배수는 1 + (이어진 숫자 개수 x 이 값)이다 (0이면 쓰지 않음)")]
        [SerializeField, Min(0f)] private float _runStep = 0.15f;

        [Header("복합 감정")]
        [Tooltip("감정 바퀴에서 이웃한 두 감정이 함께 있어 생긴 복합 감정 하나마다 최종 점수 배수가 커지는 폭. 배수는 1 + (복합 감정 수 x 이 값)이다 (0이면 쓰지 않음)")]
        [SerializeField, Min(0f)] private float _dyadStep = 0.2f;

        /// <summary>
        /// 선택한 구슬의 점수를 시너지까지 붙여 계산한다. log를 넘기면 어떤 구슬들로 난 시너지인지 적은 글을, steps를 넘기면 연출 단계(구슬마다 더하기, 보너스, 배수)를 채운다.
        /// board(선택한 구슬), log와 steps(없으면 null)와 시너지 설정을 사용하며, 점수를 반환하고 log와 steps를 바꾼다. 마지막 단계의 점수는 반환값과 같다.
        /// </summary>
        public int Evaluate(IReadOnlyList<OrbCard> board, List<string> log = null, List<Step> steps = null)
        {
            log?.Clear();
            steps?.Clear();
            var emotionSums = new int[EMOTION_COUNT];
            var emotionValues = new List<int>[EMOTION_COUNT];
            var valueEmotions = new SortedDictionary<int, List<OrbEmotion>>();
            foreach (OrbCard card in board)
            {
                int e = (int)card.Emotion;
                emotionSums[e] += card.Value;
                (emotionValues[e] ??= new List<int>()).Add(card.Value);
                if (!valueEmotions.TryGetValue(card.Value, out List<OrbEmotion> owners)) valueEmotions[card.Value] = owners = new List<OrbEmotion>();
                owners.Add(card.Emotion);
            }

            // 감정마다 한 줄: 같은 색이 둘 이상이면 곱하고, 하나뿐이면 그대로 더한다.
            int total = 0;
            var colorMultipliers = new float[EMOTION_COUNT];
            for (int i = 0; i < EMOTION_COUNT; i++)
            {
                if (emotionValues[i] == null) continue;
                int count = emotionValues[i].Count;
                bool same = _multiplySameEmotion && count > 1;
                float multiplier = same ? ColorMultiplier(count) : 1f;
                colorMultipliers[i] = multiplier;
                int part = Mathf.FloorToInt(emotionSums[i] * multiplier + 0.5f);
                total += part;
                if (log == null) continue;
                string values = string.Join(PLUS, emotionValues[i]);
                log.Add(same
                    ? Strings.Get("peel.syn_same", ("emotion", EmotionTag((OrbEmotion)i)), ("values", values), ("multiplier", FormatMultiplier(multiplier)), ("result", part))
                    : Strings.Get("peel.syn_single", ("emotion", EmotionTag((OrbEmotion)i)), ("values", values), ("result", part)));
            }

            // 연출 단계: 구슬마다 그 색 배수를 곱한 값을 더한다. 마지막 구슬에서 감정마다 반올림한 합에 맞춘다.
            if (steps != null)
            {
                float running = 0f;
                for (int k = 0; k < board.Count; k++)
                {
                    float amount = board[k].Value * colorMultipliers[(int)board[k].Emotion];
                    running += amount;
                    int shown = k == board.Count - 1 ? total : Mathf.FloorToInt(running + 0.5f);
                    steps.Add(new Step(StepKind.Orb, k, "+" + FormatMultiplier(amount), shown));
                }
            }

            // 같은 숫자: 숫자 종류마다 한 번
            if (_sameNumberBonus > 0)
            {
                foreach (KeyValuePair<int, List<OrbEmotion>> pair in valueEmotions)
                {
                    if (pair.Value.Count < 2) continue;
                    total += _sameNumberBonus;
                    steps?.Add(new Step(StepKind.Bonus, -1, "+" + _sameNumberBonus, total));
                    if (log == null) continue;
                    var tags = new List<string>(pair.Value.Count);
                    foreach (OrbEmotion owner in pair.Value) tags.Add(EmotionTag(owner));
                    log.Add(Strings.Get("peel.syn_number", ("value", pair.Key), ("emotions", string.Join(JOINER, tags)), ("bonus", _sameNumberBonus)));
                }
            }

            // 여기까지가 소계다. 이어진 숫자와 다양한 색은 소계에 배수를 곱한다.
            int subtotal = total;
            float finalMultiplier = 1f;
            int lineCount = log?.Count ?? 0;

            // 같은 숫자 다른 색: 숫자마다 서로 다른 감정 수에 따라 배수가 커진다.
            if (_sameNumberColorStep > 0f)
            {
                float added = 0f;
                var parts = log != null ? new List<string>() : null;
                foreach (KeyValuePair<int, List<OrbEmotion>> pair in valueEmotions)
                {
                    int kinds = DistinctCount(pair.Value);
                    if (kinds < 2) continue;
                    added += (kinds - 1) * _sameNumberColorStep;
                    parts?.Add(Strings.Get("peel.syn_same_number_part", ("value", pair.Key), ("count", kinds)));
                }
                if (added > 0f)
                {
                    float numberMultiplier = 1f + added;
                    finalMultiplier *= numberMultiplier;
                    steps?.Add(new Step(StepKind.Multiply, -1, "×" + FormatMultiplier(numberMultiplier), Mathf.FloorToInt(subtotal * finalMultiplier + 0.5f)));
                    log?.Add(Strings.Get("peel.syn_same_number_colors", ("parts", string.Join(", ", parts)), ("multiplier", FormatMultiplier(numberMultiplier))));
                }
            }

            // 이어진 숫자: 덩어리에 든 숫자 하나마다 배수가 커진다.
            if (RunEnabled)
            {
                var runs = new List<Vector2Int>();
                CollectRuns(valueEmotions.Keys, runs);
                int numbers = 0;
                var ranges = new List<string>(runs.Count);
                foreach (Vector2Int run in runs)
                {
                    numbers += run.y - run.x + 1;
                    ranges.Add(run.x + "~" + run.y);
                }
                if (numbers > 0)
                {
                    float runMultiplier = RunMultiplier(numbers);
                    finalMultiplier *= runMultiplier;
                    steps?.Add(new Step(StepKind.Multiply, -1, "×" + FormatMultiplier(runMultiplier), Mathf.FloorToInt(subtotal * finalMultiplier + 0.5f)));
                    log?.Add(Strings.Get("peel.syn_run", ("ranges", string.Join(", ", ranges)), ("count", numbers), ("multiplier", FormatMultiplier(runMultiplier))));
                }
            }

            // 복합 감정: 감정 바퀴에서 이웃한 두 감정이 모두 있으면 복합 감정 하나다.
            if (_dyadStep > 0f)
            {
                int dyadCount = 0;
                var dyadNames = log != null ? new List<string>() : null;
                for (int i = 0; i < EMOTION_COUNT; i++)
                {
                    int next = (i + 1) % EMOTION_COUNT;
                    if (emotionValues[i] == null || emotionValues[next] == null) continue;
                    dyadCount++;
                    dyadNames?.Add(DyadName((OrbEmotion)i));
                }
                if (dyadCount > 0)
                {
                    float dyadMultiplier = DyadMultiplier(dyadCount);
                    finalMultiplier *= dyadMultiplier;
                    steps?.Add(new Step(StepKind.Multiply, -1, "×" + FormatMultiplier(dyadMultiplier), Mathf.FloorToInt(subtotal * finalMultiplier + 0.5f)));
                    log?.Add(Strings.Get("peel.syn_dyad", ("names", string.Join(", ", dyadNames)), ("count", dyadCount), ("multiplier", FormatMultiplier(dyadMultiplier))));
                }
            }

            // 배수가 있으면 배수 줄 앞에 소계 줄을 넣는다.
            if (log != null && log.Count > lineCount) log.Insert(lineCount, Strings.Get("peel.syn_subtotal", ("subtotal", subtotal)));
            return Mathf.FloorToInt(subtotal * finalMultiplier + 0.5f);
        }

        /// <summary>
        /// 켜져 있는 시너지의 규칙과 예를 시너지표 글로 채운다. 꺼진 규칙은 넣지 않는다.
        /// lines와 시너지 설정을 사용하며, lines를 비우고 규칙마다 한 칸씩 채운다.
        /// </summary>
        public void FillTable(List<string> lines)
        {
            lines.Clear();
            if (_multiplySameEmotion)
            {
                // 예시는 같은 감정 5와 7, 그리고 하나 더 있을 때의 곱이다.
                lines.Add(Strings.Get("peel.table_color",
                    ("two", FormatMultiplier(ColorMultiplier(2))), ("three", FormatMultiplier(ColorMultiplier(3))),
                    ("result", Mathf.FloorToInt(COLOR_EXAMPLE_SUM * ColorMultiplier(2) + 0.5f))));
            }
            if (_sameNumberColorStep > 0f)
                lines.Add(Strings.Get("peel.table_same_colors", ("step", FormatMultiplier(_sameNumberColorStep)), ("three", FormatMultiplier(1f + 2f * _sameNumberColorStep))));
            if (_sameNumberBonus > 0)
                lines.Add(Strings.Get("peel.table_same", ("bonus", _sameNumberBonus), ("total", SAME_NUMBER_EXAMPLE_SUM + _sameNumberBonus)));
            if (RunEnabled)
            {
                // 예시는 4, 5, 6이 이어진 경우다.
                float example = RunMultiplier(RUN_EXAMPLE_COUNT);
                lines.Add(Strings.Get("peel.table_run", ("length", _runLength), ("step", FormatMultiplier(_runStep)),
                    ("multiplier", FormatMultiplier(example)), ("result", Mathf.FloorToInt(RUN_EXAMPLE_SUM * example + 0.5f))));
            }
            if (_dyadStep > 0f)
                lines.Add(Strings.Get("peel.table_dyad", ("step", FormatMultiplier(_dyadStep)), ("two", FormatMultiplier(DyadMultiplier(2)))));
        }

        /// <summary>
        /// 같은 색 구슬이 count개일 때 곱하는 수를 계산한다.
        /// count와 같은 색 늘어남 설정을 사용하며, 1 + (count - 1) x 늘어남을 반환한다.
        /// </summary>
        public float ColorMultiplier(int count) => 1f + Mathf.Max(0, count - 1) * _colorStep;

        /// <summary>
        /// 곱하는 수를 화면 글로 바꾼다. 정수면 소수점 없이, 아니면 소수 둘째 자리까지 쓴다.
        /// multiplier를 사용하며, "2"나 "1.5" 같은 글을 반환한다.
        /// </summary>
        public static string FormatMultiplier(float multiplier)
        {
            return multiplier.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // 이어진 숫자 시너지가 켜져 있는지
        private bool RunEnabled => _runStep > 0f && _runLength >= 2;

        /// <summary>
        /// 감정 목록에서 서로 다른 감정이 몇 가지인지 센다.
        /// emotions를 사용하며, 서로 다른 감정 수를 반환한다.
        /// </summary>
        private static int DistinctCount(List<OrbEmotion> emotions)
        {
            int mask = 0;
            foreach (OrbEmotion emotion in emotions) mask |= 1 << (int)emotion;
            int count = 0;
            for (; mask != 0; mask &= mask - 1) count++;
            return count;
        }

        /// <summary>
        /// 복합 감정이 count개일 때 최종 점수에 곱하는 수를 계산한다.
        /// count와 복합 감정 폭 설정을 사용하며, 1 + count x 폭을 반환한다.
        /// </summary>
        public float DyadMultiplier(int count) => 1f + count * _dyadStep;

        /// <summary>
        /// 감정 바퀴에서 first와 그다음 감정이 만드는 복합 감정의 화면 이름을 가져온다(예: 기쁨과 신뢰 → 사랑).
        /// first를 사용하며, 현재 언어의 복합 감정 이름을 반환한다.
        /// </summary>
        public static string DyadName(OrbEmotion first)
        {
            return Strings.Get("peel.dyad." + first.ToString().ToLowerInvariant());
        }

        /// <summary>
        /// 이어진 숫자가 count개일 때 최종 점수에 곱하는 수를 계산한다.
        /// count와 이어진 숫자 폭 설정을 사용하며, 1 + count x 폭을 반환한다.
        /// </summary>
        public float RunMultiplier(int count) => 1f + count * _runStep;

        /// <summary>
        /// 작은 수부터 정렬된 서로 다른 숫자에서 1씩 이어지는 덩어리 중 길이가 기준 이상인 것을 모은다.
        /// sortedValues(정렬된 서로 다른 숫자)와 이어진 숫자 길이를 사용하며, runs에 (시작, 끝) 숫자를 더한다.
        /// </summary>
        private void CollectRuns(IEnumerable<int> sortedValues, List<Vector2Int> runs)
        {
            int start = 0;
            int last = 0;
            bool open = false;
            foreach (int value in sortedValues)
            {
                if (open && value == last + 1)
                {
                    last = value;
                    continue;
                }
                if (open && last - start + 1 >= _runLength) runs.Add(new Vector2Int(start, last));
                start = last = value;
                open = true;
            }
            if (open && last - start + 1 >= _runLength) runs.Add(new Vector2Int(start, last));
        }

        /// <summary>
        /// 계산 글의 감정 이름에 입힐 색을 정한다.
        /// colors(감정 순서대로의 색)를 사용하며, 색 목록을 바꾼다.
        /// </summary>
        public static void SetEmotionColors(IReadOnlyList<Color> colors)
        {
            s_emotionColors = new Color[colors.Count];
            for (int i = 0; i < colors.Count; i++) s_emotionColors[i] = colors[i];
        }

        /// <summary>
        /// 감정의 화면 이름에 그 감정의 색을 입힌 글을 가져온다. 색이 정해지지 않았으면 이름만 반환한다.
        /// emotion을 사용하며, 색 태그가 붙은 이름을 반환한다.
        /// </summary>
        public static string EmotionTag(OrbEmotion emotion)
        {
            int index = (int)emotion;
            if (index >= s_emotionColors.Length) return EmotionName(emotion);
            return "<color=#" + ColorUtility.ToHtmlStringRGB(s_emotionColors[index]) + ">" + EmotionName(emotion) + "</color>";
        }

        /// <summary>
        /// 감정의 화면 이름을 가져온다.
        /// emotion을 사용하며, 현재 언어의 감정 이름을 반환한다.
        /// </summary>
        public static string EmotionName(OrbEmotion emotion)
        {
            return Strings.Get("peel.emotion." + emotion.ToString().ToLowerInvariant());
        }
    }
}
