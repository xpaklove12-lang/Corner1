using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 투입구로 오는 눈과 신문을 어디까지 받았는지, 7번 눈의 주인을 맞힌 뒤 다음 날로 어디까지 넘어왔는지를 씬이 바뀌어도 기억한다.
    /// </summary>
    public static class ParcelProgress
    {
        /// <summary>눈이 든 상자가 어디까지 왔는지. 병의 눈을 판독기에 넣으면 다시 None이다</summary>
        public enum EyeStage { None, InSlot, OnDesk }
        /// <summary>새 신문이 어디까지 왔는지</summary>
        public enum PaperStage { None, InSlot, Taken }

        /// <summary>눈이 든 상자가 어디까지 왔는지</summary>
        public static EyeStage Eye { get; set; }
        /// <summary>새 신문이 어디까지 왔는지</summary>
        public static PaperStage Paper { get; set; }
        /// <summary>처음 온 눈의 주인을 맞힌 날 나디아와 나눈 대화를 읽었는지</summary>
        public static bool OwnerTalkRead { get; set; }
        /// <summary>다음 날로 넘어가는 장면을 봤는지</summary>
        public static bool NextDaySeen { get; set; }
        /// <summary>새 눈을 보낸다는 대화를 읽었는지</summary>
        public static bool NewEyeTalkRead { get; set; }

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 받은 눈과 신문, 읽은 대화, 다음 날 장면의 기억을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Eye = EyeStage.None;
            Paper = PaperStage.None;
            OwnerTalkRead = false;
            NextDaySeen = false;
            NewEyeTalkRead = false;
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 받은 눈과 신문, 읽은 대화, 다음 날 장면의 기억을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();
    }
}
