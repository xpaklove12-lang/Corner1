using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>하루에 눈이 여럿이면 지금 수사할 눈을 바꾸고 사진, 지도, 신원 확인, 옵토그래퍼와 메신저를 그 눈에 맞춘다.</summary>
    public sealed class CaseSwitch : MonoBehaviour
    {
        [Header("단계 문구")]
        [SerializeField] private LocalizedString _textReading;
        [SerializeField] private LocalizedString _textSearch;
        [SerializeField] private LocalizedString _textIdentity;
        [SerializeField] private LocalizedString _textDone;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;

        [Header("눈에 맞춰 바뀌는 장비와 창")]
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private IdentityWindow _identity;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private CaseDesktop _desktop;

        internal int Count => _calendar.CaseCount;
        internal int Index => _calendar.CaseIndex;
        // 연출이나 보고가 끝나기 전에 눈이 바뀌면 결과가 다른 눈에 남으므로 그동안은 바꾸지 못하게 한다.
        internal bool Locked => !_handover.LensReady || _messenger.InBriefing || _reader.Searching || _identity.Busy || _puzzle.Busy;

        /// <summary>인계가 끝나 옵토그래퍼로 판독할 수 있는지</summary>
        internal bool LensReady => _handover.LensReady;

        // 풀이 직후 기억을 기다리는 상태를 알려 주는 프로퍼티 추가
        /// <summary>확대한 렌즈 안에서 판을 막 풀어 기억이 떠오르기를 기다리는지</summary>
        internal bool AwaitingMemory => _puzzle.InScope && _puzzle.AwaitingMemory;

        /// <summary>번호 index의 눈으로 바꾸고 모든 화면에 그 눈의 진행 상태를 되살린다. 바꿀 수 없을 때는 아무것도 하지 않는다.</summary>
        internal void Select(int index)
        {
            if (index == Index || Locked) return;
            bool open = _reader.Leave();
            _calendar.SelectCase(index);
            _reader.Enter(open);
            _puzzle.ShowCase();
            _identity.ShowCase();
            _desktop.UpdateDocument();
            // 망막 데이터를 열기 전이면 답장 칸의 파일 이름도 고른 눈의 것으로 맞춘다.
            if (_handover.Pending) _messenger.RefreshLens(true);
        }

        /// <summary>시범을 마치고 오늘의 사건을 1일차로 바꾼다. 사진, 퍼즐, 신원 확인을 1일차의 눈으로 바꾸고 인계를 처음부터 다시 시작한다.</summary>
        internal void EndPractice()
        {
            _reader.Leave();
            _calendar.EndPractice();
            _reader.Enter(false);
            _puzzle.ShowCase();
            _identity.ShowCase();
            _handover.Restart();
            _desktop.UpdateDocument();
        }

        /// <summary>번호 index의 눈 주인 이름표를 반환한다.</summary>
        internal string NameOf(int index) => _calendar.CaseAt(index).Victim;

        /// <summary>번호 index의 눈이 어느 단계까지 왔는지 나타내는 문구를 반환한다.</summary>
        internal LocalizedString StageOf(int index)
        {
            CaseDay day = _calendar.CaseAt(index);
            if (_identity.IsConfirmed(day)) return _textDone;
            if (_reader.IsFound(day)) return _textIdentity;
            return _reader.HasAllPhotos(day) ? _textSearch : _textReading;
        }
    }
}
