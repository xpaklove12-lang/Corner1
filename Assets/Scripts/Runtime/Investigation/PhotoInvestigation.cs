using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진과 조사 글을 읽고 지도 조건을 골라 수사팀이 수색할 범위를 정한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        private const int PHOTOS_PER_STAGE = 3;

        [Header("지도 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [Tooltip("이번 사건에서 대조하는 사진 묶음 수")]
        [SerializeField, Min(1)] private int _groups = 1;
        [SerializeField] private GameObject _workspace;
        [SerializeField] private MapConditions _conditions;
        [SerializeField] private GameObject _preview;
        [SerializeField] private TMP_Text _mapHint;
        [SerializeField] private SearchCircle _circle;
        [Tooltip("수색 범위를 정하는 동안 지도 조건 자리에 나오는 칸")]
        [SerializeField] private GameObject _aimPanel;
        [SerializeField] private Button _aimCancel;
        [Tooltip("시신을 찾은 구역의 범례")]
        [SerializeField] private GameObject _siteLegend;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private Button _toggle;
        [SerializeField] private TMP_Text _mode;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _notes;
        [SerializeField] private TMP_Text _area;

        [Header("조사 글")]
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _survey;
        [Tooltip("그 사진을 볼 때의 마음의 소리")]
        [SerializeField] private TMP_Text _voice;
        [SerializeField] private TMP_Text[] _numbers;

        private string _shown;
        private int _index;
        private bool _aiming;

        private int PhotoCount => _groups * PHOTOS_PER_STAGE;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 조건과 수색 범위를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
        internal string District => _circle.Block;
        internal bool Mapping => _workspace.activeSelf;

        void Awake()
        {
            _toggle.interactable = false;
            _circle.Changed += Refresh;
            _conditions.Changed += Refresh;
        }

        void OnDestroy()
        {
            _circle.Changed -= Refresh;
            _conditions.Changed -= Refresh;
        }

        /// <summary>기록 flag와 처음 표시한 사진을 기준으로 조사 글과 지도 보기 상태를 맞춘다.</summary>
        internal void ShowGroup(string flag)
        {
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            _toggle.interactable = _shown != null;
            SetMap(_shown != null && (_index < 0 || Mapping));
        }

        /// <summary>사진 묶음 group에서 지금까지 받은 사진 수를 반환한다.</summary>
        internal int ReceivedIn(int group) => Mathf.Clamp(_reader.PhotoCount - group * PHOTOS_PER_STAGE, 0, PHOTOS_PER_STAGE);

        /// <summary>사진과 지도 대조 화면을 전환한다. 고른 조건은 유지된다.</summary>
        public void ToggleMap()
        {
            if (Mapping && _index < 0) SelectSite(0);
            else SetMap(!Mapping);
        }

        /// <summary>open이 참이면 큰 지도와 지도 조건을, 거짓이면 사진을 연다.</summary>
        private void SetMap(bool open)
        {
            _workspace.SetActive(open);
            _preview.SetActive(!open);
            _mode.text = Strings.Get(open ? "case.backPhotos" : "case.mapCompare");
            _route.SetPhotoTools(!open && !string.IsNullOrEmpty(_shown));
            Refresh();
        }

        /// <summary>지금 보는 사진의 번호와 조사 글, 마음의 소리를 사진 아래에 표시한다. 수색 범위를 정하는 동안에는 놓은 구역을, 사진이 없는 기록에서는 안내를 표시한다.</summary>
        private void ShowSurvey()
        {
            for (int i = 0; i < _numbers.Length; i++)
                _numbers[i].text = (Mathf.Max(0, _index) * PHOTOS_PER_STAGE + i + 1).ToString("00");
            bool aiming = Mapping && _aiming && !_reader.SiteFound;
            _voice.text = aiming || _index < 0 ? "" : VoiceOf(_index * PHOTOS_PER_STAGE + _route.CurrentSlot).Replace("\n", "   ");
            _mapHint.text = Strings.Get(aiming ? "case.checkArea" : Mapping ? "case.conditions" : "case.expandHint");
            if (aiming)
            {
                _heading.text = Strings.Get("case.mapTitle");
                _survey.text = _circle.Placed ? string.Format(Strings.Get("case.searchBlock"), District) : Strings.Get("case.pickArea");
            }
            else if (_index < 0)
            {
                _heading.text = Strings.Get("case.mapTitle");
                _survey.text = Strings.Get("case.openPhoto");
            }
            else
            {
                int slot = _route.CurrentSlot;
                _heading.text = string.Format(Strings.Get("case.survey"), _index * PHOTOS_PER_STAGE + slot + 1);
                _survey.text = SurveyOf(_index * PHOTOS_PER_STAGE + slot);
            }
        }

        /// <summary>받은 순서 index의 사진을 본 순간의 마음의 소리를 한 줄에 하나씩 반환한다.</summary>
        internal string VoiceOf(int index) => Strings.Get(_reader.FileAt(index / PHOTOS_PER_STAGE) + ".voice" + index % PHOTOS_PER_STAGE);

        /// <summary>받은 순서 index의 사진에 붙은 조사 글을 반환한다.</summary>
        internal string SurveyOf(int index) => Strings.Get(_reader.FileAt(index / PHOTOS_PER_STAGE) + ".survey" + index % PHOTOS_PER_STAGE);

        /// <summary>지금까지 받은 사진의 조사 글을 순서대로 이어 반환한다. 받은 사진이 없으면 빈 글이다.</summary>
        internal string Surveys()
        {
            string surveys = "";
            for (int i = 0; i < Mathf.Min(_reader.PhotoCount, PhotoCount); i++)
            {
                if (i > 0) surveys += "\n";
                surveys += SurveyOf(i);
            }
            return surveys;
        }

        /// <summary>번호 index에 해당하는 사진을 원래 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            SetMap(false);
            _route.OpenPhoto(index / PHOTOS_PER_STAGE, index % PHOTOS_PER_STAGE);
        }

        /// <summary>세 장을 받기 전에는 다음 판으로 진행한다. 이후에는 지도를 열고, 조건을 모두 고르고 원을 놓은 뒤에만 파견을 허용한다.</summary>
        internal bool CanContinue()
        {
            if (_index < 0 || _reader.SiteFound || !_reader.Reading || !AllReceived) return true;
            if (!Mapping)
            {
                SetMap(true);
                return false;
            }
            if (!_conditions.Complete) return false;
            if (_aiming) return _circle.Placed;
            _aiming = true;
            Refresh();
            return false;
        }

        /// <summary>구역 이름 block이 지도에 놓은 수색 범위 안에 있으면 참을 반환한다.</summary>
        internal bool Covers(string block) => _circle.Covers(block);

        /// <summary>놓아 둔 수색 범위를 지우고 조건 고르기로 돌아간다. 고른 조건은 남는다. 출동한 뒤 결과를 기다리는 동안에는 바뀌지 않는다.</summary>
        public void CancelSearch()
        {
            if (Locked) return;
            _aiming = false;
            _circle.Clear();
            Refresh();
        }

        /// <summary>받은 사진과 고른 조건, 수색 범위 지정 상태로 화면의 칸과 안내, 진행 단추를 갱신한다.</summary>
        internal void Refresh()
        {
            bool editing = Mapping && _index >= 0 && !_reader.SiteFound;
            _aimPanel.SetActive(editing && _aiming);
            _aimCancel.interactable = !Locked;
            _conditions.Show(editing && !_aiming, !Locked, _reader.SiteFound ? _reader.Site : null);
            _siteLegend.SetActive(_reader.SiteFound);
            _circle.SetAiming(editing && _aiming && !Locked);
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown)) return;
            ShowSurvey();
            string zone = _circle.Placed ? District : Strings.Get("case.undecided");
            string status = _reader.SiteFound ? "case.teamCounts" : "case.counts";
            _summary.text = string.Format(Strings.Get(status), Mathf.Min(_reader.PhotoCount, PhotoCount), PhotoCount,
                _conditions.Chosen, _conditions.Count, zone, _reader.AttemptsLeft);
            _title.text = Flags.TitleOf(_shown);
            _notes.text = Mapping ? "" : Flags.TextOf(_shown);
            _area.text = string.Format(Strings.Get("case.remaining"), _conditions.Remaining);
            if (_reader.SiteFound)
            {
                _notes.text = string.Format(Strings.Get("case.dispatched"), _reader.Site);
                _reader.RestoreAction();
            }
            else if (!_reader.Reading) _reader.RestoreAction();
            else if (!AllReceived) _reader.ShowAction("case.nextGroup");
            else if (!Mapping) _reader.ShowAction("case.mapCompare");
            else if (!_conditions.Complete)
            {
                _confirm.interactable = false;
                _reader.ShowAction("case.chooseConditions");
            }
            else if (_aiming)
            {
                _confirm.interactable = _circle.Placed;
                _notes.text = Strings.Get("case.aimGuide");
                if (_circle.Placed) _title.text = string.Format(Strings.Get("case.searchBlock"), District);
                _reader.ShowAction(_circle.Placed ? "case.sendTeam" : "case.pickArea");
            }
            else
            {
                _notes.text = Strings.Get("case.readyToAim");
                _reader.ShowAction("case.checkArea");
            }
        }
    }
}
