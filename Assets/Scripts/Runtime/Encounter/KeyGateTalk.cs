using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 맞는 열쇠를 자물쇠에 끼운 뒤 문 앞 대화가 끝날 때까지의 상태를 맡는다.
    /// 열 열쇠와 문을 기억해 두고, 문 앞 대화를 선택지 없이 진행하는 동안 켤 플래그를 미뤄 둔다.
    /// 문 열기, 연출, 대화 진행은 디렉터가 한다.
    /// </summary>
    public class KeyGateTalk : IKeyGateTalkView
    {
        private readonly List<string> _deferredFlags = new List<string>();
        private string _key;
        private string _gateFlag;
        private int _gateRing = -1;
        private bool _gateOpened;

        /// <summary>열쇠를 쓰는 장면이나 문 쪽으로 다가가는 장면을 기다리는 중인지</summary>
        public bool Pending { get; private set; }

        /// <summary>열쇠로 연 문 앞 대화를 선택지 없이 진행하는 중인지</summary>
        public bool AutoTalk { get; private set; }

        /// <summary>열쇠로 연 문 앞 대화에 이어지는 장면에서 선택지를 고르는 중인지. 이 대화가 끝나야 문 앞 대화가 끝난다</summary>
        public bool FollowTalk { get; private set; }

        /// <summary>
        /// 쓸 열쇠와 열 문을 기억하고 장면을 기다리게 한다.
        /// key(열쇠 단서 플래그), gateFlag(문 플래그), ring(문이 있는 고리)을 사용하며, 기억한 열쇠와 문, Pending을 바꾼다.
        /// </summary>
        public void Hold(string key, string gateFlag, int ring)
        {
            _key = key;
            _gateFlag = gateFlag;
            _gateRing = ring;
            Pending = true;
        }

        /// <summary>
        /// 기억해 둔 열쇠와 문을 꺼내고 기다림을 끝낸다.
        /// 기억해 둔 열쇠와 문을 사용하며, 기다리는 중이었으면 true와 함께 key, gateFlag, ring을 돌려주고 기억을 비운다.
        /// </summary>
        public bool TakeHeld(out string key, out string gateFlag, out int ring)
        {
            key = _key;
            gateFlag = _gateFlag;
            ring = _gateRing;
            if (!Pending) return false;
            Pending = false;
            _key = null;
            _gateFlag = null;
            _gateRing = -1;
            return true;
        }

        /// <summary>
        /// 열쇠로 문을 연 뒤 문 쪽으로 다가가는 동안 다시 기다리게 한다. 문을 열었다고 기록한다.
        /// 입력값은 없으며, Pending과 문을 열었는지를 바꾼다.
        /// </summary>
        public void WaitForDoor()
        {
            _gateOpened = true;
            Pending = true;
        }

        /// <summary>
        /// 문 앞 대화를 선택지 없이 시작한다. 기다림을 끝내고 미뤄 둔 플래그를 비운다.
        /// 입력값은 없으며, Pending, AutoTalk, 미뤄 둔 플래그를 바꾼다.
        /// </summary>
        public void BeginAutoTalk()
        {
            Pending = false;
            AutoTalk = true;
            _deferredFlags.Clear();
        }

        /// <summary>
        /// 문 앞 대화의 기다림만 끝낸다. 문 앞 대화 장면이 없을 때 쓴다.
        /// 입력값은 없으며, Pending을 바꾼다.
        /// </summary>
        public void StopWaiting() => Pending = false;

        /// <summary>
        /// 선택지 없이 진행하던 문 앞 대화를 이어지는 장면의 대화로 넘긴다. 미뤄 둔 플래그와 문을 열었는지는 문 앞 대화가 끝날 때까지 둔다.
        /// 입력값은 없으며, AutoTalk와 FollowTalk를 바꾼다.
        /// </summary>
        public void BeginFollowTalk()
        {
            AutoTalk = false;
            FollowTalk = true;
        }

        /// <summary>
        /// 문 앞 대화가 끝날 때 켤 플래그를 미뤄 둔다.
        /// flag를 사용하며, 미뤄 둔 플래그를 바꾼다.
        /// </summary>
        public void DeferFlag(string flag) => _deferredFlags.Add(flag);

        /// <summary>
        /// 문 앞 대화를 끝내고 미뤄 둔 플래그를 켠다.
        /// setFlag(플래그를 켜는 함수)를 사용하며, AutoTalk, FollowTalk, 미뤄 둔 플래그, 문을 열었는지를 바꾸고 열쇠로 문을 열었으면 true를 반환한다.
        /// </summary>
        public bool EndAutoTalk(Action<string> setFlag)
        {
            AutoTalk = false;
            FollowTalk = false;
            foreach (string f in _deferredFlags) setFlag(f);
            _deferredFlags.Clear();
            bool opened = _gateOpened;
            _gateOpened = false;
            return opened;
        }

        /// <summary>
        /// 모든 상태를 처음으로 되돌린다.
        /// 입력값은 없으며, 기억한 열쇠와 문, Pending, AutoTalk, FollowTalk, 미뤄 둔 플래그, 문을 열었는지를 바꾼다.
        /// </summary>
        public void Clear()
        {
            Pending = false;
            _key = null;
            _gateFlag = null;
            _gateRing = -1;
            _gateOpened = false;
            AutoTalk = false;
            FollowTalk = false;
            _deferredFlags.Clear();
        }
    }
}
