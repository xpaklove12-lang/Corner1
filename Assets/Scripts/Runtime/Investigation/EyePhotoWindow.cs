using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>1일차부터 받은 눈 사진을 눈마다 나누어 모두 보이는 컴퓨터 폴더. 누르면 크게 보고, 끌면 경찰 자료 검색 창에 넣을 수 있다. 까마귀 폴더로 쓰면 눈 사진 대신 거기서 얻은 단서 그림을 모은다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class EyePhotoWindow : MonoBehaviour
    {
        /// <summary>눈 하나의 이름과 사진을 놓는 줄</summary>
        [System.Serializable]
        private sealed class Row
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private EyePhotoFile[] _photos;

            internal GameObject Root => _root;
            internal TMP_Text Label => _label;
            internal EyePhotoFile[] Photos => _photos;
        }

        /// <summary>눈 사진 한 장과 그 사진이 나온 눈</summary>
        internal readonly struct Entry
        {
            /// <summary>사진이 나온 사건</summary>
            internal CaseDay Day { get; }
            internal CaseDay.Shot Shot { get; }
            /// <summary>그 눈에서 1부터 센 사진의 순서</summary>
            internal int Number { get; }
            /// <summary>그 눈이 몇 번째로 받은 눈인지</summary>
            internal int Eye { get; }

            /// <summary>사건 day의 eye번째 눈에서 나온 number번째 사진 shot을 담는다.</summary>
            internal Entry(CaseDay day, CaseDay.Shot shot, int number, int eye)
            {
                Day = day;
                Shot = shot;
                Number = number;
                Eye = eye;
            }
        }

        [Header("현지화 문구")]
        [Tooltip("줄의 이름. {0}에 몇 번째 눈인지가 들어간다")]
        [SerializeField] private LocalizedString _textEye;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private EvidenceReader _reader;
        [Tooltip("켜면 까마귀가 찍힌 사진에서 얻은 단서 그림만 모은다")]
        [SerializeField] private bool _crowOnly;
        // 단서 그림이 날아오는 중이라 빈자리로 보이는 사건
        private CaseDay _arriving;

        [Header("사진 목록")]
        [Tooltip("받은 순서대로 눈마다 한 줄씩 쓴다")]
        [SerializeField] private Row[] _rows;
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("받은 사진이 없을 때의 글")]
        [SerializeField] private GameObject _empty;
        private Entry[] _all;
        // 지난 날의 사진을 숨기고 오늘 맡은 눈의 사진만 보이는지
        private bool _todayOnly;
        private int _shownCount = -1;

        [Header("크게 보기")]
        [SerializeField] private GameObject _viewer;
        [SerializeField] private RawImage _picture;
        [SerializeField] private TMP_Text _caption;
        [Tooltip("사진 속 사람의 키를 쟀으면 그 결과를, 단서 그림이면 그 뜻을 적는 글")]
        [SerializeField] private TMP_Text _note;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _back;
        private int _viewed;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>폴더에 들어온 사진이 있는지</summary>
        internal bool HasPhotos => CountReceived() > 0;
        /// <summary>이 폴더에 모으는 사진 가운데 아직 들어오지 않은 것이 있는지</summary>
        internal bool Incomplete => CountReceived() < All.Count;
        /// <summary>사진 한 장을 크게 보고 있는지</summary>
        internal bool Viewing => _viewer.activeSelf;
        /// <summary>오늘까지 맡은 눈에서 이 폴더에 모으는 모든 사진. 아직 받지 않은 사진도 들어 있다</summary>
        internal IReadOnlyList<Entry> All => _all ??= Collect();

        void Awake()
        {
            foreach (Row row in _rows)
                foreach (EyePhotoFile photo in row.Photos) photo.Clicked += file => Enlarge(file.Photo);
            _previous.onClick.AddListener(() => Turn(-1));
            _next.onClick.AddListener(() => Turn(1));
            _back.onClick.AddListener(CloseViewer);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            // 새 사진이 수사 사진 창에서 다 드러난 뒤에 폴더에도 보인다.
            if (!_reader.ShowingGlimpse && _shownCount != CountReceived()) Refresh();
        }

        /// <summary>사건 day에서 얻은 단서가 날아와 들어갈 빈자리와 그 위에 적힌 단서 이름을 보이게 펼쳐 반환한다. 폴더가 열려 있을 때 쓴다.</summary>
        internal (RectTransform slot, TMP_Text name) Keep(CaseDay day)
        {
            _arriving = day;
            CloseViewer();
            Refresh();
            Row row = _rows[All.First(entry => entry.Day == day).Eye - 1];
            ScrollTo(row);
            return ((RectTransform)row.Photos[0].transform, row.Label);
        }

        /// <summary>날아온 단서 그림을 빈자리에 보인다.</summary>
        internal void Land()
        {
            _arriving = null;
            Refresh();
        }

        /// <summary>todayOnly가 참이면 오늘 맡은 눈의 사진만 보이고, 거짓이면 이제까지 받은 사진을 모두 보인다. 크게 보던 사진이 숨으면 목록으로 돌아간다.</summary>
        internal void LimitToToday(bool todayOnly)
        {
            if (_todayOnly == todayOnly) return;
            _todayOnly = todayOnly;
            if (!IsVisible(All[_viewed])) CloseViewer();
            if (!isActiveAndEnabled) return;
            Refresh();
            ShowLatest();
        }

        /// <summary>목록의 번호 photo인 사진을 크게 보인다.</summary>
        internal void Enlarge(int photo)
        {
            _viewed = photo;
            _viewer.SetActive(true);
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>오늘 받은 눈의 사진이 보이게 사진 목록 _scroll을 맨 아래로 내린다.</summary>
        internal void ShowLatest()
        {
            // 방금 켠 줄까지 높이에 들어가도록 배치를 먼저 끝낸다.
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 0f;
        }

        /// <summary>보이는 줄 가운데 row의 순서에 맞춰 사진 목록 _scroll을 옮긴다.</summary>
        private void ScrollTo(Row row)
        {
            Canvas.ForceUpdateCanvases();
            Row[] shown = _rows.Where(item => item.Root.activeSelf).ToArray();
            _scroll.verticalNormalizedPosition = shown.Length < 2 ? 1f : 1f - (float)System.Array.IndexOf(shown, row) / (shown.Length - 1);
        }

        /// <summary>오늘까지의 사건에서 눈마다 사진을 받는 순서대로 모아 반환한다. _crowOnly가 켜져 있으면 까마귀가 찍힌 사진만 담는다.</summary>
        private Entry[] Collect()
        {
            List<Entry> entries = new List<Entry>();
            int eye = 0;
            foreach (CaseDay first in _calendar.DaysSoFar)
                foreach (CaseDay day in first.Others.Prepend(first))
                {
                    eye++;
                    int number = 0;
                    foreach (CaseDay.Shot shot in day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal))
                    {
                        number++;
                        if (!_crowOnly || shot.ShowsCrow) entries.Add(new Entry(day, shot, number, eye));
                    }
                }
            return entries.ToArray();
        }

        /// <summary>사건 day가 오늘 맡은 사건인지 반환한다.</summary>
        private bool IsToday(CaseDay day) => !_calendar.IsPast(day);

        /// <summary>사진 entry를 받았는지 반환한다. 지난 날의 사진은 모두 받은 것으로 보고, 단서 그림은 찾은 것만 받은 것으로 본다.</summary>
        private bool IsReceived(Entry entry)
        {
            if (_crowOnly) return _reader.HasClue(entry.Day);
            return !IsToday(entry.Day) || entry.Number <= _reader.PhotosOf(entry.Day);
        }

        /// <summary>받은 사진 entry를 지금 폴더에 보일지 반환한다. _todayOnly가 켜져 있으면 오늘 맡은 눈의 사진만 보인다.</summary>
        private bool IsVisible(Entry entry) => IsReceived(entry) && (!_todayOnly || IsToday(entry.Day));

        /// <summary>이제까지 받은 눈 사진의 수를 반환한다.</summary>
        private int CountReceived() => All.Count(IsReceived);

        /// <summary>보일 사진을 눈마다 한 줄씩 놓고, 줄의 이름과 크게 보는 사진을 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            _shownCount = CountReceived();
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                int[] photos = Enumerable.Range(0, All.Count).Where(photo => All[photo].Eye == i + 1 && IsVisible(All[photo])).ToArray();
                row.Root.SetActive(photos.Length > 0);
                if (photos.Length == 0) continue;
                row.Label.text = _crowOnly ? All[photos[0]].Shot.Clue.Name.GetLocalizedString() : string.Format(_textEye.GetLocalizedString(), i + 1);
                for (int slot = 0; slot < row.Photos.Length; slot++)
                {
                    row.Photos[slot].gameObject.SetActive(slot < photos.Length);
                    if (slot >= photos.Length) continue;
                    CaseDay.Shot shot = All[photos[slot]].Shot;
                    if (_crowOnly) row.Photos[slot].Show(shot.Clue, photos[slot]);
                    else row.Photos[slot].Show(shot, photos[slot]);
                    row.Photos[slot].Reveal(All[photos[slot]].Day != _arriving);
                }
            }
            _empty.SetActive(_shownCount == 0);
            if (_viewer.activeSelf) ShowViewed();
        }

        /// <summary>_viewed 번호의 사진을 크게 보이고 눈의 이름과 그 눈에서의 순서, 잰 키를 적는다. 단서 그림이면 단서의 이름과 뜻을 적는다.</summary>
        private void ShowViewed()
        {
            Entry entry = All[_viewed];
            if (_crowOnly)
            {
                entry.Shot.Clue.Print(_picture);
                _caption.text = entry.Shot.Clue.Name.GetLocalizedString();
                _note.text = entry.Shot.Clue.Meaning.GetLocalizedString();
                return;
            }
            entry.Shot.Print(_picture);
            _caption.text = $"{string.Format(_textEye.GetLocalizedString(), entry.Eye)}   {entry.Number} / {entry.Day.PhotoTotal}";
            CaseDay.Figure figure = entry.Shot.Figure;
            _note.text = figure.Exists && _reader.HasClue(entry.Day) ? figure.Result.GetLocalizedString() : "";
        }

        /// <summary>크게 보는 사진을 폴더에 보이는 사진 안에서 step만큼 넘기고, 끝을 넘으면 반대쪽 끝으로 잇는다.</summary>
        private void Turn(int step)
        {
            do _viewed = (_viewed + step + All.Count) % All.Count;
            while (!IsVisible(All[_viewed]));
            GameSound.Play(SoundCue.PhotoTurn);
            ShowViewed();
        }

        /// <summary>크게 보던 사진을 닫고 사진 목록으로 돌아간다.</summary>
        private void CloseViewer() => _viewer.SetActive(false);
    }
}
