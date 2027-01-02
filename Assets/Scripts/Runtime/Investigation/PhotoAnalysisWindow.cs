using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>왼쪽 목록에서 고른 사진에서 수상한 곳을 눌러 분석하는 컴퓨터 창. 까마귀의 단서를 찾으면 주요 단서 폴더에 넣는다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class PhotoAnalysisWindow : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("현지화 문구")]
        [Tooltip("사진을 넣은 뒤의 안내")]
        [SerializeField] private LocalizedString _textPick;
        [SerializeField] private LocalizedString _textRunning;
        [Tooltip("단서가 아닌 곳을 분석한 결과")]
        [SerializeField] private LocalizedString _textNothing;
        [Tooltip("범인의 얼굴에서 상처를 찾아 몽타주를 고친 결과")]
        [SerializeField] private LocalizedString _textWound;

        [SerializeField] private LocalizedString _textSaved;
        [SerializeField] private LocalizedString _textPrevious;
        [SerializeField] private LocalizedString _textNext;
        [SerializeField] private LocalizedString _textZoom;
        [SerializeField] private LocalizedString _textList;
        [SerializeField] private LocalizedString _textEmpty;

        [Header("목록과 이동")]
        [SerializeField] private PhotoAnalysisList _list;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _zoom;
        [SerializeField] private TMP_Text _page;
        [SerializeField] private RectTransform _normalFrame;
        [SerializeField] private RectTransform _zoomFrame;
        [SerializeField] private GameObject _zoomPanel;
        [SerializeField] private TMP_Text _saved;
        [SerializeField] private TMP_Text _zoomStatus;
        [SerializeField] private RawImage _clue;

        [Header("사진")]
        [SerializeField] private EvidenceReader _reader;
        [Tooltip("넣은 사진이 보이는 자리")]
        [SerializeField] private RawImage _picture;
        [Tooltip("단서가 아닌 곳을 누른 자리를 알리는 사진")]
        [SerializeField] private NewsPhoto _photo;
        [Tooltip("단서 자리에 놓는 보이지 않는 단추")]
        [SerializeField] private Button _spot;
        [SerializeField] private TMP_Text _guide;
        [SerializeField] private TMP_Text _status;
        private EyePhotoCatalog.Entry[] _photos;
        private int _inserted = NONE;

        [Header("분석")]
        [Tooltip("분석하는 자리를 두르는 테두리")]
        [SerializeField] private RectTransform _frame;
        [Tooltip("분석하는 동안 테두리 안을 훑는 줄")]
        [SerializeField] private RectTransform _sweep;
        [Tooltip("사진 속 사람의 키를 재는 화면")]
        [SerializeField] private HeightRuler _ruler;
        [Tooltip("누른 자리를 훑는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _scanSeconds = 0.35f;
        [Tooltip("단서가 아닌 곳을 눌렀을 때 분석하는 범위. 사진의 폭과 높이가 1이다")]
        [SerializeField] private Vector2 _missSize = new Vector2(0.14f, 0.18f);
        private bool _scanning;
        private bool _measuring;
        private bool _hit;
        private float _elapsed;
        // 마지막으로 분석한 결과. 없으면 null이다.
        private LocalizedString _result;

        private EyePhotoCatalog.Entry Entry => _photos[_inserted];
        /// <summary>선택한 사진에서 얻을 단서나 상처를 이미 찾았는지</summary>
        private bool Found => _reader.HasFound(Entry);
        /// <summary>선택한 사진에서 눌러 찾을 단서나 상처가 있는지</summary>
        private bool Findable => Entry.Shot.HasWound || Entry.Shot == Entry.Day.CrowShot;
        /// <summary>선택한 사진에서 단서나 상처가 있는 범위</summary>
        private Rect Area => Entry.Shot.HasWound ? Entry.Shot.WoundArea : Entry.Shot.Clue.Area;
        /// <summary>넣은 사진을 눌러 분석할 수 있는지</summary>
        private bool Ready => _inserted != NONE && !_measuring && !Found;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>얼굴을 몽타주로 맞춰야 하는 사람이나 새로 난 상처를 누르면 그 사진의 눈을 알린다.</summary>
        internal event Action<CaseDay> MontageAsked;

        internal bool Zoomed => _zoomPanel.activeSelf;

        void Awake()
        {
            _photos = EyePhotoCatalog.Collect(_reader.DaysSoFar, false);
            _list.Bind(SelectPhoto);
            _previous.onClick.AddListener(() => Turn(-1));
            _next.onClick.AddListener(() => Turn(1));
            _zoom.onClick.AddListener(() => SetZoom(!Zoomed));
            _photo.Missed += ScanAt;
            _spot.onClick.AddListener(ScanClue);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshAll;
            RefreshAll();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshAll;
            if (Zoomed) ExitZoom();
            // 분석하는 도중에 창을 내리면 다시 눌러 분석하게 한다.
            _scanning = false;
        }

        /// <summary>현재까지 받은 사진 수를 반환해 목록 갱신 시점을 결정한다.</summary>
        private int CountReceived()
        {
            int count = 0;
            foreach (EyePhotoCatalog.Entry entry in _photos)
                if (_reader.HasReceived(entry)) count++;
            return count;
        }

        void Update()
        {
            if (!_reader.ShowingGlimpse && CountReceived() != _list.Count)
                RefreshAll();
            if (!_scanning) return;
            _elapsed += PauseClock.DeltaTime;
            float height = Mathf.PingPong(_elapsed / _scanSeconds * 2f, 1f);
            _sweep.anchorMin = new Vector2(0f, height);
            _sweep.anchorMax = new Vector2(1f, height);
            if (_elapsed >= _scanSeconds) FinishScan();
        }

        /// <summary>현재 목록의 사진 index로 바꾸고 이전 사진에서 진행하던 측정과 분석을 중단한다.</summary>
        private void SelectPhoto(int index)
        {
            if (_inserted == index) return;
            _inserted = index;
            _measuring = false;
            _scanning = false;
            _result = null;
            GameSound.Play(SoundCue.PhotoTurn);
            RefreshAll();
        }

        /// <summary>받은 사진 안에서 step만큼 넘기고 선택한 줄을 화면 안에 보인다.</summary>
        private void Turn(int step)
        {
            SelectPhoto(_list.Move(_inserted, step));
            _list.Reveal(_inserted);
        }

        /// <summary>확대를 풀고 같은 사진과 목록 위치를 유지한다.</summary>
        internal void ExitZoom() => SetZoom(false);

        /// <summary>zoom에 따라 사진과 분석 표시를 함께 옮기고 확대 단추의 글을 바꾼다.</summary>
        private void SetZoom(bool zoom)
        {
            _picture.rectTransform.SetParent(zoom ? _zoomFrame : _normalFrame, false);
            _zoomPanel.SetActive(zoom);
            _zoomStatus.gameObject.SetActive(zoom);
            RefreshZoomLabel();
        }

        /// <summary>현재 확대 여부와 언어에 맞춰 확대 단추에 복귀 방법을 표시한다.</summary>
        private void RefreshZoomLabel()
        {
            _zoom.GetComponentInChildren<TMP_Text>().text = Zoomed ? _textList.GetLocalizedString() + " Esc" : _textZoom.GetLocalizedString();
        }

        /// <summary>받은 사진, 조사 이력과 현재 언어를 목록과 이동 단추에 반영하고 선택 사진을 갱신한다.</summary>
        internal void RefreshAll()
        {
            bool first = _inserted == NONE;
            if (first)
            {
                for (int i = _photos.Length - 1; i >= 0; i--)
                {
                    if (!_reader.HasReceived(_photos[i])) continue;
                    if (_inserted != NONE && _photos[i].DayNumber != Entry.DayNumber) break;
                    _inserted = i;
                }
            }
            _list.Refresh(_photos, _reader, _inserted);
            if (first && _inserted != NONE) _list.ShowLatest();
            _previous.interactable = _next.interactable = _list.Count > 1;
            _zoom.interactable = _inserted != NONE;
            _previous.GetComponentInChildren<TMP_Text>().text = _textPrevious.GetLocalizedString();
            _next.GetComponentInChildren<TMP_Text>().text = _textNext.GetLocalizedString();
            RefreshZoomLabel();
            _page.text = _inserted == NONE ? "" : $"{Entry.Number} / {Entry.Day.PhotoTotal}";
            _saved.text = _textSaved.GetLocalizedString();
            Refresh();
        }

        /// <summary>단서가 아닌 곳을 누르면 월드 좌표 point를 가운데에 두고 분석한다.</summary>
        private void ScanAt(Vector3 point)
        {
            if (!Ready) return;
            Rect photo = _picture.rectTransform.rect;
            Vector2 center = Rect.PointToNormalized(photo, _picture.rectTransform.InverseTransformPoint(point));
            Vector2 half = _missSize * 0.5f;
            Scan(Rect.MinMaxRect(Mathf.Max(0f, center.x - half.x), Mathf.Max(0f, center.y - half.y),
                Mathf.Min(1f, center.x + half.x), Mathf.Min(1f, center.y + half.y)), false);
        }

        /// <summary>단서가 있는 곳을 누르면 그 범위를 분석한다.</summary>
        private void ScanClue()
        {
            if (Ready) Scan(Area, true);
        }

        /// <summary>사진 안의 비율로 적힌 범위 area를 훑기 시작한다. 단서가 있는 곳인지 hit을 _hit에 남긴다.</summary>
        private void Scan(Rect area, bool hit)
        {
            _hit = hit;
            _scanning = true;
            _elapsed = 0f;
            _result = null;
            Surround(_frame, area);
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>훑기를 마치면 단서를 남기거나 키를 재게 하거나 몽타주를 맞추고 고치게 하고, 아무것도 없는 곳이면 결과 글만 적는다.</summary>
        private void FinishScan()
        {
            _scanning = false;
            CaseCalendar.MarkChecked(Entry.Day, Entry.Number);
            if (!_hit)
            {
                _result = _textNothing;
                GameSound.Play(SoundCue.LookupFail);
                RefreshAll();
                return;
            }
            GameSound.Play(SoundCue.LookupDone);
            if (Entry.Shot.HasWound || Entry.Shot.Clue.Source == CaseDay.ClueSource.Montage)
            {
                RefreshAll();
                MontageAsked?.Invoke(Entry.Day);
                return;
            }
            if (Entry.Shot.Clue.Source == CaseDay.ClueSource.Height)
            {
                _measuring = true;
                _ruler.Show(Entry.Shot.Figure, false, FinishHeight);
                RefreshAll();
                return;
            }
            KeepClue();
        }

        /// <summary>키를 다 재면 _measuring을 끄고 단서로 남긴다.</summary>
        private void FinishHeight()
        {
            _measuring = false;
            KeepClue();
        }

        /// <summary>넣은 사진의 단서를 찾은 것으로 남기고, 분석한 자리에서 단서 그림이 떠오르게 알린다.</summary>
        private void KeepClue()
        {
            _reader.KeepClue(Entry.Day, _frame.TransformPoint(_frame.rect.center));
            RefreshAll();
        }

        /// <summary>넣은 사진과 분석한 정도에 맞춰 사진, 테두리, 키 재는 화면을 보이고 안내를 현재 언어로 적는다.</summary>
        private void Refresh()
        {
            bool inserted = _inserted != NONE;
            _picture.gameObject.SetActive(inserted);
            bool found = inserted && Found;
            _guide.gameObject.SetActive(!found);
            _status.gameObject.SetActive(found);
            _clue.gameObject.SetActive(found);
            _saved.gameObject.SetActive(found);
            // 상처를 찾은 사진에는 흉터를 그은 몽타주를 보인다.
            if (found) (Entry.Shot.HasWound ? _reader.MadeMontage().CrowShot : Entry.Shot).PrintClue(_clue);
            if (!inserted)
            {
                _guide.text = _textEmpty.GetLocalizedString();
                return;
            }
            CaseDay.Shot shot = Entry.Shot;
            shot.Print(_picture);
            _spot.gameObject.SetActive(Ready && Findable);
            if (Findable) Surround((RectTransform)_spot.transform, Area);
            if (found) Surround(_frame, Area);
            bool height = shot.Figure.Exists && (found || _measuring);
            _frame.gameObject.SetActive(_scanning || (found && !height));
            _sweep.gameObject.SetActive(_scanning);
            if (height && found) _ruler.Show(shot.Figure, true, null);
            else if (!height) _ruler.gameObject.SetActive(false);
            if (found)
            {
                string name = (shot.HasWound ? _textWound : shot.Clue.Name).GetLocalizedString();
                _status.text = shot.HasWound ? name : $"<color=#10397E>{name}</color>\n{shot.Clue.Meaning.GetLocalizedString()}";
                _zoomStatus.text = $"{name} · {_saved.text}";
                return;
            }
            _guide.text = _scanning ? _textRunning.GetLocalizedString()
                : _measuring ? "" : (_result ?? _textPick).GetLocalizedString();
            _zoomStatus.text = _guide.text;
        }

        /// <summary>사진 안의 비율로 적힌 범위 area에 target을 맞춘다.</summary>
        private static void Surround(RectTransform target, Rect area)
        {
            target.anchorMin = area.min;
            target.anchorMax = area.max;
        }
    }
}
