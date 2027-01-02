using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>쓸 때가 되면 저절로 열리고, 그날의 눈 사진을 칸에 넣고 작성을 시작하면, 넣은 사진을 안구 기록에 붙이고 결론을 적은 뒤 도장을 찍어 저장하는 컴퓨터 창. 눈마다 쓴 정도를 따로 보관한다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class EyeRecordWindow : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>눈 하나의 기록을 쓴 정도</summary>
        private sealed class Progress
        {
            /// <summary>칸 번호마다 넣은 사진의 번호</summary>
            internal Dictionary<int, int> Placed { get; } = new Dictionary<int, int>();
            internal bool Written { get; set; }
            internal bool Stamped { get; set; }
        }

        [Header("현지화 문구")]
        [Tooltip("사진을 넣을 때의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("다른 눈의 사진을 넣었을 때의 안내")]
        [SerializeField] private LocalizedString _textWrong;
        [Tooltip("글을 다 적었을 때의 안내")]
        [SerializeField] private LocalizedString _textReady;
        [SerializeField] private LocalizedString _textSaved;

        [Header("기록")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _received;
        [SerializeField] private TMP_Text _culprit;
        [SerializeField] private TMP_Text _owner;
        [Tooltip("글을 적는 동안부터 아래로 늘어나는 종이와 그 테두리. 위쪽 끝을 기준점으로 둔다")]
        [SerializeField] private RectTransform[] _papers;
        [Tooltip("넣은 사진이 붙을 자리를 내려고 종이를 늘리는 길이")]
        [SerializeField, Min(0f)] private float _paperExtra = 96f;
        [Tooltip("넣은 사진에 따라 글이 적히는 자리")]
        [SerializeField] private TMP_Text _report;
        [Tooltip("한 글자 적는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _typeSeconds = 0.05f;
        [Tooltip("이 글자 수마다 적는 소리를 한 번 낸다")]
        [SerializeField, Min(1)] private int _lettersPerSound = 2;
        private readonly CaseStates<Progress> _progress = new CaseStates<Progress>();
        private bool _stretched;
        // 아직 써서 저장하지 않은 눈
        private readonly List<CaseDay> _remaining = new List<CaseDay>();
        private Action _complete;
        private CaseDay _day;
        private bool _typing;
        private int _shown;
        private float _elapsed;

        [Header("눈 사진")]
        [Tooltip("사진을 넣는 칸")]
        [SerializeField] private RectTransform[] _slots;
        [Tooltip("글을 적기 시작하면 넣은 사진이 앞에서부터 붙는 자리. 사진을 넣는 칸의 수만큼 둔다")]
        [SerializeField] private RectTransform[] _attached;
        [Tooltip("하루에 받는 눈 사진 수만큼 둔다")]
        [SerializeField] private RecordPhoto[] _photos;
        [Tooltip("사진을 넣은 뒤 누르는 단추")]
        [SerializeField] private Button _write;
        [SerializeField] private Color _wrongColor = new Color32(168, 24, 24, 255);
        // 오늘 받은 사진과 그 사진이 나온 눈, 그 눈에서의 순서
        private readonly List<(CaseDay day, CaseDay.Shot shot, int order)> _shots = new List<(CaseDay, CaseDay.Shot, int)>();
        private Color _statusColor;
        private bool _wrong;

        [Header("저장")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("글을 다 적은 뒤에 나오는 단추")]
        [SerializeField] private Button _save;
        [Tooltip("글을 다 적은 뒤 저장하기 전에 나오는, 사진을 다시 고르는 단추")]
        [SerializeField] private Button _rewrite;
        [SerializeField] private RectTransform _stamp;
        [SerializeField] private Graphic _stampFrame;
        [SerializeField] private TMP_Text _stampLabel;
        [Tooltip("도장이 찍히기 직전의 크기 배율")]
        [SerializeField, Min(1f)] private float _stampScale = 1.7f;
        [SerializeField, Min(0.01f)] private float _stampSeconds = 0.14f;
        [Tooltip("도장을 찍은 뒤 다음으로 넘어가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.5f;
        private bool _stamping;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>써야 할 기록이 남아 있는지</summary>
        internal bool Filling => _remaining.Count > 0;
        internal CaseDay Case => _day;
        private EyeRecord Record => _day.EyeRecord;
        private Progress Now => _progress.Of(_day);
        /// <summary>사진을 넣고 뺄 수 있는지</summary>
        private bool Choosing => _remaining.Contains(_day) && !Now.Written;

        void Awake()
        {
            _statusColor = _status.color;
            foreach (RecordPhoto photo in _photos)
            {
                photo.Clicked += Toggle;
                photo.Dropped += Drop;
            }
            _write.onClick.AddListener(Write);
            _save.onClick.AddListener(Save);
            _rewrite.onClick.AddListener(Rewrite);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (_typing) TickLetters();
            else if (_stamping) TickStamp();
        }

        /// <summary>눈 days의 사진을 내놓고, 기록을 모두 써서 저장하면 complete를 한 번 실행하게 한다.</summary>
        internal void Begin(IEnumerable<CaseDay> days, Action complete)
        {
            _remaining.AddRange(days);
            foreach (CaseDay day in _remaining)
            {
                CaseDay.Shot[] shots = day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal).ToArray();
                for (int i = 0; i < shots.Length; i++) _shots.Add((day, shots[i], i));
            }
            _complete = complete;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>눈 day의 기록을 표시한다. 도장을 찍거나 글자를 적는 동안에는 보던 기록을 유지한다.</summary>
        internal void Show(CaseDay day)
        {
            if (_stamping || _typing || _day == day) return;
            _day = day;
            _wrong = false;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>누른 사진 photo가 칸에 있으면 빼고, 없으면 앞의 빈 칸에 넣는다. 빈 칸이 없으면 그대로 둔다.</summary>
        private void Toggle(RecordPhoto photo)
        {
            int index = Array.IndexOf(_photos, photo);
            Put(index, SlotOf(index) != NONE ? NONE : Array.FindIndex(_slots, slot => slot.gameObject.activeSelf && !Now.Placed.ContainsKey(Array.IndexOf(_slots, slot))));
        }

        /// <summary>끌던 사진 photo를 놓은 자리의 칸에 넣는다. 칸 밖에 놓으면 처음 자리로 돌려놓는다.</summary>
        private void Drop(RecordPhoto photo) =>
            Put(Array.IndexOf(_photos, photo), Array.FindIndex(_slots, slot => slot.gameObject.activeSelf && photo.IsOver(slot)));

        /// <summary>사진 index를 칸 slot으로 옮기고 그 칸에 있던 사진은 뺀다. slot이 NONE이면 빼기만 한다. 다른 눈의 사진이면 넣지 않고 알린다.</summary>
        private void Put(int index, int slot)
        {
            int before = SlotOf(index);
            _wrong = slot != NONE && _shots[index].day != _day;
            if (_wrong) GameSound.Play(SoundCue.LookupFail);
            else if (slot != before)
            {
                Now.Placed.Remove(before);
                if (slot != NONE) Now.Placed[slot] = index;
                GameSound.Play(SoundCue.PhotoTurn);
            }
            Refresh();
        }

        /// <summary>사진 index가 들어간 칸의 번호를 반환한다. 들어간 칸이 없으면 NONE을 반환한다.</summary>
        private int SlotOf(int index)
        {
            foreach (KeyValuePair<int, int> placed in Now.Placed)
                if (placed.Value == index) return placed.Key;
            return NONE;
        }

        /// <summary>넣은 사진을 확정하고 그 내용을 적기 시작한다.</summary>
        private void Write()
        {
            Now.Written = true;
            _typing = true;
            _wrong = false;
            _shown = 0;
            _elapsed = 0f;
            Refresh();
        }

        /// <summary>저장하지 않은 글을 지우고 넣었던 사진을 칸에 그대로 둔 채 다시 고를 수 있게 한다.</summary>
        private void Rewrite()
        {
            Now.Written = false;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>글을 시간에 맞춰 한 글자씩 보이고, 다 적으면 저장할 수 있게 한다.</summary>
        private void TickLetters()
        {
            _elapsed += Time.unscaledDeltaTime;
            int length = _report.text.Length;
            int letters = Mathf.Min(Mathf.FloorToInt(_elapsed / _typeSeconds), length);
            if (letters == _shown) return;
            if (letters / _lettersPerSound != _shown / _lettersPerSound) GameSound.Play(SoundCue.SurveyWrite);
            _shown = letters;
            _report.maxVisibleCharacters = _shown;
            if (_shown < length) return;
            _typing = false;
            Refresh();
        }

        /// <summary>보고 있는 눈의 기록을 쓴 정도에 맞춰 현재 언어로 표시하고, 할 수 있는 단추만 켠다.</summary>
        private void Refresh()
        {
            _heading.text = Record.Heading.GetLocalizedString();
            _received.text = Record.Received.GetLocalizedString();
            _culprit.text = Record.Culprit.GetLocalizedString();
            _owner.text = Record.Owner.IsEmpty ? _day.Identity.OwnerName : Record.Owner.GetLocalizedString();
            _report.text = Now.Written ? Record.ReportOf(Now.Placed.Values.Select(index => _shots[index].order)).GetLocalizedString() : "";
            _report.maxVisibleCharacters = _typing ? _shown : int.MaxValue;
            StretchPapers(Now.Written);
            RefreshPhotos();
            RefreshStatus();
            _write.gameObject.SetActive(Choosing);
            _write.interactable = Now.Placed.Count > 0;
            bool ready = _remaining.Contains(_day) && Now.Written && !_typing && !_stamping && !Now.Stamped;
            _save.gameObject.SetActive(ready);
            _rewrite.gameObject.SetActive(ready);
            _stamp.gameObject.SetActive(_stamping || Now.Stamped);
            _stampLabel.text = Record.Stamp.GetLocalizedString();
            _stampLabel.color = _stampFrame.color = Record.StampColor;
        }

        /// <summary>written이면 종이를 늘리고 다시 작성 단추 자리를 안내에서 비운다. 사진 선택으로 돌아가면 두 크기를 복원한다.</summary>
        private void StretchPapers(bool written)
        {
            if (_stretched == written) return;
            _stretched = written;
            foreach (RectTransform paper in _papers) paper.sizeDelta += new Vector2(0f, written ? _paperExtra : -_paperExtra);
            float buttonSpacing = ((RectTransform)_write.transform).anchoredPosition.x
                - ((RectTransform)_rewrite.transform).anchoredPosition.x;
            _status.rectTransform.sizeDelta += new Vector2(written ? -buttonSpacing : buttonSpacing, 0f);
        }

        /// <summary>사진을 넣는 동안에는 이 눈의 사진 수만큼 칸을 켜고 오늘 받은 사진을 넣은 칸이나 처음 자리에 놓는다. 글을 적기 시작하면 넣은 사진만 칸 차례대로 기록에 붙이고 움직이지 못하게 한다.</summary>
        private void RefreshPhotos()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i].gameObject.SetActive(Choosing && i < _day.PhotoTotal);
            for (int i = 0; i < _photos.Length; i++)
            {
                int slot = SlotOf(i);
                bool shown = i < _shots.Count && (Choosing || Now.Written && slot != NONE);
                _photos[i].gameObject.SetActive(shown);
                if (!shown) continue;
                _photos[i].Show(_shots[i].shot);
                _photos[i].Movable = Choosing;
                _photos[i].Place(slot == NONE ? null : Choosing ? _slots[slot] : _attached[Now.Placed.Keys.Count(other => other < slot)]);
            }
        }

        /// <summary>쓴 정도와 방금 넣은 사진에 맞는 안내를 적는다. 글이 적히는 동안에는 비운다.</summary>
        private void RefreshStatus()
        {
            LocalizedString text = _stamping || Now.Stamped ? _textSaved
                : _wrong ? _textWrong
                : Now.Written ? _textReady : _textGuide;
            _status.text = _typing ? "" : text.GetLocalizedString();
            _status.color = _wrong ? _wrongColor : _statusColor;
        }

        /// <summary>다 적은 기록을 저장하고 도장을 찍기 시작한다.</summary>
        private void Save()
        {
            if (_stamping) return;
            _stamping = true;
            _elapsed = 0f;
            _stamp.localScale = Vector3.one * _stampScale;
            GameSound.Play(SoundCue.IdentityPress);
            Refresh();
        }

        /// <summary>도장을 제 크기까지 줄여 잠시 보인 뒤 저장한 것으로 남기고 다음으로 넘어간다.</summary>
        private void TickStamp()
        {
            _elapsed += Time.unscaledDeltaTime;
            _stamp.localScale = Vector3.one * Mathf.Lerp(_stampScale, 1f, _elapsed / _stampSeconds);
            if (_elapsed < _stampSeconds + _holdSeconds) return;
            _stamping = false;
            Now.Stamped = true;
            Leave();
        }

        /// <summary>저장한 눈을 _remaining에서 빼고, 남은 눈의 기록을 열거나 모두 끝났음을 알린다.</summary>
        private void Leave()
        {
            _remaining.Remove(_day);
            if (Filling)
            {
                _desktop.OpenRecord(_remaining[0]);
                return;
            }
            Refresh();
            _complete();
        }
    }
}
