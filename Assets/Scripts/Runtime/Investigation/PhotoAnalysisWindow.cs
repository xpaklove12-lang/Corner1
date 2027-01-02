using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈 사진 폴더에서 끌어 온 사진에서 수상한 곳을 눌러 분석하는 컴퓨터 창. 까마귀의 단서를 찾으면 주요 단서 폴더에 넣는다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class PhotoAnalysisWindow : MonoBehaviour, IDropHandler
    {
        private const int NONE = -1;

        [Header("현지화 문구")]
        [Tooltip("사진을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textInsert;
        [Tooltip("사진을 넣은 뒤의 안내")]
        [SerializeField] private LocalizedString _textPick;
        [SerializeField] private LocalizedString _textRunning;
        [Tooltip("단서가 아닌 곳을 분석한 결과")]
        [SerializeField] private LocalizedString _textNothing;
        [Tooltip("범인의 얼굴에서 상처를 찾은 결과")]
        [SerializeField] private LocalizedString _textWound;

        [Header("사진")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EyePhotoWindow _folder;
        [Tooltip("넣은 사진이 보이는 자리")]
        [SerializeField] private RawImage _picture;
        [Tooltip("단서가 아닌 곳을 누른 자리를 알리는 사진")]
        [SerializeField] private NewsPhoto _photo;
        [Tooltip("단서 자리에 놓는 보이지 않는 단추")]
        [SerializeField] private Button _spot;
        [SerializeField] private TMP_Text _status;
        private int _inserted = NONE;

        [Header("분석")]
        [Tooltip("분석하는 자리를 두르는 테두리")]
        [SerializeField] private RectTransform _frame;
        [Tooltip("분석하는 동안 테두리 안을 훑는 줄")]
        [SerializeField] private RectTransform _sweep;
        [Tooltip("사진 속 사람의 키를 재는 화면")]
        [SerializeField] private HeightRuler _ruler;
        [Tooltip("누른 자리를 훑는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _scanSeconds = 1.2f;
        [Tooltip("단서가 아닌 곳을 눌렀을 때 분석하는 범위. 사진의 폭과 높이가 1이다")]
        [SerializeField] private Vector2 _missSize = new Vector2(0.14f, 0.18f);
        private bool _scanning;
        private bool _measuring;
        private bool _hit;
        private float _elapsed;
        // 마지막으로 분석한 결과. 없으면 null이다.
        private LocalizedString _result;

        private EyePhotoWindow.Entry Entry => _folder.All[_inserted];
        /// <summary>넣은 사진에서 얻을 단서를 이미 찾았는지</summary>
        private bool Found => Entry.Shot.HasWound ? CaseCalendar.WoundFound : Findable && _reader.HasClue(Entry.Day);
        /// <summary>넣은 사진에서 눌러 찾을 단서나 상처가 있는지</summary>
        private bool Findable => Entry.Shot.HasWound || Entry.Shot == Entry.Day.CrowShot;
        /// <summary>넣은 사진에서 단서나 상처가 있는 범위</summary>
        private Rect Area => Entry.Shot.HasWound ? Entry.Shot.WoundArea : Entry.Shot.Clue.Area;
        /// <summary>넣은 사진을 눌러 분석할 수 있는지</summary>
        private bool Ready => _inserted != NONE && !_scanning && !_measuring && !Found;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>얼굴을 몽타주로 맞춰야 하는 사람을 누르면 그 사진의 눈을 알린다.</summary>
        internal event Action<CaseDay> MontageAsked;

        void Awake()
        {
            _photo.Missed += ScanAt;
            _spot.onClick.AddListener(ScanClue);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            // 분석하는 도중에 창을 내리면 다시 눌러 분석하게 한다.
            _scanning = false;
        }

        void Update()
        {
            if (!_scanning) return;
            _elapsed += PauseClock.DeltaTime;
            float height = Mathf.PingPong(_elapsed / _scanSeconds * 2f, 1f);
            _sweep.anchorMin = new Vector2(0f, height);
            _sweep.anchorMax = new Vector2(1f, height);
            if (_elapsed >= _scanSeconds) FinishScan();
        }

        /// <summary>폴더에서 끌어 온 눈 사진을 포인터 data에서 찾아 넣는다. 단서 그림이나 분석 중에 놓은 사진은 받지 않는다.</summary>
        public void OnDrop(PointerEventData data)
        {
            if (_scanning || data.pointerDrag == null || !data.pointerDrag.TryGetComponent(out EyePhotoFile file) || file.Shot == null) return;
            _inserted = file.Photo;
            _measuring = false;
            _result = null;
            GameSound.Play(SoundCue.PhotoTurn);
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

        /// <summary>훑기를 마치면 단서를 남기거나 키를 재게 하거나 몽타주를 맞추게 하고, 아무것도 없는 곳이면 결과 글만 적는다.</summary>
        private void FinishScan()
        {
            _scanning = false;
            if (!_hit)
            {
                _result = _textNothing;
                GameSound.Play(SoundCue.LookupFail);
                Refresh();
                return;
            }
            GameSound.Play(SoundCue.LookupDone);
            if (Entry.Shot.HasWound)
            {
                _reader.KeepWound(_frame.TransformPoint(_frame.rect.center));
                Refresh();
                return;
            }
            if (Entry.Shot.Clue.Source == CaseDay.ClueSource.Montage)
            {
                Refresh();
                MontageAsked?.Invoke(Entry.Day);
                return;
            }
            if (Entry.Shot.Clue.Source == CaseDay.ClueSource.Height)
            {
                _measuring = true;
                _ruler.Show(Entry.Shot.Figure, false, FinishHeight);
                Refresh();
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
            Refresh();
        }

        /// <summary>넣은 사진과 분석한 정도에 맞춰 사진, 테두리, 키 재는 화면을 보이고 안내를 현재 언어로 적는다.</summary>
        internal void Refresh()
        {
            bool inserted = _inserted != NONE;
            _picture.gameObject.SetActive(inserted);
            if (!inserted)
            {
                _status.text = _textInsert.GetLocalizedString();
                return;
            }
            CaseDay.Shot shot = Entry.Shot;
            shot.Print(_picture);
            bool found = Found;
            _spot.gameObject.SetActive(Ready && Findable);
            if (Findable) Surround((RectTransform)_spot.transform, Area);
            if (found) Surround(_frame, Area);
            bool height = shot.Figure.Exists && (found || _measuring);
            _frame.gameObject.SetActive(_scanning || (found && !height));
            _sweep.gameObject.SetActive(_scanning);
            if (height && found) _ruler.Show(shot.Figure, true, null);
            else if (!height) _ruler.gameObject.SetActive(false);
            _status.text = _scanning ? _textRunning.GetLocalizedString()
                // 키를 재는 동안에는 사진 위에 안내가 나온다.
                : _measuring ? ""
                : found ? shot.HasWound ? _textWound.GetLocalizedString() : shot.Clue.Describe()
                : (_result ?? _textPick).GetLocalizedString();
        }

        /// <summary>사진 안의 비율로 적힌 범위 area에 target을 맞춘다.</summary>
        private static void Surround(RectTransform target, Rect area)
        {
            target.anchorMin = area.min;
            target.anchorMax = area.max;
        }
    }
}
