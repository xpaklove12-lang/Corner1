using System;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>인사 조회 원본 또는 조직도 전용 직원 기록을 한 사람의 야간 배정과 연결한다.</summary>
    [Serializable]
    internal sealed class FoundationEmployee
    {
        private enum Authority { None, Controller, Deputy }

        [Header("소속과 인사 조회 원본")]
        [SerializeField] private int _unit;
        [SerializeField] private Rect _portrait;
        [SerializeField] private CaseDay _source;
        [SerializeField] private int _personIndex;

        [Header("원본이 없는 직원")]
        [SerializeField] private LocalizedString _name;
        [SerializeField] private LocalizedString _role;
        [SerializeField] private LocalizedString _note;

        [Header("야간 근무")]
        [SerializeField, Range(1, 8)] private int _room;
        [SerializeField, Range(0, 99)] private int _digits;
        [SerializeField] private Authority _authority;

        internal int Unit => _unit;
        internal Rect Portrait => _portrait;
        internal string Name => _source ? _source.Identity.NameOf(_personIndex) : _name.GetLocalizedString();
        internal string Role => _source ? _source.Identity.WorkplaceOf(_personIndex) : _role.GetLocalizedString();
        internal string Note => _source ? _source.Identity.NoteOf(_personIndex) : _note.GetLocalizedString();
        internal int Room => _room;
        internal string Digits => _digits.ToString("00");

        /// <summary>인사 조회에서 열람한 사건 day와 원본 인물 번호 index가 이 직원과 일치하면 참을 반환한다.</summary>
        internal bool Matches(CaseDay day, int index) => _source == day && _personIndex == index;

        /// <summary>선택한 사건 day의 시신이 이 직원으로 확인되는지 원본의 인물 번호로 판정한다.</summary>
        internal bool IsVictim(CaseDay day) => _source == day && day.Identity.IsOwner(_personIndex);

        /// <summary>배정실 room과 사번 끝자리 digits, 직인 권한을 대조해 첫 불일치 사유를 반환한다.</summary>
        internal string Mismatch(int room, int digits)
        {
            if (_room != room) return "wrongRoom";
            if (_digits != digits) return "wrongBand";
            return _authority == Authority.Controller || _authority == Authority.Deputy ? null : "wrongSeal";
        }
    }
}
