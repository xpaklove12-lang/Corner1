using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>용의자가 찍힌 사진을 스캔 띠로 살펴보며 몽타주를 맞추고, 가장 닮은 수배자를 조회해 보고하는 컴퓨터 창. 틀린 사람을 거듭 보고하면 수사에서 제외된다. 맞는 수배자가 없는 날에는 경찰 자료 검색으로 이어진다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class WantedWindow : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("현지화 문구")]
        [Tooltip("사진 아래에 적는 스캔 방법")]
        [SerializeField] private LocalizedString _textNotes;
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("몽타주를 완성하고 조회하기 전의 안내")]
        [SerializeField] private LocalizedString _textReady;
        [Tooltip("{0}은 조회한 사람의 이름, {1}은 부위의 수, {2}는 몽타주와 같은 부위의 수")]
        [SerializeField] private LocalizedString _textPicked;
        [Tooltip("조회한 사람이 이미 무관한 것으로 밝혀졌을 때의 안내")]
        [SerializeField] private LocalizedString _textLastChance;
        [SerializeField] private LocalizedString _textDone;
        [Tooltip("몽타주를 바르게 맞췄지만 맞는 수배자가 없을 때의 안내")]
        [SerializeField] private LocalizedString _textMissing;
        [Tooltip("강연수에게 보내는 보고. {0}은 조회한 사람의 이름")]
        [SerializeField] private LocalizedString _textReply;
        [Tooltip("{0}은 나이, {1}은 죄명")]
        [SerializeField] private LocalizedString _textRecord;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private IdentityWindow _identity;

        [Header("용의자가 찍힌 사진")]
        [SerializeField] private WantedPhoto _photo;
        [SerializeField] private LocalizeStringEvent _photoTitle;
        [SerializeField] private WantedScanBand _band;
        [SerializeField] private TMP_Text _notes;

        [Header("몽타주")]
        [SerializeField] private WantedFace _montage;
        [Tooltip("부위를 바꾸는 화살표 단추")]
        [SerializeField] private Button[] _arrows;
        [SerializeField] private Button _search;
        [Tooltip("사진을 치우고 몽타주와 수배자를 나란히 놓는 이동")]
        [SerializeField] private WantedSlide _slide;
        [Tooltip("비교를 그만두고 사진과 몽타주로 돌아가는 단추")]
        [SerializeField] private Button _revise;

        [Header("조회 결과")]
        [Tooltip("몽타주를 부위마다 대조해 후보를 줄여 가는 과정")]
        [SerializeField] private WantedLookup _lookup;
        [Tooltip("조회한 사람의 얼굴과 글. 조회하기 전에는 숨긴다")]
        [SerializeField] private CanvasGroup _result;
        [SerializeField] private WantedFace _face;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _record;
        [Tooltip("잘못 체포한 사람에게 찍히는 도장")]
        [SerializeField] private GameObject _stamp;
        [Tooltip("잘못 체포한 사람의 투명도")]
        [SerializeField, Range(0f, 1f)] private float _clearedAlpha = 0.4f;

        [Header("보고")]
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _report;
        [SerializeField] private LocalizeStringEvent _reportLabel;
        [Tooltip("경찰 자료 검색을 여는 단추. 맞는 수배자가 없을 때 보고 단추 자리에 나오고, 오세림의 연락을 받은 뒤에 눌린다")]
        [SerializeField] private Button _archive;

        // 보고했다가 무관한 것으로 밝혀진 수배자들의 번호
        private readonly HashSet<int> _cleared = new HashSet<int>();
        // 부위 순서대로 고른 부위 번호. 0은 아직 고르지 않은 칸이다
        private int[] _parts;
        private int _found = NONE;
        // 보고를 보내고 강연수의 답이나 다시 하기를 기다리는 중인지
        private bool _waiting;
        // 몽타주가 맞는데 맞는 수배자가 없는지. 더는 고칠 것이 없어 창을 잠근다
        private bool _missing;
        private bool _archiveCalled;
        private bool _archiveReady;

        private WantedList List => _calendar.Today.WantedList;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>맞는 사람을 보고했는지</summary>
        internal bool Solved { get; private set; }
        /// <summary>부위 순서대로 고른 부위 번호</summary>
        internal IReadOnlyList<int> Parts => _parts;

        void Awake()
        {
            _parts = new int[List.Features.Length];
            if (!List.PhotoTitle.IsEmpty) _photoTitle.StringReference = List.PhotoTitle;
            if (!List.ReportLabel.IsEmpty) _reportLabel.StringReference = List.ReportLabel;
        }

        void OnEnable()
        {
            _photo.Finished += Refresh;
            _slide.Arrived += Refresh;
            _lookup.Finished += FinishLookup;
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            _photo.Finished -= Refresh;
            _slide.Arrived -= Refresh;
            _lookup.Finished -= FinishLookup;
            Loc.LanguageChanged -= Refresh;
        }

        /// <summary>부위 순서 feature의 칸을 다음 부위로 바꾼다.</summary>
        public void NextPart(int feature) => ChangePart(feature, 1);

        /// <summary>부위 순서 feature의 칸을 이전 부위로 바꾼다.</summary>
        public void PreviousPart(int feature) => ChangePart(feature, -1);

        /// <summary>완성한 몽타주와 가장 닮은 수배자를 찾고, 사진을 치운 뒤 대조 과정을 거쳐 몽타주와 나란히 보인다.</summary>
        public void Search()
        {
            _missing = List.Archive != null && List.IsAnswer(_parts);
            _found = List.Closest(_parts);
            _slide.Show(true);
            _lookup.Begin(_parts, _found);
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>경찰 자료 검색 창을 연다.</summary>
        public void OpenArchive() => _messenger.OpenArchive();

        /// <summary>조회 결과를 지우고 사진을 다시 가져와, 맞춰 둔 몽타주를 그대로 이어서 고치게 한다.</summary>
        public void Revise()
        {
            _found = NONE;
            _slide.Show(false);
            _lookup.Clear();
            Refresh();
        }

        /// <summary>조회한 사람을 강연수에게 보고하고 답이 올 때까지 창을 잠근다. 답은 맞는 사람인지와 남은 기회에 따라 달라진다. 시신의 신원을 찾는 날에 맞는 사람이면 보고 대신 신원을 확정한다.</summary>
        public void Report()
        {
            int suspect = _found;
            if (List.IdentifiesBody && List.Matches(suspect))
            {
                Solved = true;
                Refresh();
                _identity.ConfirmUnlisted();
                return;
            }
            LocalizedString answer = List.Matches(suspect) ? List.SolvedReply
                : _cleared.Count + 1 < List.Chances ? List.WrongReply : List.RemovedReply;
            _waiting = true;
            Refresh();
            _messenger.ReportWanted(
                () => string.Format(Pick(List.Reply, _textReply), NameOf(suspect)),
                answer, () => NameOf(suspect), () => ReceiveAnswer(suspect));
        }

        /// <summary>대조가 끝나면 결과를 보이고, 맞는 수배자가 없으면 오세림과의 대화를 한 번만 예약한다. 그 대화가 끝나면 경찰 자료 검색을 쓸 수 있게 한다.</summary>
        private void FinishLookup()
        {
            Refresh();
            if (!_missing || _archiveCalled) return;
            _archiveCalled = true;
            _messenger.CallArchive(List.Archive, () =>
            {
                _archiveReady = true;
                if (isActiveAndEnabled) Refresh();
            });
        }

        /// <summary>부위 순서 feature의 번호를 step만큼 넘기고 이전 조회 결과를 지운다. 끝을 넘으면 반대쪽 끝으로 이어지고 빈 칸으로는 돌아가지 않는다.</summary>
        private void ChangePart(int feature, int step)
        {
            int count = List.Features[feature].Count;
            int current = _parts[feature];
            _parts[feature] = current == 0 ? (step > 0 ? 1 : count) : (current - 1 + step + count) % count + 1;
            _found = NONE;
            Refresh();
        }

        /// <summary>용의자 suspect에 대한 답을 다 받으면 정답일 때 업무 종료를 확인한다. 오답은 도장을 찍고 기회를 모두 썼으면 수사에서 제외된다.</summary>
        private void ReceiveAnswer(int suspect)
        {
            Solved = List.Matches(suspect);
            if (!Solved) _cleared.Add(suspect);
            _waiting = !Solved && _cleared.Count >= List.Chances;
            if (isActiveAndEnabled) Refresh();
            if (_waiting) _messenger.Dismiss(Restart);
            else if (Solved) _identity.TryFinishDay();
        }

        /// <summary>몽타주와 조회 결과, 도장, 스캔 띠를 처음으로 되돌려 몽타주부터 다시 맞추게 한다.</summary>
        private void Restart()
        {
            _cleared.Clear();
            System.Array.Clear(_parts, 0, _parts.Length);
            _found = NONE;
            _waiting = false;
            _band.ResetPlace();
            _slide.ResetPlace();
            _lookup.Clear();
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>오늘의 글 own이 비어 있지 않으면 그것을, 비어 있으면 창에 정해 둔 글 usual을 현재 언어로 반환한다.</summary>
        private static string Pick(LocalizedString own, LocalizedString usual) => (own.IsEmpty ? usual : own).GetLocalizedString();

        /// <summary>번호 index인 수배자의 이름을 현재 언어로 반환한다.</summary>
        private string NameOf(int index) => List.Suspects[index].Name.GetLocalizedString();

        /// <summary>몽타주와 조회 결과, 보고 상태에 맞춰 창의 모든 칸과 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            bool usable = _photo.Ready && !_waiting && !Solved && !_missing;
            bool complete = _parts.All(part => part > 0);
            bool cleared = _cleared.Contains(_found);
            // 칸을 미는 동안에는 조회 결과를 숨기고, 자리를 잡으면 대조하는 얼굴을, 대조가 끝나면 찾은 사람을 보인다.
            bool settled = _found != NONE && _slide.Settled;
            bool shown = settled && !_lookup.Running;
            bool missing = shown && _missing;
            // 스캔 단추를 눌러 확대와 가공을 마치기 전에는 스캔하거나 몽타주를 맞출 수 없으므로 안내를 비워 둔다.
            _notes.text = _photo.Ready && !List.IdentifiesBody ? _textNotes.GetLocalizedString() : string.Empty;
            _montage.Show(List, _parts);
            foreach (Button arrow in _arrows) arrow.interactable = usable;
            _search.interactable = usable && complete && _found == NONE;
            _revise.interactable = usable && shown;
            // 맞는 수배자가 없으면 신상을 숨겨 빈 윤곽만 남긴다.
            _result.gameObject.SetActive(settled && !missing);
            ShowResult(shown && !missing, cleared);
            _status.text = !_photo.Ready || _found != NONE && !shown ? string.Empty
                : missing ? _textMissing.GetLocalizedString()
                : Solved ? Pick(List.Done, _textDone)
                : cleared ? _textLastChance.GetLocalizedString()
                : _found != NONE ? string.Format(_textPicked.GetLocalizedString(), NameOf(_found), _parts.Length, _lookup.SameCount)
                : (complete ? _textReady : _textGuide).GetLocalizedString();
            _report.interactable = usable && shown && !cleared;
            _report.gameObject.SetActive(!missing);
            _archive.gameObject.SetActive(missing);
            _archive.interactable = _archiveReady;
        }

        /// <summary>shown이 참이면 조회한 사람의 얼굴과 신상, 부위마다의 일치 표시를 보이고, 이미 무관한 것으로 밝혀졌는지 cleared에 따라 흐리게 하고 도장을 찍는다.</summary>
        private void ShowResult(bool shown, bool cleared)
        {
            _stamp.SetActive(shown && cleared);
            _result.alpha = shown && cleared ? _clearedAlpha : 1f;
            if (!shown) return;
            WantedList.Suspect suspect = List.Suspects[_found];
            _lookup.ShowMarks();
            _face.Show(List, suspect.Parts);
            _name.text = NameOf(_found);
            _record.text = string.Format(_textRecord.GetLocalizedString(), suspect.Age, suspect.Charge.GetLocalizedString());
        }
    }
}
