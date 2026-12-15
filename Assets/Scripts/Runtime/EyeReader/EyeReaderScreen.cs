using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 눈 아래에 늘 보이는 단서 화면과, 손잡이를 누르면 기계 뒤에서 미끄러져 나오는 명단 창.
    /// 명단을 꺼내면 시선이 그쪽으로 옮겨 간다. 전체 명단은 보이지 않고, 단서 화면의 단서를 눌러 모두 넣으면 추려진 사람만 나온다.
    /// 추려진 사람을 고르면 주인 칸에 그 이름이 옅게 보이고, 입력 버튼을 누르면 그 사람을 주인으로 적는다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EyeReaderScreen : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("창이 달린 판독기. 어떤 눈을 골랐는지 여기서 읽는다")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("조회할 탑승 명단")]
        [SerializeField] private PassengerManifest _manifest;

        [Header("창")]
        [Tooltip("탑승 명단과 주인 칸을 보이는 창")]
        [SerializeField] private EyeReaderPanel _rosterPanel;

        [Header("보이는 눈")]
        [Tooltip("단서 화면 맨 위의 이름 줄")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("모은 단서 목록")]
        [SerializeField] private TMP_Text _clues;
        [Tooltip("주인 칸의 글")]
        [SerializeField] private TMP_Text _ownerText;
        [Tooltip("고른 사람을 주인으로 적는 입력 버튼의 바탕")]
        [SerializeField] private Image _enterBack;
        [Tooltip("입력 버튼의 글")]
        [SerializeField] private TMP_Text _enterText;

        [Header("탑승 명단")]
        [Tooltip("남은 사람 수. 전체 인원에서 시작해 단서를 넣을 때마다 줄어든다")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("사람이 추려지기 전 목록 자리에 안내와 넣은 단서를 보이는 글")]
        [SerializeField] private TMP_Text _searchText;
        [Tooltip("명단의 줄. 추려진 사람이 줄보다 많으면 줄 수까지만 보인다")]
        [SerializeField] private EyeReaderRow[] _rows = new EyeReaderRow[0];
        [Tooltip("고른 사람의 자세한 정보. 고른 사람이 없으면 비운다")]
        [SerializeField] private TMP_Text _detail;

        [Header("제목 글")]
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField] private TMP_Text _ownerTitle;
        [SerializeField] private TMP_Text _rosterTitle;
        [SerializeField] private TMP_Text _nameColumn;
        [SerializeField] private TMP_Text _ageColumn;
        [SerializeField] private TMP_Text _jobColumn;
        [SerializeField] private TMP_Text _cabinColumn;
        [Tooltip("명단 창 손잡이의 글")]
        [SerializeField] private TMP_Text _rosterHandleText;

        [Header("문구")]
        [Tooltip("단서 화면의 이름 줄. {name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("주인 이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [SerializeField, SceneText] private string _cluesLabel;
        [SerializeField, SceneText] private string _ownerLabel;
        [SerializeField, SceneText] private string _enterLabel;
        [SerializeField, SceneText] private string _rosterLabel;
        [SerializeField, SceneText] private string _rosterHandleLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [SerializeField, SceneText] private string _jobLabel;
        [SerializeField, SceneText] private string _cabinLabel;
        [SerializeField, SceneText] private string _noteLabel;
        [Tooltip("남은 사람 수. {count}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [Tooltip("단서를 눌러 넣으라는 안내")]
        [SerializeField, SceneText] private string _searchHint;
        [Tooltip("단서를 모두 넣고 사람 수가 확정되기를 기다리는 동안의 글")]
        [SerializeField, SceneText] private string _searchingText;
        [Tooltip("아직 들여다보지 않은 눈의 단서 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unseenText;

        [Header("사람 수 줄어들기")]
        [Tooltip("단서 하나를 넣었을 때 사람 수가 줄어드는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _narrowSeconds = 0.7f;
        [Tooltip("마지막 단서를 넣고 사람 수가 확정되어 후보가 나오기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _searchSeconds = 1.8f;
        [Tooltip("줄어드는 동안 숫자가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _countInterval = 0.04f;
        [Tooltip("줄어드는 동안 숫자가 위아래로 튀는 정도. 0이면 튀지 않고 줄어들기만 한다")]
        [SerializeField, Range(0f, 1f)] private float _countJitter = 0.35f;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [SerializeField] private Color _selectedInk = Color.white;
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _selectedBack = new Color(1f, 1f, 1f, 0.2f);
        [Tooltip("누를 수 있는 단서를 가리켰을 때의 글자색. 밑줄도 함께 긋는다")]
        [SerializeField] private Color _clueHoverInk = Color.white;
        [Tooltip("이미 넣은 단서의 글자색")]
        [SerializeField] private Color _clueInsertedInk = new Color(0.86f, 0.89f, 0.9f, 0.35f);
        [Tooltip("누를 수 있을 때의 입력 버튼 바탕")]
        [SerializeField] private Color _enterReadyBack = new Color(1f, 1f, 1f, 0.22f);
        [Tooltip("누를 수 있는 입력 버튼을 가리켰을 때의 바탕")]
        [SerializeField] private Color _enterHoverBack = new Color(1f, 1f, 1f, 0.42f);
        [Tooltip("미로를 아직 보지 않았거나 고른 사람이 없어 누를 수 없을 때의 입력 버튼 바탕")]
        [SerializeField] private Color _enterIdleBack = new Color(1f, 1f, 1f, 0.05f);
        [Tooltip("누를 수 없을 때 입력 버튼 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _enterIdleAlpha = 0.3f;
        [Tooltip("아직 적지 않고 고르기만 한 이름의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _previewAlpha = 0.45f;

        private readonly StringBuilder _builder = new StringBuilder();
        // 단서를 모두 넣어 추려진 사람들의 명단 번호. 다 넣기 전에는 비어 있다.
        private readonly List<int> _found = new List<int>();
        // 마우스로 가리킨, 아직 넣지 않은 단서 번호
        private int _hoveredClue = NONE;
        // 사람 수가 줄어들기 시작한 값과 멈출 값
        private float _countFrom;
        private float _countTo;
        // 줄어들기가 진행된 정도. 1이면 멈춰 있다.
        private float _countTime = 1f;
        private float _countTimer;
        private float _countDuration = 1f;
        private int _person = NONE;
        private int _shownEye = NONE;
        // 마우스로 누를 수 있는 입력 버튼을 가리키고 있는지
        private bool _enterHovered;

        /// <summary>입력 버튼을 눌러 이름을 적을 수 있는지. 보이는 눈의 미로를 끝까지 보고 왔고, 명단에서 지금 주인이 아닌 사람을 골랐을 때다</summary>
        private bool CanWrite => _reader.SelectedSeen && _person != NONE && _manifest.Passengers[_person].Name != EyeReaderProgress.OwnerOf(_reader.Selected);

        /// <summary>보이는 눈의 단서를 모두 검색에 넣었는지</summary>
        private bool AllInserted => _reader.SelectedSeen && InsertedCount() == _reader.SelectedClues.Length;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            bool usable = _reader.CanOperate;
            bool roster = _rosterPanel.IsOpen;
            _rosterPanel.SetAvailable(usable);
            _reader.SetRosterView(roster);

            _enterHovered = false;
            if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                HoverClue(NONE);
                PaintRows(NONE);
            }
        }

        void LateUpdate()
        {
            TickCount(Time.deltaTime);
            // 눈을 고르거나 보고 돌아온 결과가 같은 프레임에 화면에 나오도록 판독기가 움직인 뒤에 쓴다.
            if (ShownKey() != _shownEye)
            {
                // 다른 눈에서 고른 사람이 이 눈의 주인 칸에 보이지 않게 한다.
                _person = NONE;
                _hoveredClue = NONE;
                // 다른 눈의 사람 수는 줄어드는 모습 없이 바로 보인다.
                _countTime = 1f;
                Refresh();
            }
            PaintOwner();
        }

        /// <summary>
        /// 단서와 명단 손잡이, 명단의 줄, 입력 버튼을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 넣은 단서, 고른 사람과 적은 주인, 단서와 줄, 손잡이 색을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            int hovered = NONE;
            // 넣어 둔 명단은 기계 뒤에 있으므로 누를 수 없다.
            bool rosterShown = _rosterPanel.IsOpen;
            for (int i = 0; rosterShown && i < _rows.Length && i < _found.Count; i++)
                if (Hits(_rows[i].Area, ray)) hovered = _found[i];
            HoverClue(ClueAt(frame));

            bool onRosterHandle = Hits(_rosterPanel.Handle, ray);
            _rosterPanel.PaintHandle(onRosterHandle);
            _enterHovered = rosterShown && CanWrite && Hits(_enterBack.rectTransform, ray);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (onRosterHandle) _rosterPanel.SetOpen(!rosterShown);
                else if (hovered != NONE && hovered != _person) SelectPerson(hovered);
                else if (_enterHovered) WriteOwner();
                else if (_hoveredClue != NONE) InsertClue();
            }
            PaintRows(hovered);
        }

        /// <summary>
        /// 명단에서 사람을 고른다.
        /// person(명단 번호)을 사용하며, _person과 화면 글을 바꾼다.
        /// </summary>
        private void SelectPerson(int person)
        {
            _person = person;
            GameSound.Play(SoundCue.Select);
            Refresh();
        }

        /// <summary>
        /// 마우스가 가리킨, 아직 넣지 않은 단서를 찾는다.
        /// frame(화면 안의 마우스 자리, 0~1)과 단서 글, 카메라를 사용하며, 단서 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int ClueAt(Vector2 frame)
        {
            if (!_reader.SelectedSeen) return NONE;
            int clue = TMP_TextUtilities.FindIntersectingLink(_clues, _flow.Cam.ViewportToScreenPoint(frame), _flow.Cam);
            return clue != NONE && !EyeReaderProgress.IsInserted(_reader.Selected, clue) ? clue : NONE;
        }

        /// <summary>
        /// 가리킨 단서가 바뀌면 단서 글의 색을 다시 칠한다.
        /// clue(단서 번호, 없으면 -1)를 사용하며, _hoveredClue와 단서 글을 바꾼다.
        /// </summary>
        private void HoverClue(int clue)
        {
            if (clue == _hoveredClue) return;
            _hoveredClue = clue;
            if (_reader.SelectedSeen) _clues.text = ClueList();
        }

        /// <summary>
        /// 가리킨 단서를 검색에 넣는다. 명단이 들어가 있으면 꺼내 넣은 것이 보이게 한다.
        /// _hoveredClue와 보이는 눈을 사용하며, 넣은 단서와 명단의 열림, 화면 글을 바꾸고 사람 수를 줄이기 시작한다.
        /// </summary>
        private void InsertClue()
        {
            float from = CountNow();
            EyeReaderProgress.InsertClue(_reader.Selected, _hoveredClue);
            _countFrom = from;
            _countTo = RemainingCount();
            _countTime = 0f;
            _countTimer = 0f;
            _countDuration = AllInserted ? _searchSeconds : _narrowSeconds;
            _hoveredClue = NONE;
            _rosterPanel.SetOpen(true);
            Refresh();
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 단서를 넣은 뒤 사람 수를 빠르게 바꾸며 줄이고, 다 줄면 확정된 수를 보인다. 마지막 단서였으면 그때 후보를 보인다.
        /// dt와 _countDuration, _countInterval, _countJitter를 사용하며, _countTime과 사람 수 글, 다 줄었을 때의 화면 글을 바꾼다.
        /// </summary>
        private void TickCount(float dt)
        {
            if (_countTime >= 1f) return;
            _countTime = Mathf.MoveTowards(_countTime, 1f, dt / _countDuration);
            if (_countTime >= 1f)
            {
                Refresh();
                if (AllInserted) GameSound.Play(SoundCue.RecordReturn);
                return;
            }
            _countTimer += dt;
            if (_countTimer < _countInterval) return;
            _countTimer = 0f;
            // 끝에 가까울수록 덜 튀게 해 한 값으로 모이는 것처럼 보이게 한다.
            float jitter = 1f + UnityEngine.Random.Range(-_countJitter, _countJitter) * (1f - _countTime);
            WriteCount(Mathf.Clamp(CountNow() * jitter, _countTo, _countFrom));
        }

        /// <summary>
        /// 지금 순간의 사람 수를 구한다. 큰 수도 작은 수도 고르게 줄어 보이도록 비율로 줄인다.
        /// _countFrom, _countTo, _countTime을 사용하며, 멈춰 있으면 남은 사람 수를 반환한다.
        /// </summary>
        private float CountNow() =>
            _countTime >= 1f ? RemainingCount() : _countFrom * Mathf.Pow(_countTo / _countFrom, _countTime);

        /// <summary>
        /// 지금까지 넣은 단서로 남는 사람 수를 구한다. 전체 인원에서 시작해 단서를 모두 넣으면 후보 수가 된다.
        /// 명단의 전체 인원, 눈의 후보 수, 넣은 단서 수를 사용하며, 사람 수를 반환한다.
        /// </summary>
        private float RemainingCount()
        {
            int inserted = _reader.SelectedSeen ? InsertedCount() : 0;
            if (inserted == 0) return _manifest.TotalCount;
            int last = Mathf.Max(1, _reader.SelectedCandidates.Length);
            if (AllInserted) return last;
            // 눈마다 중간 수가 똑같이 나오지 않게 조금씩 어긋나게 한다. 같은 눈에서는 늘 같은 수다.
            float offset = Mathf.Repeat((_reader.Selected * 7 + inserted * 3 + 1) * 0.618f, 1f) - 0.5f;
            float progress = (inserted + offset * 0.5f) / _reader.SelectedClues.Length;
            return Mathf.Round(_manifest.TotalCount * Mathf.Pow((float)last / _manifest.TotalCount, progress));
        }

        /// <summary>
        /// 사람 수 글을 쓴다.
        /// count를 사용하며, _count의 글을 바꾼다.
        /// </summary>
        private void WriteCount(float count) =>
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", Mathf.RoundToInt(count).ToString());

        /// <summary>
        /// 명단을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 명단부터 넣는다.
        /// 물러나기 입력을 사용하며, 명단의 열림과 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if (!_rosterPanel.IsOpen || !EyeReader.BackPressed()) return;
            _rosterPanel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 마우스 광선이 화면의 한 영역을 지나는지 본다.
        /// area와 ray를 사용하며, 지나면 true를 반환한다.
        /// </summary>
        private static bool Hits(RectTransform area, Ray ray)
        {
            Plane plane = new Plane(area.forward, area.position);
            return plane.Raycast(ray, out float distance) && area.rect.Contains(area.InverseTransformPoint(ray.GetPoint(distance)));
        }

        /// <summary>
        /// 고른 사람을 보이는 눈의 주인으로 적는다.
        /// _person과 _manifest를 사용하며, 적은 주인 이름과 화면 글을 바꾼다.
        /// </summary>
        private void WriteOwner()
        {
            _reader.WriteOwner(_manifest.Passengers[_person].Name);
            GameSound.Play(SoundCue.RecordSave);
            Refresh();
        }

        /// <summary>
        /// 화면의 모든 글을 보이는 눈과 고른 사람에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈과 단서, 넣은 단서, 명단, 적은 이름을 사용하며, 화면 글과 _shownEye, _found를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            int eye = _reader.Selected;
            _shownEye = ShownKey();
            string owner = EyeReaderProgress.OwnerOf(eye);
            string shownName = owner.Length > 0 ? Strings.Name(owner) : Strings.Scene(_unknownName);
            _nameLine.text = _reader.HasEye ? Strings.Fill(Strings.Scene(_nameLineLabel), "name", shownName) : "";
            _cluesTitle.text = _reader.HasEye ? Strings.Scene(_cluesLabel) : "";
            _ownerTitle.text = $"{NumberOf(eye)}  {Strings.Scene(_ownerLabel)}";
            _enterText.text = Strings.Scene(_enterLabel);
            _rosterHandleText.text = Strings.Scene(_rosterHandleLabel);
            _rosterTitle.text = Strings.Scene(_rosterLabel);
            _clues.text = !_reader.HasEye ? "" : _reader.SelectedSeen ? ClueList() : Strings.Scene(_unseenText);
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            bool searched = FindPeople();
            WriteSearch(searched);
            for (int i = 0; i < _rows.Length; i++)
            {
                PassengerManifest.Passenger passenger = i < _found.Count ? passengers[_found[i]] : null;
                _rows[i].Show(passenger, passenger != null ? EyesOf(passenger.Name) : "");
            }
            if (_person == NONE)
            {
                _detail.text = "";
                return;
            }
            PassengerManifest.Passenger person = passengers[_person];
            _detail.text = $"{Strings.Name(person.Name)}\n<size=80%>{Strings.Scene(_noteLabel)}  {Strings.Scene(person.Note)}</size>";
        }

        /// <summary>
        /// 단서 화면의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 눈이 들어와 있는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => !_reader.HasEye ? NONE - 1 : _reader.Selected * 2 + (_reader.SelectedSeen ? 1 : 0);

        /// <summary>
        /// 보이는 눈의 단서를 모두 넣고 사람 수도 확정됐으면 명단에서 그 눈의 후보만 추린다.
        /// 넣은 단서와 눈의 후보 이름, _manifest를 사용하며, _found를 바꾸고 추렸으면 true를 반환한다.
        /// </summary>
        private bool FindPeople()
        {
            _found.Clear();
            if (!AllInserted || _countTime < 1f) return false;
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            for (int i = 0; i < passengers.Length; i++)
                if (Array.IndexOf(_reader.SelectedCandidates, passengers[i].Name) >= 0) _found.Add(i);
            return true;
        }

        /// <summary>
        /// 보이는 눈의 단서 가운데 검색에 넣은 수를 센다.
        /// 보이는 눈과 넣은 단서를 사용하며, 넣은 수를 반환한다.
        /// </summary>
        private int InsertedCount()
        {
            int count = 0;
            for (int i = 0; i < _reader.SelectedClues.Length; i++)
                if (EyeReaderProgress.IsInserted(_reader.Selected, i)) count++;
            return count;
        }

        /// <summary>
        /// 남은 사람 수를 쓰고, 사람이 추려졌으면 열 제목을, 아니면 목록 자리에 안내와 지금까지 넣은 단서를 쓴다.
        /// searched(추려졌는지)와 넣은 단서를 사용하며, 열 제목과 _count, _searchText의 글을 바꾼다.
        /// </summary>
        private void WriteSearch(bool searched)
        {
            _nameColumn.text = searched ? Strings.Scene(_nameLabel) : "";
            _ageColumn.text = searched ? Strings.Scene(_ageLabel) : "";
            _jobColumn.text = searched ? Strings.Scene(_jobLabel) : "";
            _cabinColumn.text = searched ? Strings.Scene(_cabinLabel) : "";
            WriteCount(CountNow());
            if (searched)
            {
                _searchText.text = "";
                return;
            }
            if (!_reader.SelectedSeen)
            {
                _searchText.text = Strings.Scene(_unseenText);
                return;
            }
            string[] clues = _reader.SelectedClues;
            _builder.Clear();
            _builder.Append(Strings.Scene(AllInserted ? _searchingText : _searchHint));
            for (int i = 0; i < clues.Length; i++)
                if (EyeReaderProgress.IsInserted(_reader.Selected, i)) _builder.Append("\n· ").Append(Strings.Scene(clues[i]));
            _searchText.text = _builder.ToString();
        }

        /// <summary>
        /// 보이는 눈의 단서를 한 줄씩 이어 쓴다. 마우스로 찾을 수 있게 단서마다 링크로 묶고, 가리킨 단서는 밑줄로, 넣은 단서는 색으로 구분한다.
        /// 판독기의 단서 문구와 넣은 단서, _hoveredClue를 사용하며, 이어 쓴 글을 반환한다.
        /// </summary>
        private string ClueList()
        {
            _builder.Clear();
            string[] clues = _reader.SelectedClues;
            for (int i = 0; i < clues.Length; i++)
            {
                if (i > 0) _builder.Append('\n');
                bool inserted = EyeReaderProgress.IsInserted(_reader.Selected, i);
                bool hovered = i == _hoveredClue;
                bool tinted = inserted || hovered;
                _builder.Append("<link=\"").Append(i).Append("\">");
                if (tinted) _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(inserted ? _clueInsertedInk : _clueHoverInk)).Append('>');
                _builder.Append("· ");
                // 게임 화면은 흑백이라 색만으로는 가리킨 단서가 잘 드러나지 않는다.
                if (hovered) _builder.Append("<u>");
                _builder.Append(Strings.Scene(clues[i]));
                if (hovered) _builder.Append("</u>");
                if (tinted) _builder.Append("</color>");
                _builder.Append("</link>");
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 그 사람의 눈이라고 적은 기계눈 번호를 모두 이어 쓴다.
        /// owner와 적은 이름을 사용하며, 번호 글(없으면 빈 글)을 반환한다.
        /// </summary>
        private string EyesOf(string owner)
        {
            _builder.Clear();
            for (int i = 0; i < _reader.SocketCount; i++)
            {
                if (EyeReaderProgress.OwnerOf(i) != owner) continue;
                if (_builder.Length > 0) _builder.Append(' ');
                _builder.Append(NumberOf(i));
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 눈 번호를 두 자리 글로 바꾼다.
        /// index(0부터)를 사용하며, 번호 글을 반환한다.
        /// </summary>
        private static string NumberOf(int index) => (index + 1).ToString("00");

        /// <summary>
        /// 명단의 줄 색을 가리킨 줄과 고른 줄에 맞춰 칠한다.
        /// hovered(가리킨 사람의 명단 번호, 없으면 -1)와 _person, _found를 사용하며, 줄 색을 바꾼다.
        /// </summary>
        private void PaintRows(int hovered)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                int person = i < _found.Count ? _found[i] : NONE;
                bool selected = person != NONE && person == _person;
                _rows[i].Paint(selected ? _selectedBack : person != NONE && person == hovered ? _hoverBack : _idleBack, selected ? _selectedInk : _ink);
            }
        }

        /// <summary>
        /// 주인 칸에 적은 이름을 보인다. 명단에서 다른 사람을 골랐으면 그 이름을 옅게 먼저 보이고, 누를 수 있는지에 맞춰 입력 버튼을 칠한다.
        /// 보이는 눈, 고른 사람, _enterHovered를 사용하며, 주인 칸의 글과 진하기, 입력 버튼의 바탕색과 글의 진하기를 바꾼다.
        /// </summary>
        private void PaintOwner()
        {
            bool preview = CanWrite;
            Color back = !preview ? _enterIdleBack : _enterHovered ? _enterHoverBack : _enterReadyBack;
            if (_enterBack.color != back) _enterBack.color = back;
            float ink = preview ? 1f : _enterIdleAlpha;
            if (_enterText.alpha != ink) _enterText.alpha = ink;
            string text = Strings.Name(preview ? _manifest.Passengers[_person].Name : EyeReaderProgress.OwnerOf(_reader.Selected));
            if (_ownerText.text != text) _ownerText.text = text;
            float alpha = preview ? _previewAlpha : 1f;
            if (_ownerText.alpha != alpha) _ownerText.alpha = alpha;
        }
    }
}
