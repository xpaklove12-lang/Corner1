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
        [SerializeField] private GameObject _filters;
        [SerializeField] private TMP_Text[] _clues;
        [SerializeField] private GameObject[] _checks;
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

        void LateUpdate()
        {
            if (_shown == _reader.DisplayFlag) return;
            _shown = _reader.DisplayFlag;
            _index = _route.PhotoIndex(_shown);
            bool conclusion = _index < 0 && _shown != null;
            _toggle.interactable = _shown != null;
            SetMap(conclusion || (_index >= 0 && Mapping));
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
            _filters.SetActive(open && _index >= 0 && !_reader.Dispatched);
            _mode.text = Strings.Get(open ? "case.backPhotos" : "case.mapCompare");
            _route.SetPhotoTools(!open && !string.IsNullOrEmpty(_shown));
            RefreshRanges();
            Refresh();
        }

        /// <summary>선택지 option으로 사진별 특징을 바꾸고 같은 항목을 다시 누르면 해당 단서를 지운다.</summary>
        public void ToggleClue(int option)
        {
            if (_reader.Dispatched) return;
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

        /// <summary>현재 사진 세 장의 선택 비트를 단서 목록과 지도 색상에 반영한다.</summary>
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
            if (_index < 0) return;
            for (int i = 0; i < _clues.Length; i++)
            {
                _clues[i].text = Strings.Get(_shown + ".clue" + i);
                int bit = 1 << (i / 2);
                bool chosen = (_layers[_index] & bit) != 0 && (_choices[_index] & bit) == (i % 2) * bit;
                _checks[i].SetActive(chosen);
                _clues[i].color = chosen ? Color.white : Color.black;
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
            if (!Mapping)
            {
                SetMap(true);
                return false;
            }
            int missing = IncompleteGroup();
            if (missing < 0) return _ranges.Registered < _sites.Length || _ranges.Unique;
            if (missing != _index) _reader.SelectGroup(missing);
            return false;
        }

        /// <summary>지금까지 등록한 전체 촬영점과 최다 중첩 수로 판독 안내와 파견 가능 여부를 갱신한다.</summary>
        internal void Refresh()
        {
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown)) return;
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
            else if (!Mapping) _reader.ShowAction("case.mapCompare");
            else if (_layers[_index] != COMPLETE_GROUP)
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
