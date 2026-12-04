using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담 기록 글의 계산. 열린 칸의 글, 다 쓴 칸, 쓰기로 늘어나는 글자 수를 맡는다.</summary>
    public static class HologramRecordText
    {
        // 여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.
        public const char SLOT_BREAK = '\f';

        /// <summary>
        /// 사람의 기록을 끝까지 썼는지 확인한다.
        /// profile과 쓴 글자 수를 사용하며, 다 썼으면 true를 반환한다.
        /// </summary>
        public static bool Complete(HologramProfile profile)
        {
            return profile != null && HologramRecords.Written(profile) >= Full(profile).Length;
        }

        /// <summary>
        /// 사람과 마친 상담 수만큼 열린 칸의 글을 칸 나눔 글자로 이어 가져온다.
        /// profile과 HologramRecords.Consulted를 사용하며, 이은 글을 반환한다.
        /// </summary>
        public static string Full(HologramProfile profile)
        {
            return profile.RecordText(HologramRecords.Consulted(profile), SLOT_BREAK);
        }

        /// <summary>
        /// 열린 칸 중 끝까지 쓴 칸 수를 센다. 앞 칸부터 차례로 쓰므로 처음으로 덜 쓴 칸 앞까지다.
        /// profile, 마친 상담 수, 쓴 글자 수를 사용하며, 다 쓴 칸 수를 반환한다.
        /// </summary>
        public static int DoneSlots(HologramProfile profile)
        {
            int written = HologramRecords.Written(profile);
            int open = Mathf.Min(HologramRecords.Consulted(profile), profile.SlotCount);
            int end = -1;
            for (int i = 0; i < open; i++)
            {
                end += profile.SlotText(i).Length + 1;
                if (written < end) return i;
            }
            return open;
        }

        /// <summary>
        /// 칸 하나가 이은 글에서 시작하는 자리를 구한다.
        /// profile과 slot을 사용하며, 시작 글자 자리를 반환한다.
        /// </summary>
        public static int SlotStart(HologramProfile profile, int slot)
        {
            int start = 0;
            for (int i = 0; i < slot; i++) start += profile.SlotText(i).Length + 1;
            return start;
        }

        /// <summary>
        /// 사람의 기록을 정한 글자 수만큼 더 쓴다. 띄어쓰기와 줄바꿈은 세지 않고 함께 넘긴다.
        /// profile과 count를 사용하며, 쓴 글자 수를 바꾼다.
        /// </summary>
        public static void Type(HologramProfile profile, int count)
        {
            string full = Full(profile);
            int written = HologramRecords.Written(profile);
            if (written >= full.Length) return;
            int target = written;
            int added = 0;
            while (target < full.Length && added < count)
            {
                char c = full[target++];
                if (c != ' ' && c != '\n' && c != SLOT_BREAK) added++;
            }
            while (target < full.Length && (full[target] == ' ' || full[target] == '\n' || full[target] == SLOT_BREAK)) target++;
            HologramRecords.SetWritten(profile, target);
        }

        /// <summary>
        /// 기록 화면에 보일 사람 이름을 돌려준다. 아직 이름을 모르는 사람은 대화창과 같은 ???로 보인다.
        /// profile과 HologramRecords의 이름을 아는 사람을 사용하며, 이름 글을 반환한다.
        /// </summary>
        public static string NameOf(HologramProfile profile)
        {
            return HologramRecords.NameKnown(profile) ? profile.DisplayName : Strings.UNKNOWN_SPEAKER;
        }
    }
}
