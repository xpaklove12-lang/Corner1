using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>책상 손님과 그 사람의 홀로그램 정보 짝.</summary>
    [Serializable]
    public class HologramGuest
    {
        [SerializeField] private Client _guest;
        [SerializeField] private HologramProfile _profile;

        public Client Guest => _guest;
        public HologramProfile Profile => _profile;
    }

    /// <summary>
    /// 상담 기록 홀로그램이 보일 사람을 맡는다. 방에 들어온 손님을 만난 사람으로 적고, 상대가 나가 혼자 남은 시간에 기록을 써야 할 사람과 다 쓴 뒤 알릴 곳을 기억한다.
    /// </summary>
    public class HologramVisitors
    {
        private readonly HologramGuest[] _guests;
        private readonly bool[] _wasPresent;
        private Action _onRecordDone;

        /// <summary>
        /// 이 씬의 손님 짝을 받아 만든다.
        /// guests를 사용하며, 손님마다 방에 있었는지 기록을 준비한다.
        /// </summary>
        public HologramVisitors(HologramGuest[] guests)
        {
            _guests = guests;
            _wasPresent = new bool[guests.Length];
        }

        /// <summary>상대가 나가 혼자 남은 시간인지</summary>
        public bool Alone { get; private set; }

        /// <summary>혼자 남은 시간에 기록을 써야 할 사람</summary>
        public HologramProfile AloneProfile { get; private set; }

        /// <summary>혼자 남은 시간인데 아직 다 쓰지 않은 기록이 있는지</summary>
        public bool RecordPending => Alone && !HologramRecordBoard.RecordComplete(AloneProfile);

        /// <summary>
        /// 손님이 방에 막 들어왔으면 그 사람을 만난 사람으로 적는다.
        /// 손님 짝과 손님의 Present를 사용하며, 만난 사람 기록과 방에 있었는지 기록을 바꾼다.
        /// </summary>
        public void Track()
        {
            for (int i = 0; i < _guests.Length; i++)
            {
                bool present = _guests[i].Guest.Present;
                if (present && !_wasPresent[i]) HologramRecords.Meet(_guests[i].Profile);
                _wasPresent[i] = present;
            }
        }

        /// <summary>
        /// 창을 닫아 둔 동안 보일 사람을 정한다. 방에 있는 사람, 혼자 남은 시간의 사람, 가장 최근에 만난 사람 순서로 고른다.
        /// 손님 짝, 혼자 남은 시간 상태, 가장 최근에 만난 사람을 사용하며, 고른 사람(없으면 null)을 반환한다.
        /// </summary>
        public HologramProfile DefaultSelection()
        {
            foreach (HologramGuest g in _guests)
                if (g.Guest.Present) return g.Profile;
            if (Alone) return AloneProfile;
            return HologramRecords.LastMet;
        }

        /// <summary>
        /// 상대가 나가 혼자 남은 시간을 시작한다. 상담 칸을 하나 열고, 그 사람의 기록을 써야 할 사람으로 둔다.
        /// 짝지은 정보나 요약 글이 없거나 이미 다 쓴 사람이면 시작하지 않고 바로 done을 부른다.
        /// leftGuest, done, owner(경고에 붙일 오브젝트)를 사용하며, 시작했으면 true를 반환하고 혼자 남은 시간 상태를 바꾼다.
        /// </summary>
        public bool Begin(Client leftGuest, Action done, UnityEngine.Object owner)
        {
            HologramProfile profile = ProfileOf(leftGuest);
            // 상담을 마칠 때마다 기록 판의 칸이 하나씩 열린다.
            HologramRecords.AddConsultation(profile);
            if (profile == null || profile.SlotText(HologramRecords.Consulted(profile) - 1).Length == 0)
            {
                // 짝지은 정보나 요약 글이 없으면 쓸 것이 없으므로 알리고 넘어간다.
                Debug.LogWarning($"[HologramUI] '{leftGuest.name}'의 상담 기록 글이 없어 기록 없이 넘어간다. 손님과 홀로그램 정보 짝, 글 key를 확인한다.", owner);
                done?.Invoke();
                return false;
            }
            if (HologramRecordBoard.RecordComplete(profile))
            {
                done?.Invoke();
                return false;
            }
            HologramRecords.Meet(profile);
            Alone = true;
            AloneProfile = profile;
            _onRecordDone = done;
            return true;
        }

        /// <summary>
        /// 혼자 남은 시간의 기록을 다 썼으면 그 시간을 끝내고 기록이 끝났다고 알린다.
        /// 혼자 남은 시간 상태와 쓴 글자 수를 사용하며, 끝냈으면 혼자 남은 시간 상태를 비우고 알릴 곳을 부른다.
        /// </summary>
        public void FinishIfDone()
        {
            if (!Alone || !HologramRecordBoard.RecordComplete(AloneProfile)) return;
            Alone = false;
            AloneProfile = null;
            Action done = _onRecordDone;
            _onRecordDone = null;
            done?.Invoke();
        }

        /// <summary>
        /// 손님에 짝지은 홀로그램 정보를 찾는다.
        /// guest와 손님 짝을 사용하며, 찾은 정보(없으면 null)를 반환한다.
        /// </summary>
        private HologramProfile ProfileOf(Client guest)
        {
            foreach (HologramGuest g in _guests)
                if (g.Guest == guest) return g.Profile;
            return null;
        }
    }
}
