using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 화면이 보일 사람을 맡는다. 방에 들어온 손님과 켜진 구슬을 적고,
    /// 상대가 나가 혼자 남은 시간에 기록을 써야 할 사람과 다 쓴 뒤 알릴 곳을 기억한다.
    /// </summary>
    public class HologramVisitors
    {
        private readonly HologramGuest[] _guests;
        private readonly HologramProfile[] _managers;
        private readonly List<HologramProfile> _roster = new List<HologramProfile>();
        private readonly GameFlow _flow;
        private readonly bool[] _guestWasPresent;
        private readonly ClientCase[] _guestCases;

        private HologramProfile _aloneProfile;
        private Action _onRecordDone;

        public bool Alone { get; private set; }

        /// <summary>혼자 남아 아직 기록을 다 쓰지 않았는지</summary>
        public bool WaitingForRecord => Alone && !HologramRecordText.Complete(_aloneProfile);

        /// <summary>
        /// 이 씬의 손님 짝, 넘겨 보는 관리자, 흐름을 받아 만든다.
        /// guests, managers, flow를 사용하며, 손님별 첫 상담과 방에 있었는지의 기록을 준비한다.
        /// </summary>
        public HologramVisitors(HologramGuest[] guests, HologramProfile[] managers, GameFlow flow)
        {
            _guests = guests;
            _managers = managers;
            _flow = flow;
            _guestWasPresent = new bool[guests.Length];
            _guestCases = new ClientCase[guests.Length];
            for (int i = 0; i < guests.Length; i++) _guestCases[i] = GameFlow.FindCase(guests[i].Guest);
        }

        /// <summary>
        /// 손님이 방에 막 들어왔으면 만난 사람으로 적고, 이름을 숨기지 않는 때면 이름을 아는 것으로 적고, 켜진 구슬을 켜진 순서대로 적는다.
        /// _guests, 손님의 Present, Flags를 사용하며, HologramRecords와 _guestWasPresent를 바꾼다.
        /// </summary>
        public void Track()
        {
            for (int i = 0; i < _guests.Length; i++)
            {
                bool present = _guests[i].Guest.Present;
                if (present && !_guestWasPresent[i]) HologramRecords.Meet(_guests[i].Profile);
                if (present && !NameHiddenNow(i)) HologramRecords.KnowName(_guests[i].Profile);
                _guestWasPresent[i] = present;
            }
            foreach (HologramGuest g in _guests)
            {
                for (int slot = 0; slot < g.Profile.SlotCount; slot++)
                    foreach (string id in g.Profile.SlotClues(slot))
                        if (Flags.IsOn(id)) HologramRecords.NoteClue(id);
            }
        }

        /// <summary>
        /// 혼자 남은 시간을 시작한다. 기록 정보가 없거나 이미 다 쓴 사람이면 바로 done을 부른다.
        /// leftGuest, done, context(경고를 붙일 오브젝트)를 사용하며, 시작했으면 Alone을 바꾸고 true를 반환한다.
        /// </summary>
        public bool BeginAlone(Client leftGuest, Action done, UnityEngine.Object context)
        {
            HologramProfile profile = ProfileOf(leftGuest);
            // 상담을 마칠 때마다 기록의 칸이 하나씩 열린다.
            HologramRecords.AddConsultation(profile);
            if (profile == null || profile.SlotText(HologramRecords.Consulted(profile) - 1).Length == 0)
            {
                // 짝지은 정보나 요약 글이 없으면 쓸 것이 없으므로 알리고 넘어간다.
                Debug.LogWarning($"[MonitorUI] '{leftGuest.name}'의 상담 기록 글이 없어 기록 없이 넘어간다. 손님과 기록 정보 짝, 글 key를 확인한다.", context);
                done?.Invoke();
                return false;
            }
            if (HologramRecordText.Complete(profile))
            {
                done?.Invoke();
                return false;
            }
            HologramRecords.Meet(profile);
            Alone = true;
            _aloneProfile = profile;
            _onRecordDone = done;
            return true;
        }

        /// <summary>
        /// 혼자 남은 시간에 이 사람의 기록을 쓸 수 있는지 확인한다.
        /// profile과 써야 할 사람을 사용하며, 쓸 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanWrite(HologramProfile profile) => Alone && profile != null && profile == _aloneProfile;

        /// <summary>
        /// 혼자 남은 시간의 기록을 다 썼으면 시간을 끝내고 알린다.
        /// 써야 할 사람의 기록을 사용하며, 끝냈으면 Alone과 알릴 곳을 비우고 true를 반환한다.
        /// </summary>
        public bool TryFinishRecord()
        {
            if (!Alone || !HologramRecordText.Complete(_aloneProfile)) return false;
            Alone = false;
            _aloneProfile = null;
            Action done = _onRecordDone;
            _onRecordDone = null;
            done?.Invoke();
            return true;
        }

        /// <summary>
        /// 확대하지 않은 동안 보일 사람을 정한다. 방에 있는 사람, 혼자 남은 시간의 사람, 가장 최근에 만난 사람, 넘겨 보는 목록의 첫 사람 순서로 고른다.
        /// _guests, Alone, HologramRecords.LastMet을 사용하며, 고른 사람(없으면 null)을 반환한다.
        /// </summary>
        public HologramProfile DefaultSelection()
        {
            foreach (HologramGuest g in _guests)
                if (g.Guest.Present) return g.Profile;
            if (Alone) return _aloneProfile;
            if (HologramRecords.LastMet != null) return HologramRecords.LastMet;
            // 아무도 만나지 않았으면 넘겨 보는 목록의 첫 사람을 보인다.
            IReadOnlyList<HologramProfile> roster = Roster();
            return roster.Count > 0 ? roster[0] : null;
        }

        /// <summary>
        /// 확대 화면에서 넘겨 보는 사람 목록을 만든다. 관리자를 정한 순서대로 먼저 두고, 관리자가 아닌 만난 사람을 만난 순서대로 뒤에 붙인다.
        /// _managers와 HologramRecords.Met을 사용하며, 다시 채운 _roster를 반환한다.
        /// </summary>
        public IReadOnlyList<HologramProfile> Roster()
        {
            _roster.Clear();
            foreach (HologramProfile m in _managers)
                if (m != null && !_roster.Contains(m)) _roster.Add(m);
            foreach (HologramProfile p in HologramRecords.Met)
                if (!_roster.Contains(p)) _roster.Add(p);
            return _roster;
        }

        /// <summary>
        /// 사람이 지금 이 방에 있는지 확인한다. 방에 있으면 진행 중인 상담이 하나 더 있는 것으로 센다.
        /// profile과 _guests를 사용하며, 방에 있으면 true를 반환한다.
        /// </summary>
        public bool InRoom(HologramProfile profile)
        {
            foreach (HologramGuest g in _guests)
                if (g.Profile == profile && g.Guest.Present) return true;
            return false;
        }

        /// <summary>
        /// 손님에 짝지은 기록 정보를 찾는다.
        /// guest와 _guests를 사용하며, 찾은 정보(없으면 null)를 반환한다.
        /// </summary>
        public HologramProfile ProfileOf(Client guest)
        {
            foreach (HologramGuest g in _guests)
                if (g.Guest == guest) return g.Profile;
            return null;
        }

        /// <summary>
        /// 손님의 이름을 대화창이 숨기는 때인지 돌려준다. 상담이 진행 중이면 대화창을 따르고, 대화 전이면 첫 상담의 설정을 따른다.
        /// index(_guests의 자리), _guestCases, 디렉터의 지금 상담을 사용하며, 숨기는 때면 true를 반환한다.
        /// </summary>
        private bool NameHiddenNow(int index)
        {
            EyeMazeDirector director = _flow.Director;
            ClientCase active = director.Client.ActiveCase;
            // 이어지는 상담도 대화창과 같게 보이도록 진행 중인 상담을 먼저 본다.
            if (active != null && active.Npc == _guests[index].Guest) return director.Client.NameHidden;
            ClientCase first = _guestCases[index];
            return first != null && first.HideNameUntilIntro;
        }
    }
}
