using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 이미 고른 선택지를 기억하고, 장면에서 화면에 보일 선택지를 거른다.
    /// 고른 결과를 반영하는 일과 선택지 표시는 디렉터가 한다.
    /// </summary>
    public class ChoiceFilter
    {
        private readonly HashSet<string> _used = new HashSet<string>();
        private readonly List<int> _visible = new List<int>();

        /// <summary>
        /// 고른 선택지 기록을 모두 지운다.
        /// 입력값은 없으며, 고른 선택지 기록을 비운다.
        /// </summary>
        public void Clear() => _used.Clear();

        /// <summary>
        /// 선택지 기록에 쓰는 키를 만든다.
        /// node의 id와 CSV 순번 index를 사용하며, 키 문자열을 반환한다.
        /// </summary>
        public static string Key(DialogueScript.Node node, int index) => node.Id + ":" + index;

        /// <summary>
        /// 그 선택지를 이미 골랐는지 판단한다.
        /// key를 사용하며, 골랐으면 true를 반환한다.
        /// </summary>
        public bool IsUsed(string key) => _used.Contains(key);

        /// <summary>
        /// 선택지를 고른 것으로 기록한다.
        /// key를 사용하며, 고른 선택지 기록을 바꾼다.
        /// </summary>
        public void MarkUsed(string key) => _used.Add(key);

        /// <summary>
        /// 장면에서 화면에 보일 선택지의 CSV 순번을 모은다. 이미 고른 안 좋은 말과 동공만 바꾸는 말은 뺀다.
        /// node와 고른 선택지 기록을 사용하며, 다시 채운 순번 목록을 반환한다 (매번 같은 리스트를 다시 채운다).
        /// </summary>
        public List<int> Visible(DialogueScript.Node node)
        {
            _visible.Clear();
            for (int i = 0; i < node.Choices.Count; i++)
                if (!IsHidden(node, i)) _visible.Add(i);
            return _visible;
        }

        /// <summary>
        /// 장면에 화면에 보이고 고를 수 있는 선택지가 하나라도 있는지 판단한다. 순번 목록을 다시 채우지 않는다.
        /// node, 고를 수 있는지 판단하는 available, 고른 선택지 기록을 사용하며, 하나라도 있으면 true를 반환한다.
        /// </summary>
        public bool HasVisible(DialogueScript.Node node, Func<DialogueScript.Choice, bool> available)
        {
            if (node == null) return false;
            for (int i = 0; i < node.Choices.Count; i++)
                if (!IsHidden(node, i) && available(node.Choices[i])) return true;
            return false;
        }

        /// <summary>
        /// 화면에서 숨겨야 하는지 판단한다. 이미 고른 말이거나, 같은 만든 문장 칸을 쓰는 다른 줄이 대신 보이면 숨긴다.
        /// node와 CSV 순번 index, 고른 선택지 기록, 플래그를 사용하며, 숨겨야 하면 true를 반환한다.
        /// </summary>
        private bool IsHidden(DialogueScript.Node node, int index)
        {
            if (IsUsedUp(node, index)) return true;
            string text = node.Choices[index].Text;
            return MadeSentences.IsSlot(text) && ShownSlotLine(node, text) != index;
        }

        /// <summary>
        /// 이미 고른 말이라 숨겨야 하는지 판단한다. 안 좋은 말과 이야기를 진행하지 않는 말은 고른 뒤 숨긴다.
        /// node와 CSV 순번 index, 고른 선택지 기록을 사용하며, 숨겨야 하면 true를 반환한다.
        /// </summary>
        private bool IsUsedUp(DialogueScript.Node node, int index)
        {
            // 동공만 바꾸는 좋은 말도 고른 뒤에는 숨긴다.
            DialogueScript.Choice c = node.Choices[index];
            return (IsWrong(c) || IsPlain(c)) && _used.Contains(Key(node, index));
        }

        /// <summary>
        /// 같은 만든 문장 칸을 쓰는 줄 가운데 화면에 보일 줄을 고른다. 고를 수 있는 줄이 있으면 그 줄, 없으면 첫 줄이 잠긴 채 보인다.
        /// node, 칸 글 text, 고른 선택지 기록, 플래그를 사용하며, 보일 줄의 CSV 순번(없으면 -1)을 반환한다.
        /// </summary>
        private int ShownSlotLine(DialogueScript.Node node, string text)
        {
            int first = -1;
            for (int i = 0; i < node.Choices.Count; i++)
            {
                DialogueScript.Choice c = node.Choices[i];
                if (c.Text != text || IsUsedUp(node, i)) continue;
                if (Flags.AllSet(c.Need)) return i;
                if (first < 0) first = i;
            }
            return first;
        }

        /// <summary>
        /// 동공만 바꾸는 좋은 말인지 판단한다. 장면 이동, 엔딩, 플래그, 감정 변화가 하나도 없어야 한다.
        /// c의 Dilation, Goto, Ending, Set, Emotion을 사용하며, 해당하면 true를 반환한다.
        /// </summary>
        private static bool IsPlain(DialogueScript.Choice c)
        {
            bool good = c.Dilation > 0f;
            bool story = !string.IsNullOrEmpty(c.Goto) || !string.IsNullOrEmpty(c.Ending) || c.Set.Length > 0 || c.Emotion.HasValue;
            return good && !story;
        }

        /// <summary>
        /// 안 좋은 말(동공이 줄어드는 선택지)인지 판단한다.
        /// c의 Dilation을 사용하며, 안 좋은 말이면 true를 반환한다.
        /// </summary>
        private static bool IsWrong(DialogueScript.Choice c) => c.Dilation < 0f;
    }
}
