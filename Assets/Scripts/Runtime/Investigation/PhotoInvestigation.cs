using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진별 범위를 겹쳐 보고 직접 선택한 장소를 판독 자료와 대조한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        private const int PHOTOS_PER_STAGE = 3;
        private const int COMPLETE_GROUP = (1 << PHOTOS_PER_STAGE) - 1;

        [Header("지도 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [SerializeField] private GameObject _workspace;
        [SerializeField] private PhotoRanges _ranges;
        [SerializeField] private GameObject _preview;
        [SerializeField] private TMP_Text _mapHint;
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

        internal string District => _ranges.Block;
        internal bool Mapping => _workspace.activeSelf;

        void Awake()
        {
            _layers = new int[_observations.Length];
            _choices = new int[_observations.Length];
            _toggle.interactable = false;
        }

        /// <summary>기록 flag와 처음 표시한 사진을 기준으로 판독 문항과 지도 보기 상태를 맞춘다.</summary>
        internal void ShowGroup(string flag)
        {
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            _toggle.interactable = _shown != null;
            SetMap(_shown != null && (_index < 0 || Mapping));
        }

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
            if (_reader.Dispatched || Mapping || _index < 0 || option / 2 != _route.CurrentSlot) return;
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
            bool editable = _index >= 0 && !_reader.Dispatched;
            int slot = _route.CurrentSlot;
            bool choosing = editable && !Mapping;
            _guide.gameObject.SetActive(!choosing);
            _mapHint.text = Strings.Get(Mapping ? "case.reviewList" : "case.expandHint");
            _question.text = choosing
                ? string.Format(Strings.Get("case.photoQuestion"), _index * PHOTOS_PER_STAGE + slot + 1,
                    Strings.Get(_shown + ".question" + slot))
                : Strings.Get(Mapping ? "case.mapTitle" : "case.photos");
            if (!choosing)
                _guide.text = Strings.Get(Mapping ? "case.openPoint" : "case.readOnly");

            for (int i = 0; i < PHOTOS_PER_STAGE; i++)
            {
                _rows[i].gameObject.SetActive(editable && Mapping);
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
                _answers[i].text = marked ? Strings.Get(_shown + ".clue" + answer) : Strings.Get("case.unread");
                if (!visible) continue;
                for (int option = first; option <= first + 1; option++)
                {
                    bool chosen = answer == option;
                    _clues[option].text = Strings.Get(_shown + ".clue" + option);
                    _checks[option].SetActive(chosen);
                    _clues[option].color = chosen ? Color.white : Color.black;
                }
            }
        }

        /// <summary>지도에서 누른 촬영점 번호 index에 해당하는 사진을 원래 판독 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            SetMap(false);
            _route.OpenPhoto(index / PHOTOS_PER_STAGE, index % PHOTOS_PER_STAGE);
        }

        /// <summary>수신한 사진 묶음 중 선택이 빠진 첫 판을 찾는다. 모두 판독했으면 음수를 반환한다.</summary>
        private int IncompleteGroup()
        {
            for (int i = 0; i < _layers.Length && i < _reader.FileCount; i++)
                if (_layers[i] != COMPLETE_GROUP) return i;
            return -1;
        }

        /// <summary>등록을 빠뜨린 묶음이 있으면 그 판으로 돌아가고 다음 판이나 파견으로 진행해도 되는지 반환한다.</summary>
        internal bool CanContinue()
        {
            if (_index < 0 || _reader.Dispatched || !_reader.Reading) return true;
            if (!_confirm.interactable) return false;
            int missing = IncompleteGroup();
            if (missing >= 0)
            {
                if (_layers[_index] != COMPLETE_GROUP) missing = _index;
                int slot = 0;
                while ((_layers[missing] & (1 << slot)) != 0) slot++;
                SelectSite(missing * PHOTOS_PER_STAGE + slot);
                return false;
            }
            return _ranges.Registered < _sites.Length || _ranges.Unique;
        }

        /// <summary>지금까지 등록한 전체 촬영점과 최다 중첩 수로 판독 안내와 파견 가능 여부를 갱신한다.</summary>
        internal void Refresh()
        {
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown)) return;
            ShowChoices();
            bool final = _ranges.Registered == _sites.Length;
            string zone = _ranges.Unique ? District : Strings.Get("case.undecided");
            string status = _reader.Dispatched ? "case.teamCounts" : "case.counts";
            _summary.text = string.Format(Strings.Get(status), _ranges.Registered, _sites.Length, _ranges.Maximum, zone);
            _title.text = Flags.TitleOf(_shown);
            _notes.text = Mapping ? Strings.Get("case.mapGuide") : Flags.TextOf(_shown);
            _area.text = string.Format(Strings.Get("case.peaks"), _ranges.Maximum);
            if (_reader.Dispatched)
            {
                _notes.text = string.Format(Strings.Get("case.dispatched"), District, _ranges.Maximum);
                _reader.RestoreAction();
            }
            else if (!_reader.Reading) _reader.RestoreAction();
            else if (!Mapping && (_layers[_index] & (1 << _route.CurrentSlot)) == 0)
            {
                _confirm.interactable = false;
                _reader.ShowAction("case.chooseTraits");
            }
            else if (IncompleteGroup() >= 0) _reader.ShowAction("case.reviewMissing");
            else if (!final) _reader.ShowAction("case.nextGroup");
            else if (!_ranges.Unique)
            {
                _confirm.interactable = false;
                _notes.text = Strings.Get("case.tied");
                _reader.ShowAction("case.recheck");
            }
            else
            {
                _title.text = string.Format(Strings.Get("case.suspectBlock"), District);
                _notes.text = string.Format(Strings.Get("case.matchArea"), _ranges.Maximum, District);
                _reader.ShowAction("case.checkArea");
            }
        }
    }
}
