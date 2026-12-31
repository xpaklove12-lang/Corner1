using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>1일차부터 받은 눈 사진을 눈마다 나누어 모두 보이는 컴퓨터 폴더. 누르면 크게 보고, 끌면 경찰 자료 검색 창에 넣을 수 있다.</summary>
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

        [Header("사진 목록")]
        [Tooltip("받은 순서대로 눈마다 한 줄씩 쓴다")]
        [SerializeField] private Row[] _rows;
        [Tooltip("받은 사진이 없을 때의 글")]
        [SerializeField] private GameObject _empty;
        private Entry[] _all;
        private int _shownCount = -1;

        [Header("크게 보기")]
        [SerializeField] private GameObject _viewer;
        [SerializeField] private RawImage _picture;
        [SerializeField] private TMP_Text _caption;
        [Tooltip("사진 속 사람의 키를 쟀으면 그 결과를 적는 글")]
        [SerializeField] private TMP_Text _note;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _back;
        private int _viewed;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>오늘까지 맡은 눈의 모든 사진. 아직 받지 않은 사진도 들어 있다</summary>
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

        /// <summary>목록의 번호 photo인 사진을 크게 보인다.</summary>
        internal void Enlarge(int photo)
        {
            _viewed = photo;
            _viewer.SetActive(true);
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>오늘까지의 사건에서 눈마다 사진을 받는 순서대로 모아 반환한다.</summary>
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
                        entries.Add(new Entry(day, shot, ++number, eye));
                }
            return entries.ToArray();
        }

        /// <summary>사건 day가 오늘 맡은 사건인지 반환한다.</summary>
        private bool IsToday(CaseDay day) => day == _calendar.Today || _calendar.Today.Others.Contains(day);

        /// <summary>사진 entry를 받았는지 반환한다. 지난 날의 사진은 모두 받은 것으로 본다.</summary>
        private bool IsReceived(Entry entry)
        {
            return !IsToday(entry.Day) || entry.Number <= _reader.PhotosOf(entry.Day);
        }

        /// <summary>이제까지 받은 눈 사진의 수를 반환한다.</summary>
        private int CountReceived() => All.Count(IsReceived);

        /// <summary>받은 사진을 눈마다 한 줄씩 놓고, 줄의 이름과 크게 보는 사진을 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            _shownCount = CountReceived();
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                int[] photos = Enumerable.Range(0, All.Count).Where(photo => All[photo].Eye == i + 1 && IsReceived(All[photo])).ToArray();
                row.Root.SetActive(photos.Length > 0);
                row.Label.text = string.Format(_textEye.GetLocalizedString(), i + 1);
                for (int slot = 0; slot < row.Photos.Length; slot++)
                {
                    row.Photos[slot].gameObject.SetActive(slot < photos.Length);
                    if (slot < photos.Length) row.Photos[slot].Show(All[photos[slot]].Shot, photos[slot]);
                }
            }
            _empty.SetActive(_shownCount == 0);
            if (_viewer.activeSelf) ShowViewed();
        }

        /// <summary>_viewed 번호의 사진을 크게 보이고 눈의 이름과 그 눈에서의 순서, 잰 키를 적는다. 지난 날의 키는 모두 잰 것으로 본다.</summary>
        private void ShowViewed()
        {
            Entry entry = All[_viewed];
            _picture.texture = PicturePrinter.Of(entry.Shot.Photo);
            _picture.color = new Color(entry.Shot.Center.x, entry.Shot.Center.y, 1f / entry.Shot.Zoom, 1f);
            _caption.text = $"{string.Format(_textEye.GetLocalizedString(), entry.Eye)}   {entry.Number} / {entry.Day.PhotoTotal}";
            CaseDay.Figure figure = entry.Shot.Figure;
            _note.text = figure.Exists && (!IsToday(entry.Day) || _reader.HasMeasured(entry.Day)) ? figure.Result.GetLocalizedString() : "";
        }

        /// <summary>크게 보는 사진을 받은 사진 안에서 step만큼 넘기고, 끝을 넘으면 반대쪽 끝으로 잇는다.</summary>
        private void Turn(int step)
        {
            do _viewed = (_viewed + step + All.Count) % All.Count;
            while (!IsReceived(All[_viewed]));
            GameSound.Play(SoundCue.PhotoTurn);
            ShowViewed();
        }

        /// <summary>크게 보던 사진을 닫고 사진 목록으로 돌아간다.</summary>
        private void CloseViewer() => _viewer.SetActive(false);
    }
}
