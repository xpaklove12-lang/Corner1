using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진별 범위를 겹쳐 보고 수사팀이 수색할 범위를 지도에 정한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        private const int PHOTOS_PER_STAGE = 3;

        [Header("지도 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [Tooltip("이번 사건에서 대조하는 사진 묶음 수")]
        [SerializeField, Min(1)] private int _groups = 1;
        [SerializeField] private GameObject _workspace;
        [SerializeField] private PhotoRanges _ranges;
        [SerializeField] private GameObject _preview;
        [SerializeField] private TMP_Text _mapHint;
        [SerializeField] private SearchCircle _circle;
        [Tooltip("수색 범위를 정하는 동안 판독 목록 자리에 나오는 칸")]
        [SerializeField] private GameObject _aimPanel;
        [SerializeField] private Button _aimCancel;
        [Tooltip("최다 중첩 구역의 범례")]
        [SerializeField] private GameObject _peakLegend;
        [SerializeField] private Button[] _sites;
        [SerializeField] private int[] _observations;
        [SerializeField] private GameObject[] _pins;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private Button _toggle;
        [SerializeField] private TMP_Text _mode;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _notes;
        [SerializeField] private TMP_Text _area;

        [Header("사진별 판독")]
        [SerializeField] private TMP_Text _question;
        [SerializeField] private TMP_Text _guide;
        [SerializeField] private Button[] _options;
        [SerializeField] private TMP_Text[] _clues;
        [SerializeField] private GameObject[] _checks;
        [SerializeField] private TMP_Text[] _numbers;
        [SerializeField] private Button[] _rows;
        [SerializeField] private TMP_Text[] _rowNumbers;
        [SerializeField] private TMP_Text[] _answers;

        private int[] _layers;
        private string _shown;
        private int _index;
        private int[] _choices;
        private bool _aiming;

        private int PhotoCount => _groups * PHOTOS_PER_STAGE;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 특징과 수색 범위를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
        internal string District => _circle.Block;
        internal bool Mapping => _workspace.activeSelf;

        void Awake()
        {
            _layers = new int[_observations.Length];
            _choices = new int[_observations.Length];
            _toggle.interactable = false;
            _circle.Changed += Refresh;
        }

        void OnDestroy()
        {
            _circle.Changed -= Refresh;
        }

        /// <summary>기록 flag와 처음 표시한 사진을 기준으로 판독 문항과 지도 보기 상태를 맞춘다.</summary>
        internal void ShowGroup(string flag)
        {
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            _toggle.interactable = _shown != null;
            SetMap(_shown != null && (_index < 0 || Mapping));
        }

        /// <summary>사진 묶음 group에서 지금까지 받은 사진 수를 반환한다.</summary>
        internal int ReceivedIn(int group) => Mathf.Clamp(_reader.PhotoCount - group * PHOTOS_PER_STAGE, 0, PHOTOS_PER_STAGE);

        /// <summary>묶음 group에서 받은 사진의 특징을 모두 골랐는지 반환한다.</summary>
        private bool Chosen(int group) => _layers[group] == (1 << ReceivedIn(group)) - 1;

        /// <summary>사진과 지도 대조 화면을 전환하고 사진별 범위 선택을 유지한다.</summary>
        public void ToggleMap()
        {
            if (Mapping && _index < 0) SelectSite(0);
            else SetMap(!Mapping);
        }

        /// <summary>open이 참이면 큰 지도와 단서 목록을 열고 현재 자료의 선택 범위를 복원한다.</summary>
        private void SetMap(bool open)
        {
            _workspace.SetActive(open);
            _preview.SetActive(!open);
            _mode.text = Strings.Get(open ? "case.backPhotos" : "case.mapCompare");
            _route.SetPhotoTools(!open && !string.IsNullOrEmpty(_shown));
            RefreshRanges();
            Refresh();
        }

        /// <summary>선택지 option으로 사진별 특징을 바꾸고 같은 항목을 다시 누르면 해당 단서를 지운다.</summary>
        public void ToggleClue(int option)
        {
            if (Locked || _aiming || Mapping || _index < 0 || option / 2 != _route.CurrentSlot) return;
            int bit = 1 << (option / 2);
            int choice = (option % 2) * bit;
            if ((_layers[_index] & bit) != 0 && (_choices[_index] & bit) == choice)
                _layers[_index] &= ~bit;
            else
            {
                _layers[_index] |= bit;
                _choices[_index] = (_choices[_index] & ~bit) | choice;
            }
            RefreshRanges();
            Refresh();
        }

        /// <summary>모든 사진의 선택을 두 지도의 촬영점과 중첩 범위에 반영한다.</summary>
        private void RefreshRanges()
        {
            int mask = 0;
            int alternatives = 0;
            for (int i = 0; i < _layers.Length; i++)
            {
                mask |= _layers[i] << (i * PHOTOS_PER_STAGE);
                alternatives |= (_choices[i] ^ _observations[i]) << (i * PHOTOS_PER_STAGE);
            }
            for (int i = 0; i < _sites.Length; i++)
            {
                bool visible = (mask & (1 << i)) != 0;
                _sites[i].gameObject.SetActive(visible);
                _pins[i].SetActive(visible);
            }
            _ranges.Draw(mask, alternatives);
        }

        /// <summary>현재 묶음과 사진 번호에 맞춰 질문, 답 두 개와 확대 지도의 판독 목록을 갱신한다.</summary>
        private void ShowChoices()
        {
            bool editable = _index >= 0 && !Locked;
            int received = _index >= 0 ? ReceivedIn(_index) : 0;
            int slot = _route.CurrentSlot;
            bool choosing = editable && !Mapping;
            _guide.gameObject.SetActive(!choosing);
            bool aiming = Mapping && _aiming && !_reader.SiteFound;
            _mapHint.text = Strings.Get(aiming ? "case.checkArea" : Mapping ? "case.reviewList" : "case.expandHint");
            _question.text = choosing
                ? string.Format(Strings.Get("case.photoQuestion"), _index * PHOTOS_PER_STAGE + slot + 1,
                    Strings.Get(_shown + ".question" + slot))
                : Strings.Get(Mapping ? "case.mapTitle" : "case.photos");
            if (aiming)
                _guide.text = _circle.Placed ? string.Format(Strings.Get("case.searchBlock"), District) : Strings.Get("case.pickArea");
            else if (!choosing)
                _guide.text = Strings.Get(Mapping ? "case.openPoint" : "case.readOnly");

            for (int i = 0; i < PHOTOS_PER_STAGE; i++)
            {
                _rows[i].gameObject.SetActive(editable && Mapping && !_aiming);
                _rows[i].interactable = i < received;
                bool visible = choosing && i == slot;
                int first = 2 * i;
                _options[first].gameObject.SetActive(visible);
                _options[first + 1].gameObject.SetActive(visible);
                if (_index < 0) continue;
                int bit = 1 << i;
                bool marked = (_layers[_index] & bit) != 0;
                int answer = marked ? first + ((_choices[_index] & bit) == 0 ? 0 : 1) : -1;
                string number = (_index * PHOTOS_PER_STAGE + i + 1).ToString("00");
                _rowNumbers[i].text = number;
                _numbers[i].text = marked ? string.Format(Strings.Get("case.marked"), number) : number;
                _answers[i].text = i >= received ? Strings.Get("case.notReceived") :
                    marked ? Strings.Get(_shown + ".clue" + answer) : Strings.Get("case.unread");
                if (!visible) continue;
                for (int option = first; option <= first + 1; option++)
                {
                    _options[option].interactable = !_aiming;
                    bool chosen = answer == option;
                    _clues[option].text = Strings.Get(_shown + ".clue" + option);
                    _checks[option].SetActive(chosen);
                    _clues[option].color = chosen ? Color.white : Color.black;
                }
            }
        }

        /// <summary>지금까지 받은 사진에서 고른 특징을 한 줄에 하나씩 이어 반환한다. 고른 것이 없으면 빈 글이다.</summary>
        internal string ChosenTraits()
        {
            string traits = "";
            for (int i = 0; i < PhotoCount; i++)
            {
                int group = i / PHOTOS_PER_STAGE;
                int photo = i % PHOTOS_PER_STAGE;
                if ((_layers[group] & (1 << photo)) == 0) continue;
                int option = photo * 2 + ((_choices[group] >> photo) & 1);
                if (traits.Length > 0) traits += "\n";
                traits += Strings.Get(_reader.FileAt(group) + ".clue" + option);
            }
            return traits;
        }

        /// <summary>지도에서 누른 촬영점 번호 index에 해당하는 사진을 원래 판독 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            SetMap(false);
            _route.OpenPhoto(index / PHOTOS_PER_STAGE, index % PHOTOS_PER_STAGE);
        }

        /// <summary>수신한 사진 묶음 중 선택이 빠진 첫 묶음을 찾는다. 모두 골랐으면 음수를 반환한다.</summary>
        private int IncompleteGroup()
        {
            for (int i = 0; i < _groups && i < _reader.FileCount; i++)
                if (!Chosen(i)) return i;
            return -1;
        }

        /// <summary>세 장을 받기 전에는 다음 판으로 진행한다. 이후에는 누락 사진으로 이동하거나 지도를 열고 원을 놓은 뒤에만 파견을 허용한다.</summary>
        internal bool CanContinue()
        {
            if (_index < 0 || _reader.SiteFound || !_reader.Reading || !AllReceived) return true;
            if (!_confirm.interactable) return false;
            int missing = IncompleteGroup();
            if (missing >= 0)
            {
                if (!Chosen(_index)) missing = _index;
                int slot = 0;
                while ((_layers[missing] & (1 << slot)) != 0) slot++;
                SelectSite(missing * PHOTOS_PER_STAGE + slot);
                return false;
            }
            if (_aiming && Mapping) return _circle.Placed;
            _aiming = true;
            SetMap(true);
            return false;
        }

        /// <summary>구역 이름 block이 지도에 놓은 수색 범위 안에 있으면 참을 반환한다.</summary>
        internal bool Covers(string block) => _circle.Covers(block);

        /// <summary>놓아 둔 수색 범위를 지우고 특징 고르기로 돌아간다. 출동한 뒤 결과를 기다리는 동안에는 바뀌지 않는다.</summary>
        public void CancelSearch()
        {
            if (Locked) return;
            _aiming = false;
            _circle.Clear();
            SetMap(false);
        }

        /// <summary>등록한 촬영점과 최다 중첩 수, 수색 범위 지정 상태로 화면의 칸과 안내, 진행 단추를 갱신한다.</summary>
        internal void Refresh()
        {
            bool editing = Mapping && _index >= 0 && !_reader.SiteFound;
            _aimPanel.SetActive(editing && _aiming);
            _aimCancel.interactable = !Locked;
            // 겹친 곳은 플레이어가 선을 보고 찾는다. 답은 시신을 찾은 뒤에만 표시한다.
            _ranges.HidePeaks(!_reader.SiteFound);
            _peakLegend.SetActive(_reader.SiteFound);
            _circle.SetAiming(editing && _aiming && !Locked);
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown)) return;
            ShowChoices();
            string zone = _circle.Placed ? District : Strings.Get("case.undecided");
            string status = _reader.SiteFound ? "case.teamCounts" : "case.counts";
            _summary.text = string.Format(Strings.Get(status), _ranges.Registered, PhotoCount, _ranges.Maximum, zone, _reader.AttemptsLeft);
            _title.text = Flags.TitleOf(_shown);
            _notes.text = Mapping ? Strings.Get("case.mapGuide") : Flags.TextOf(_shown);
            _area.text = string.Format(Strings.Get("case.peaks"), _ranges.Maximum);
            if (_reader.SiteFound)
            {
                _notes.text = string.Format(Strings.Get("case.dispatched"), _reader.Site);
                _reader.RestoreAction();
            }
            else if (!_reader.Reading) _reader.RestoreAction();
            else if (!AllReceived) _reader.ShowAction("case.nextGroup");
            else if (!Mapping && _aiming) _reader.ShowAction("case.mapCompare");
            else if (!Mapping && (_layers[_index] & (1 << _route.CurrentSlot)) == 0)
            {
                _confirm.interactable = false;
                _reader.ShowAction("case.chooseTraits");
            }
            else if (IncompleteGroup() >= 0) _reader.ShowAction("case.reviewMissing");
            else if (_aiming)
            {
                _confirm.interactable = _circle.Placed;
                _notes.text = Strings.Get("case.aimGuide");
                if (_circle.Placed) _title.text = string.Format(Strings.Get("case.searchBlock"), District);
                _reader.ShowAction(_circle.Placed ? "case.sendTeam" : "case.pickArea");
            }
            else
            {
                _notes.text = Strings.Get("case.findOverlap");
                _reader.ShowAction("case.checkArea");
            }
        }
    }
}
