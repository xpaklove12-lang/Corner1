using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 구슬을 뽑고, 한 겹의 목표 점수를 정한다. 목표 점수는 핸드를 뽑아 여러 시도를 가장 좋은 선택으로 가정해 시험한 점수를 바탕으로 한다.
    /// </summary>
    public static class OrbPeelDealer
    {
        /// <summary>
        /// 확률대로 감정과 숫자를 뽑은 구슬 count개를 만든다.
        /// odds, count와 숫자 범위(minValue, maxValue)를 사용하며, 구슬 목록을 반환한다.
        /// </summary>
        public static List<OrbCard> Draw(OrbOdds odds, int count, int minValue, int maxValue)
        {
            var cards = new List<OrbCard>(count);
            for (int i = 0; i < count; i++)
                cards.Add(new OrbCard(odds.PickEmotion(), odds.PickValue(minValue, maxValue)));
            return cards;
        }

        /// <summary>
        /// 눈 속에 쌓인 구슬(pile)에 손의 구슬을 addMax개까지 더했을 때 구슬 전체의 점수가 가장 높은 조합을 찾는다. 하나도 안 더하는 경우도 비교한다.
        /// rules, pile, hand, addMax(이번 시도에 새로 더할 수 있는 수)를 사용하며, 가장 높은 점수를 반환하고 picked에 더할 손의 번호를 채운다.
        /// </summary>
        public static int BestAdd(OrbSynergyRules rules, IReadOnlyList<OrbCard> pile, IReadOnlyList<OrbCard> hand, int addMax, List<int> picked)
        {
            int best = rules.Evaluate(pile);
            int bestMask = 0;
            int limit = 1 << hand.Count;
            var combined = new List<OrbCard>(pile.Count + hand.Count);
            for (int mask = 1; mask < limit; mask++)
            {
                if (BitCount(mask) > addMax) continue;
                combined.Clear();
                for (int i = 0; i < pile.Count; i++) combined.Add(pile[i]);
                for (int i = 0; i < hand.Count; i++)
                    if ((mask & (1 << i)) != 0) combined.Add(hand[i]);
                int score = rules.Evaluate(combined);
                if (score <= best) continue;
                best = score;
                bestMask = mask;
            }
            picked.Clear();
            for (int i = 0; i < hand.Count; i++)
                if ((bestMask & (1 << i)) != 0) picked.Add(i);
            return best;
        }

        /// <summary>
        /// 한 겹의 목표 점수를 정한다. 핸드를 뽑아 시도마다 가장 좋은 구슬을 더해 눈 속에 쌓고 그 구슬 전체의 점수를 세며 새 구슬로 손을 채우는 시험 판을 여러 번 돌려, 시도 점수 합의 중앙값에 ratio를 곱한다.
        /// rules, odds, 숫자 범위, handSize, selectMax(시도마다 새로 더할 수 있는 수), attempts(시도 수), pileCap(눈 속 구슬 최대 수), trials(시험 판 수), ratio를 사용하며, 1 이상의 목표 점수를 반환한다.
        /// </summary>
        public static int EstimateTarget(OrbSynergyRules rules, OrbOdds odds, int minValue, int maxValue, int handSize, int selectMax, int attempts, int pileCap, int trials, float ratio)
        {
            var totals = new List<int>(trials);
            var picked = new List<int>();
            for (int t = 0; t < trials; t++)
            {
                List<OrbCard> hand = Draw(odds, handSize, minValue, maxValue);
                var pile = new List<OrbCard>();
                int total = 0;
                for (int a = 0; a < attempts; a++)
                {
                    int room = Mathf.Min(selectMax, pileCap - pile.Count);
                    total += BestAdd(rules, pile, hand, room, picked);
                    // 고른 구슬을 손에서 눈 속으로 옮기고 새 구슬로 손을 다시 채운다.
                    foreach (int index in picked) pile.Add(hand[index]);
                    for (int i = picked.Count - 1; i >= 0; i--) hand.RemoveAt(picked[i]);
                    hand.AddRange(Draw(odds, picked.Count, minValue, maxValue));
                }
                totals.Add(total);
            }
            totals.Sort();
            float median = totals[totals.Count / 2];
            return Mathf.Max(1, Mathf.RoundToInt(median * ratio));
        }

        /// <summary>
        /// 켜진 비트 수를 센다.
        /// value를 사용하며, 1인 비트의 개수를 반환한다.
        /// </summary>
        private static int BitCount(int value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }
    }
}
