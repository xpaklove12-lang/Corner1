using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담 기록 글의 계산. 열린 칸의 글, 다 쓴 칸, 쓰기로 늘어나는 글자 수를 맡는다.</summary>
    public static class HologramRecordText
    {
        // 여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.
        public const char SLOT_BREAK = '\f';

        /// <summary>
        /// 사람의 기록을 끝까지 쓰고 저장까지 마쳤는지 확인한다.
        /// profile, 쓴 글자 수, 저장한 글자 수를 사용하며, 다 쓰고 저장했으면 true를 반환한다.
        /// </summary>
        public static bool Complete(HologramProfile profile)
        {
            // 다 쓴 뒤 저장 누름까지 해야 기록을 마친 것으로 본다.
            return TypedAll(profile) && HologramRecords.Saved(profile) >= Full(profile).Length;
        }

        /// <summary>
        /// 사람의 기록을 끝 글자까지 썼는지 확인한다. 저장했는지는 보지 않는다.
        /// profile과 쓴 글자 수를 사용하며, 끝 글자까지 썼으면 true를 반환한다.
        /// </summary>
        public static bool TypedAll(HologramProfile profile)
        {
            return profile != null && HologramRecords.Written(profile) >= Full(profile).Length;
        }

        // 줄 끝과 끝 글자 뒤에서 엔터를 기다리는지 묻는 판정 추가
        /// <summary>
        /// 사람의 기록이 엔터를 기다리는지 확인한다. 쓰는 자리가 줄바꿈 앞이거나 끝 글자까지 썼으면 엔터를 기다린다.
        /// profile과 쓴 글자 수를 사용하며, 엔터를 기다리면 true를 반환한다.
        /// </summary>
        public static bool WaitingForReturn(HologramProfile profile)
        {
            if (profile == null) return false;
            string full = Full(profile);
            int written = HologramRecords.Written(profile);
            return written >= full.Length || full[written] == '\n';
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
        /// 열린 칸 중 끝까지 쓰고 저장한 칸 수를 센다. 앞 칸부터 차례로 쓰므로 처음으로 덜 저장한 칸 앞까지다.
        /// profile, 마친 상담 수, 저장한 글자 수를 사용하며, 다 쓴 칸 수를 반환한다.
        /// </summary>
        public static int DoneSlots(HologramProfile profile)
        {
            // 다 썼어도 저장 누름 전이면 쓰는 칸으로 남도록 저장한 글자 수로 센다.
            int written = HologramRecords.Saved(profile);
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
        /// 사람의 기록을 한 번 누른 만큼 더 쓴다. 쓰는 자리가 줄바꿈 앞이면 글자 없이 줄만 넘기고, 아니면 정한 글자 수를 쓰되 줄바꿈 앞에서 멈춘다.
        /// 띄어쓰기는 세지 않고 함께 넘긴다. profile과 count를 사용하며, 쓴 글자 수를 바꾸고 이번 누름이 줄 넘김이었으면 true를 반환한다.
        /// </summary>
        public static bool Type(HologramProfile profile, int count)
        {
            string full = Full(profile);
            int written = HologramRecords.Written(profile);
            if (written >= full.Length) return false;
            int target = written;
            // 줄 끝에 멈춰 있으면 이번 누름은 줄바꿈과 다음 줄 앞 띄어쓰기만 넘긴다.
            if (full[target] == '\n')
            {
                target++;
                while (target < full.Length && full[target] == ' ') target++;
                HologramRecords.SetWritten(profile, target);
                return true;
            }
            int added = 0;
            while (target < full.Length && added < count && full[target] != '\n')
            {
                char c = full[target++];
                if (c != ' ' && c != SLOT_BREAK) added++;
            }
            // 줄바꿈은 따로 누르도록 그 앞에서 멈추고, 띄어쓰기와 칸 나눔 글자만 함께 넘긴다.
            while (target < full.Length && (full[target] == ' ' || full[target] == SLOT_BREAK)) target++;
            HologramRecords.SetWritten(profile, target);
            return false;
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
