using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Entry = EyeMaze.EyePhotoCatalog.Entry;

namespace EyeMaze
{
    /// <summary>발견한 주요 단서를 보여 주고 경찰 자료 검색으로 끌어갈 수 있는 폴더.</summary>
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

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private EvidenceReader _reader;
        // 단서 그림이 날아오는 중이라 빈자리로 보이는 사건
        private CaseDay _arriving;

        [Header("사진 목록")]
        [Tooltip("받은 순서대로 눈마다 한 줄씩 쓴다")]
        [SerializeField] private Row[] _rows;
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("받은 사진이 없을 때의 글")]
        [SerializeField] private GameObject _empty;
        private Entry[] _all;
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
        internal IReadOnlyList<Entry> All => _all ??= EyePhotoCatalog.Collect(_calendar.DaysSoFar, true);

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

        /// <summary>목록의 번호 photo인 사진을 크게 보인다.</summary>
        internal void Enlarge(int photo)
        {
            _viewed = photo;
            _viewer.SetActive(true);
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>보이는 줄 가운데 row의 순서에 맞춰 사진 목록 _scroll을 옮긴다.</summary>
        private void ScrollTo(Row row)
        {
            Canvas.ForceUpdateCanvases();
            Row[] shown = _rows.Where(item => item.Root.activeSelf).ToArray();
            _scroll.verticalNormalizedPosition = shown.Length < 2 ? 1f : 1f - (float)System.Array.IndexOf(shown, row) / (shown.Length - 1);
        }

        /// <summary>사진 entry의 주요 단서를 획득했는지 반환한다.</summary>
        private bool IsVisible(Entry entry) => _reader.HasClue(entry.Day);

        /// <summary>이제까지 받은 눈 사진의 수를 반환한다.</summary>
        private int CountReceived()
        {
            int count = 0;
            for (int i = 0; i < All.Count; i++)
                if (IsVisible(All[i])) count++;
            return count;
        }

        /// <summary>보일 사진을 눈마다 한 줄씩 놓고, 줄의 이름과 크게 보는 사진을 현재 언어로 갱신한다.</summary>
        internal void Refresh()
        {
            _shownCount = CountReceived();
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                int[] photos = Enumerable.Range(0, All.Count).Where(photo => All[photo].Eye == i + 1 && IsVisible(All[photo])).ToArray();
                row.Root.SetActive(photos.Length > 0);
                if (photos.Length == 0) continue;
                row.Label.text = All[photos[0]].Shot.Clue.Name.GetLocalizedString();
                for (int slot = 0; slot < row.Photos.Length; slot++)
                {
                    row.Photos[slot].gameObject.SetActive(slot < photos.Length);
                    if (slot >= photos.Length) continue;
                    CaseDay.Shot shot = All[photos[slot]].Shot;
                    row.Photos[slot].ShowClue(shot, photos[slot]);
                    row.Photos[slot].Reveal(All[photos[slot]].Day != _arriving);
                }
            }
            _empty.SetActive(_shownCount == 0);
            if (_viewer.activeSelf) ShowViewed();
        }

        /// <summary>현재 번호의 단서 그림과 이름, 뜻을 크게 표시한다.</summary>
        private void ShowViewed()
        {
            Entry entry = All[_viewed];
            entry.Shot.PrintClue(_picture);
            _caption.text = entry.Shot.Clue.Name.GetLocalizedString();
            _note.text = entry.Shot.Clue.Meaning.GetLocalizedString();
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
        internal void CloseViewer() => _viewer.SetActive(false);
    }
}
