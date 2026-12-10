using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기본 가중치에 가진 보물을 차례로 적용해 구슬의 감정과 숫자가 나올 확률을 계산하고, 그 확률대로 뽑는다.
    /// 숫자 범위가 넓어도 가중치가 정해진 숫자(적어 둔 것과 보물이 건드리는 것)만 따로 다루고 나머지는 같은 확률로 묶는다.
    /// </summary>
    public sealed class OrbOdds
    {
        // 감정 종류 수
        private const int EMOTION_COUNT = OrbCard.EMOTION_COUNT;
        // 따로 정해지지 않은 숫자의 가중치
        private const float PLAIN_WEIGHT = 1f;

        private readonly OrbOddsSettings _settings;
        private readonly IReadOnlyList<OrbTreasure> _treasures;

        /// <summary>
        /// 기본 가중치와 가진 보물 목록으로 확률 계산기를 만든다. 보물 목록은 그대로 읽으므로 목록이 바뀌면 다음 계산에 반영된다.
        /// settings와 treasures를 사용하며, 두 값을 기억한다.
        /// </summary>
        public OrbOdds(OrbOddsSettings settings, IReadOnlyList<OrbTreasure> treasures)
        {
            _settings = settings;
            _treasures = treasures;
        }

        /// <summary>
        /// 보물까지 적용한 감정의 가중치를 계산한다.
        /// emotion을 사용하며, 0 이상의 가중치를 반환한다.
        /// </summary>
        public float EmotionWeight(OrbEmotion emotion)
        {
            float weight = _settings.EmotionWeight(emotion);
            foreach (OrbTreasure treasure in _treasures)
            {
                if (treasure == null) continue;
                foreach (OrbTreasure.Effect effect in treasure.Effects)
                    if (effect.Target == OrbTreasure.TargetKind.Emotion && effect.Emotion == emotion) weight = effect.Apply(weight);
            }
            return Mathf.Max(0f, weight);
        }

        /// <summary>
        /// 보물까지 적용한 숫자의 가중치를 계산한다. 적어 두지 않았고 보물도 건드리지 않은 숫자는 1이다.
        /// value를 사용하며, 0 이상의 가중치를 반환한다.
        /// </summary>
        public float NumberWeight(int value)
        {
            _settings.TryGetNumberWeight(value, out float weight);
            foreach (OrbTreasure treasure in _treasures)
            {
                if (treasure == null) continue;
                foreach (OrbTreasure.Effect effect in treasure.Effects)
                    if (effect.Target == OrbTreasure.TargetKind.Number && effect.Number == value) weight = effect.Apply(weight);
            }
            return Mathf.Max(0f, weight);
        }

        /// <summary>
        /// 감정이 나올 확률을 퍼센트로 계산한다. 가중치가 모두 0이면 모두 같은 확률로 본다.
        /// emotion을 사용하며, 0~100 값을 반환한다.
        /// </summary>
        public float EmotionPercent(OrbEmotion emotion)
        {
            float total = EmotionTotal();
            return total <= 0f ? 100f / EMOTION_COUNT : EmotionWeight(emotion) / total * 100f;
        }

        /// <summary>
        /// 범위 안에서 숫자가 나올 확률을 퍼센트로 계산한다. 가중치가 모두 0이면 모두 같은 확률로 본다.
        /// value와 숫자 범위(minValue, maxValue)를 사용하며, 0~100 값을 반환한다.
        /// </summary>
        public float NumberPercent(int value, int minValue, int maxValue)
        {
            float total = NumberTotal(minValue, maxValue, SpecialValues(minValue, maxValue));
            return total <= 0f ? 100f / (maxValue - minValue + 1) : NumberWeight(value) / total * 100f;
        }

        /// <summary>
        /// 범위 안에서 가중치가 따로 정해진 숫자(적어 둔 것과 보물이 건드리는 것)를 작은 수부터 모은다.
        /// minValue와 maxValue를 사용하며, 정렬된 숫자 목록을 반환한다.
        /// </summary>
        public List<int> SpecialValues(int minValue, int maxValue)
        {
            var set = new SortedSet<int>();
            foreach (OrbOddsSettings.NumberWeight entry in _settings.NumberWeights)
                if (entry.Value >= minValue && entry.Value <= maxValue) set.Add(entry.Value);
            foreach (OrbTreasure treasure in _treasures)
            {
                if (treasure == null) continue;
                foreach (OrbTreasure.Effect effect in treasure.Effects)
                    if (effect.Target == OrbTreasure.TargetKind.Number && effect.Number >= minValue && effect.Number <= maxValue) set.Add(effect.Number);
            }
            return new List<int>(set);
        }

        /// <summary>
        /// 따로 정해지지 않은 숫자 하나가 나올 확률을 퍼센트로 계산한다. 모두 정해진 숫자뿐이면 0이다.
        /// minValue와 maxValue를 사용하며, 0~100 값을 반환한다.
        /// </summary>
        public float PlainNumberPercent(int minValue, int maxValue)
        {
            float total = NumberTotal(minValue, maxValue, SpecialValues(minValue, maxValue));
            return total <= 0f ? 100f / (maxValue - minValue + 1) : PLAIN_WEIGHT / total * 100f;
        }

        /// <summary>
        /// 가중치대로 감정 하나를 뽑는다. 가중치가 모두 0이면 같은 확률로 뽑는다.
        /// 입력값은 없으며, 뽑은 감정을 반환한다.
        /// </summary>
        public OrbEmotion PickEmotion()
        {
            float total = EmotionTotal();
            if (total <= 0f) return (OrbEmotion)Random.Range(0, EMOTION_COUNT);
            float roll = Random.value * total;
            for (int i = 0; i < EMOTION_COUNT; i++)
            {
                roll -= EmotionWeight((OrbEmotion)i);
                if (roll < 0f) return (OrbEmotion)i;
            }
            return (OrbEmotion)(EMOTION_COUNT - 1);
        }

        /// <summary>
        /// 가중치대로 범위 안의 숫자 하나를 뽑는다. 정해진 숫자는 가중치대로, 나머지는 같은 확률로 뽑는다. 가중치가 모두 0이면 같은 확률로 뽑는다.
        /// minValue와 maxValue를 사용하며, 뽑은 숫자를 반환한다.
        /// </summary>
        public int PickValue(int minValue, int maxValue)
        {
            List<int> specials = SpecialValues(minValue, maxValue);
            float specialTotal = 0f;
            foreach (int value in specials) specialTotal += NumberWeight(value);
            int plainCount = maxValue - minValue + 1 - specials.Count;
            float total = specialTotal + plainCount * PLAIN_WEIGHT;
            if (total <= 0f) return Random.Range(minValue, maxValue + 1);

            float roll = Random.value * total;
            if (roll < specialTotal || plainCount <= 0)
            {
                foreach (int value in specials)
                {
                    roll -= NumberWeight(value);
                    if (roll < 0f) return value;
                }
                return specials[specials.Count - 1];
            }

            // 정해지지 않은 숫자 중 몇 번째인지 정한 뒤, 정해진 숫자를 건너뛰며 실제 숫자로 바꾼다.
            int nth = Mathf.Min(plainCount - 1, Mathf.FloorToInt((roll - specialTotal) / PLAIN_WEIGHT));
            int picked = minValue + nth;
            foreach (int special in specials)
                if (special <= picked) picked++;
            return picked;
        }

        /// <summary>
        /// 가진 보물을 패널에 보일 줄로 만든다. 보물이 없으면 "보물 없음" 한 줄을 넣는다.
        /// lines를 사용하며, 머리글과 보물 줄을 lines 뒤에 더한다.
        /// </summary>
        public void DescribeTreasures(List<string> lines)
        {
            lines.Add(Strings.Get("peel.odds_treasure_head"));
            int count = 0;
            foreach (OrbTreasure treasure in _treasures)
            {
                if (treasure == null) continue;
                lines.Add(Strings.Get("peel.odds_treasure_row", ("name", treasure.DisplayName), ("description", treasure.Description)));
                count++;
            }
            if (count == 0) lines.Add(Strings.Get("peel.odds_treasure_none"));
        }

        /// <summary>
        /// 감정 가중치의 합을 계산한다.
        /// 보물까지 적용한 감정 가중치를 사용하며, 합을 반환한다.
        /// </summary>
        private float EmotionTotal()
        {
            float total = 0f;
            for (int i = 0; i < EMOTION_COUNT; i++) total += EmotionWeight((OrbEmotion)i);
            return total;
        }

        /// <summary>
        /// 범위 안의 숫자 가중치 합을 계산한다. 정해진 숫자는 각자의 가중치로, 나머지는 같은 가중치로 센다.
        /// minValue, maxValue, specials(정해진 숫자 목록)를 사용하며, 합을 반환한다.
        /// </summary>
        private float NumberTotal(int minValue, int maxValue, List<int> specials)
        {
            float total = (maxValue - minValue + 1 - specials.Count) * PLAIN_WEIGHT;
            foreach (int value in specials) total += NumberWeight(value);
            return total;
        }
    }
}
