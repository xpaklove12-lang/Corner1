using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 터미널의 명단 쪽. 왼쪽에는 판독기의 눈에서 읽은 단서가 나오고, 오른쪽에서는 알아낸 값을 골라 실종자 명단을 검색한다.
    /// 검색 버튼을 누르면 고른 값이 빛 가루가 되어 명단으로 날아가고, 명단이 슬롯처럼 바뀌다가 맞는 사람만 한 줄씩 멈춘다. 고른 값이 적으면 사람이 너무 많아 명단이 나오지 않는다.
    /// 추려진 사람을 누르면 자세한 정보가 나오고 아래 이름 칸에 그 이름이 적힌다.
    /// </summary>
    public class RosterPage : TerminalPage
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("이름을 찾을 눈이 든 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("조회할 실종자 명단")]
        [SerializeField] private PassengerManifest _manifest;
        [Tooltip("눈 번호를 읽을 기계눈 기록부")]
        [SerializeField] private EyeLedger _ledger;
        [Tooltip("고른 사람의 이름을 적는 칸")]
        [SerializeField] private TerminalNameBar _nameBar;

        [Header("눈에서 읽은 것")]
        [SerializeField] private TMP_Text _readingsTitle;
        [Tooltip("눈에서 읽은 단서를 한 줄씩 적는 글")]
        [SerializeField] private TMP_Text _readings;

        [Header("실종자 명단")]
        [SerializeField] private TMP_Text _rosterTitle;
        [Tooltip("명단 맨 위의 카테고리 칸들")]
        [SerializeField] private EyeReaderPicker _picker;
        [Tooltip("남은 사람 수. 검색하는 동안 빠르게 바뀌다가 결과로 멈춘다")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("검색하는 동안 찾는 중이라고 알리는 글")]
        [SerializeField] private TMP_Text _searchText;
        [Tooltip("검색 버튼의 바탕. 눈이 없거나 지금 고른 값으로 이미 검색했으면 흐리다")]
        [SerializeField] private Image _searchBack;
        [SerializeField] private TMP_Text _searchButtonText;
        [Tooltip("카테고리 칸에서 나와 명단으로 날아가는 빛 가루")]
        [SerializeField] private LightDustGraphic _dust;
        [Tooltip("빛 가루가 닿을 때 번쩍이는 명단 바탕. 가루는 이 그림의 가운데로 모인다")]
        [SerializeField] private Image _flash;
        [SerializeField] private TMP_Text _nameColumn;
        [SerializeField] private TMP_Text _ageColumn;
        [SerializeField] private TMP_Text _jobColumn;
        [Tooltip("명단의 줄. 맞는 사람이 줄보다 많으면 보이지 않고 값을 더 고르게 한다")]
        [SerializeField] private EyeReaderRow[] _rows = new EyeReaderRow[0];
        [Tooltip("검색이 끝났는데 남은 사람이 없거나 너무 많을 때 빈 명단에 나오는 글")]
        [SerializeField] private TMP_Text _noResult;
        [Tooltip("누른 사람의 자세한 정보. 누른 사람이 없으면 비운다")]
        [SerializeField] private TMP_Text _detail;

        [Header("문구")]
        [Tooltip("왼쪽 단서의 제목. {number}가 눈 번호로 바뀐다")]
        [SerializeField, SceneText] private string _readingsLabel;
        [Tooltip("판독기의 눈을 아직 들여다보지 않았을 때의 글")]
        [SerializeField, SceneText] private string _notReadText;
        [Tooltip("판독기에 눈이 없을 때의 글")]
        [SerializeField, SceneText] private string _noEyeText;
        [Tooltip("시신을 먼저 찾아야 하는 눈에서, 아직 시신을 조사하지 않았을 때의 글")]
        [SerializeField, SceneText] private string _needsBodyText;
        [Tooltip("시신을 먼저 찾아야 하는 눈에서, 시신을 조사한 뒤 어디를 볼지 알리는 글")]
        [SerializeField, SceneText] private string _bodyFoundText;
        [SerializeField, SceneText] private string _rosterLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [SerializeField, SceneText] private string _jobLabel;
        [SerializeField, SceneText] private string _noteLabel;
        [Tooltip("남은 사람 수. {count}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _searchLabel;
        [Tooltip("검색하는 동안 보이는 글")]
        [SerializeField, SceneText] private string _searchingText;
        [Tooltip("검색이 끝났는데 명단에 남은 사람이 없을 때의 글")]
        [SerializeField, SceneText] private string _noResultText;
        [Tooltip("검색이 끝났는데 남은 사람이 너무 많을 때의 글")]
        [SerializeField, SceneText] private string _tooManyText;

        [Header("검색")]
        [Tooltip("이만큼은 골라야 명단이 나온다. 더 적게 고르면 맞는 사람이 너무 많은 것으로 본다")]
        [SerializeField, Min(1)] private int _minPicks = 3;
        [Tooltip("고른 값이 빛나기 시작해 가루로 부서지기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _glowSeconds = 0.2f;
        [Tooltip("가루가 닿았을 때 명단이 번쩍이는 세기")]
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.35f;
        [Tooltip("번쩍임이 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flashSeconds = 0.3f;
        [Tooltip("검색하는 동안 사람 수가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _countInterval = 0.04f;
        [Tooltip("줄이 쉴 새 없이 바뀌다가 한 줄씩 결과로 멈추는 연출")]
        [SerializeField] private EyeReaderSlots _slots = new EyeReaderSlots();

        [Header("색")]
        [SerializeField] private Color _ink = Color.white;
        [Tooltip("항목 이름과 안내 글의 색")]
        [SerializeField] private Color _hintInk = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("판독기에서 온 단서 앞에 붙는 네모의 색")]
        [SerializeField] private Color _signalInk = new Color(0.72f, 0.855f, 0.925f);
        [Tooltip("고른 줄의 글자색")]
        [SerializeField] private Color _selectedInk = Color.black;
        [SerializeField] private Color _idleBack = Color.clear;
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color _selectedBack = Color.white;
        [Tooltip("누를 수 있을 때의 검색 버튼 바탕")]
        [SerializeField] private Color _searchReadyBack = Color.white;
        [Tooltip("누를 수 있는 검색 버튼을 가리켰을 때의 바탕")]
        [SerializeField] private Color _searchHoverBack = new Color(0.72f, 0.72f, 0.72f);
        [SerializeField] private Color _searchReadyInk = Color.black;
        [Tooltip("누를 수 없을 때의 검색 버튼 바탕")]
        [SerializeField] private Color _searchIdleBack = new Color(0.12f, 0.12f, 0.12f);
        [SerializeField] private Color _searchIdleInk = new Color(0.4f, 0.4f, 0.4f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 검색이 끝나 추려진 사람들의 명단 번호. 끝나기 전에는 비어 있다.
        private readonly List<int> _found = new List<int>();
        // 보이는 눈에서 카테고리마다 고른 값 번호와, 값을 고른 카테고리 번호들
        private int[] _picks = new int[0];
        private readonly List<int> _used = new List<int>();
        // 고른 값에 맞는 명단의 사람 수
        private int _matches;
        // 카테고리 칸을 가리킬 수 있을 때의 마우스 광선
        private Ray? _pickRay;
        private bool _shown;
        private bool _searching;
        // 고른 값들이 빛나기 시작한 뒤의 시간, 가루로 부서졌는지, 가루가 명단에 다 닿았는지
        private float _travelTime;
        private bool _burst;
        private bool _landed;
        private float _countTimer;
        // 자세한 정보를 펼친 사람의 명단 번호. 없으면 -1이다.
        private int _person = NONE;
        private int _shownEye = NONE;
        private bool _searchHovered;

        /// <summary>판독기의 눈에서 새로 읽은 것이 와 아직 이 쪽에서 보지 않았는지. 시신을 먼저 찾는 눈에서 읽은 것은 장소의 단서라 지도로 간다</summary>
        public override bool HasNews => HasReadings && !_reader.SelectedBodyFirst && !_reader.SelectedApproved && !EyeReaderProgress.AreReadingsSeen(_reader.Selected);

        /// <summary>아직 이름을 찾아야 하는, 보고 온 눈이 판독기에 있는지</summary>
        public bool HasOpenEye => HasReadings && !_reader.SelectedApproved;

        /// <summary>판독기에 든 눈을 들여다보고 와 읽은 것이 있는지</summary>
        private bool HasReadings => _reader.HasEye && _reader.SelectedSeen;

        /// <summary>카테고리 값을 고를 수 있는지. 아직 주인을 맞히지 않은 눈에서, 검색하는 중이 아닐 때다</summary>
        private bool CanPick => _nameBar.CanWrite && !_searching;

        /// <summary>검색 버튼을 누를 수 있는지. 지금 고른 값으로 아직 검색하지 않았을 때다. 값을 하나도 고르지 않아도 누를 수 있다</summary>
        private bool CanSearch => CanPick && !EyeReaderProgress.IsSearched(_reader.Selected);

        /// <summary>고른 값이 적거나 맞는 사람이 줄보다 많아 명단에서 고를 수 없는지</summary>
        private bool IsTooMany => _used.Count < _minPicks || _matches > _rows.Length;

        /// <summary>보이는 눈의 검색이 끝나 사람이 추려졌는지</summary>
        private bool IsNarrowed => _reader.HasEye && !_searching && EyeReaderProgress.IsSearched(_reader.Selected);

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            _dust.enabled = false;
            PaintFlash(0f);
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            _searchHovered = false;
            _pickRay = null;
            if (AcceptsInput && !ModalInput.Blocks(Modal.Encounter)) ReadMouse();
            else if (_shown) PaintRows(NONE);
        }

        void LateUpdate()
        {
            if (!_shown) return;
            if (ShownKey() != _shownEye)
            {
                _person = NONE;
                _picker.Close();
                EndSearch();
                Refresh();
            }
            TickSearch(Time.deltaTime);
            // 펼친 목록과 글이 겹쳐 보이지 않게 잠시 숨긴다.
            _noResult.enabled = !_picker.IsOpen;
            _picker.Paint(_picks, !_reader.HasEye, _pickRay, _searching && !_burst);
            _searchBack.color = !CanSearch ? _searchIdleBack : _searchHovered ? _searchHoverBack : _searchReadyBack;
            _searchButtonText.color = CanSearch ? _searchReadyInk : _searchIdleInk;
        }

        /// <summary>
        /// 명단 쪽을 보이거나 숨긴다. 보이면 눈에서 읽은 것을 본 것으로 기억하고, 숨기면 펼친 목록과 검색 연출을 끝낸다.
        /// on을 사용하며, 쪽이 보이는지와 _shown, 읽은 것을 봤다는 기억, 화면 글을 바꾼다.
        /// </summary>
        public override void SetShown(bool on)
        {
            base.SetShown(on);
            _shown = on;
            if (!on)
            {
                _picker.Close();
                EndSearch();
                return;
            }
            if (HasReadings) EyeReaderProgress.MarkReadingsSeen(_reader.Selected);
            Refresh();
        }

        /// <summary>
        /// 카테고리의 값 목록이 펼쳐져 있으면 닫는다.
        /// 입력값은 없으며, 목록을 닫았으면 true를 반환한다.
        /// </summary>
        public override bool TryBack()
        {
            if (!_picker.IsOpen) return false;
            _picker.Close();
            return true;
        }

        /// <summary>
        /// 카테고리 칸, 명단의 줄, 검색 버튼을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 터미널을 그리는 카메라를 사용하며, 고른 카테고리 값, 검색 시작, 고른 사람, 줄 색을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Ray ray = _count.canvas.worldCamera.ScreenPointToRay(mouse.position.ReadValue());
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            if (CanPick) _pickRay = ray;
            // 값 목록이 펼쳐져 있으면 뒤에 가려진 것을 누르지 않게 목록만 읽는다.
            bool listOpen = _picker.IsOpen;
            if (pressed && _pickRay.HasValue && _picker.Press(ray, out int category, out int option)) PickValue(category, option);
            if (listOpen)
            {
                PaintRows(NONE);
                return;
            }
            int hovered = NONE;
            for (int i = 0; i < _rows.Length && i < _found.Count; i++)
                if (EyeReaderScreen.Hits(_rows[i].Area, ray)) hovered = _found[i];
            _searchHovered = CanSearch && EyeReaderScreen.Hits(_searchBack.rectTransform, ray);
            if (pressed && hovered != NONE) SelectPerson(hovered);
            else if (pressed && _searchHovered) BeginSearch();
            PaintRows(hovered);
        }

        /// <summary>
        /// 보이는 눈의 카테고리 값을 바꾼다. 앞의 검색 결과는 지우고 다시 검색하게 한다.
        /// category(카테고리 번호)와 option(값 번호, 비우면 -1)을 사용하며, 기억한 값과 검색 여부, _person, 화면 글을 바꾼다.
        /// </summary>
        private void PickValue(int category, int option)
        {
            GameSound.Play(SoundCue.Select);
            if (_picks[category] == option) return;
            _picks[category] = option;
            EyeReaderProgress.ClearSearched(_reader.Selected);
            _person = NONE;
            _nameBar.Clear();
            Refresh();
        }

        /// <summary>
        /// 명단의 사람을 골라 자세한 정보를 펼치고 이름 칸에 적는다. 이미 고른 사람이면 푼다.
        /// person(명단 번호)과 이름 칸을 사용하며, _person, 적은 이름, 화면 글을 바꾼다.
        /// </summary>
        private void SelectPerson(int person)
        {
            if (!_nameBar.CanWrite) return;
            string chosen = _manifest.Passengers[person].Name;
            _nameBar.Write(chosen);
            _person = _nameBar.Name == chosen ? person : NONE;
            Refresh();
        }

        /// <summary>
        /// 고른 값으로 검색을 시작한다. 도중에 쪽을 바꾸거나 물러나도 결과가 남도록 검색했다고 먼저 기억한다.
        /// 보이는 눈과 고른 값을 사용하며, 검색한 눈 기억을 바꾸고 연출을 시작한다. 고른 값이 없으면 바로 결과를 보인다.
        /// </summary>
        private void BeginSearch()
        {
            EyeReaderProgress.MarkSearched(_reader.Selected);
            if (_used.Count == 0)
            {
                // 명단으로 보낼 값이 없으니 연출 없이 값을 더 고르라고 알린다.
                Refresh();
                GameSound.Play(SoundCue.OrbWrong);
                return;
            }
            _searching = true;
            _travelTime = 0f;
            _burst = false;
            _landed = false;
            _countTimer = 0f;
            Refresh();
            _slots.Begin(_manifest, _rows, MatchingPeople());
        }

        /// <summary>
        /// 검색 연출을 끝낸 상태로 둔다.
        /// 입력값은 없으며, _searching과 빛 가루가 보이는지를 바꾼다.
        /// </summary>
        private void EndSearch()
        {
            _searching = false;
            _dust.enabled = false;
        }

        /// <summary>
        /// 고른 값의 칸들을 한꺼번에 빛나게 했다가 빛 가루를 내어 명단으로 날린다. 다 닿으면 명단을 번쩍인다.
        /// dt와 _glowSeconds, 값을 고른 칸들의 자리, 명단 바탕의 자리를 사용하며, _travelTime, _burst, _landed, 빛 가루, 번쩍임을 바꾼다.
        /// </summary>
        private void TickTravel(float dt)
        {
            _travelTime += dt;
            if (_travelTime < _glowSeconds) return;
            if (!_burst)
            {
                List<Rect> areas = new List<Rect>();
                foreach (int category in _used) areas.Add(_picker.AreaOf(category, _dust.rectTransform));
                _dust.Begin(areas);
                _burst = true;
            }
            float t = _travelTime - _glowSeconds;
            RectTransform list = _flash.rectTransform;
            _dust.Place(t, _dust.rectTransform.InverseTransformPoint(list.TransformPoint(list.rect.center)));
            if (t < _dust.Duration) return;
            _landed = true;
            _dust.enabled = false;
            PaintFlash(_flashAlpha);
        }

        /// <summary>
        /// 명단 바탕의 번쩍임을 그 세기로 칠한다.
        /// alpha를 사용하며, _flash의 투명도를 바꾼다.
        /// </summary>
        private void PaintFlash(float alpha)
        {
            Color color = _flash.color;
            color.a = alpha;
            _flash.color = color;
        }

        /// <summary>
        /// 검색을 한 프레임 진행한다. 고른 값의 가루가 날아가는 동안 명단의 줄과 사람 수를 쉴 새 없이 바꾸고, 줄이 다 멈추면 결과를 보인다.
        /// dt와 _slots, 검색 설정을 사용하며, _searching, 사람 수, 명단의 줄과 번쩍임을 바꾼다.
        /// </summary>
        private void TickSearch(float dt)
        {
            if (_flash.color.a > 0f) PaintFlash(Mathf.MoveTowards(_flash.color.a, 0f, _flashAlpha * dt / _flashSeconds));
            if (!_searching) return;
            if (!_landed) TickTravel(dt);
            if (_slots.Tick(dt))
            {
                EndSearch();
                Refresh();
                PaintRows(NONE);
                GameSound.Play(_found.Count > 0 ? SoundCue.RecordReturn : SoundCue.OrbWrong);
                return;
            }
            if (_slots.IsStopped)
            {
                WriteCount(ResultCount());
                return;
            }
            _countTimer += dt;
            if (_countTimer < _countInterval) return;
            _countTimer = 0f;
            WriteCount(Random.Range(1, _manifest.TotalCount + 1));
        }

        /// <summary>
        /// 고른 값으로 검색한 결과의 사람 수를 구한다. 남은 사람이 줄에 다 들어가면 줄과 같은 수를, 아니면 명단에 적지 않은 사람까지 값마다 고르게 퍼져 있다고 보고 줄인 수를 쓴다.
        /// 고른 값과 명단의 전체 인원, 카테고리의 값 수, _matches를 사용하며, 사람 수를 반환한다.
        /// </summary>
        private float ResultCount()
        {
            if (!IsTooMany) return _matches;
            float count = _manifest.TotalCount;
            foreach (int category in _used) count /= _manifest.Categories[category].Options.Length;
            // 너무 많다고 알릴 때는 줄에 다 담기는 수로 보이지 않게 한다.
            return Mathf.Max(Mathf.Max(_rows.Length + 1, _matches), Mathf.Round(count));
        }

        /// <summary>
        /// 사람 수 글을 쓴다.
        /// count를 사용하며, _count의 글을 바꾼다.
        /// </summary>
        private void WriteCount(float count) =>
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", Mathf.RoundToInt(count).ToString());

        /// <summary>
        /// 이 쪽의 모든 글을 보이는 눈과 고른 사람에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 눈과 단서, 검색 상태, 명단, _person을 사용하며, 화면 글과 _shownEye, _found를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            _shownEye = ShownKey();
            ReadPicks();
            _picker.Show(_picks);
            WriteReadings();
            _rosterTitle.text = Strings.Scene(_rosterLabel);
            _found.Clear();
            if (IsNarrowed) _found.AddRange(MatchingPeople());
            // 터미널을 닫았다 열어 적은 이름이 지워졌으면 펼친 사람도 접는다.
            if (_person != NONE && _manifest.Passengers[_person].Name != _nameBar.Name) _person = NONE;
            WriteSearch(IsNarrowed);
            // 검색하는 동안의 줄은 _slots가 바꾼다.
            for (int i = 0; !_searching && i < _rows.Length; i++)
            {
                PassengerManifest.Passenger passenger = i < _found.Count ? _manifest.Passengers[_found[i]] : null;
                _rows[i].Show(passenger, passenger != null ? EyesOf(passenger.Name) : "");
            }
            _detail.text = _person != NONE ? DetailOf(_manifest.Passengers[_person]) : "";
        }

        /// <summary>
        /// 왼쪽에 눈 번호와 그 눈에서 읽은 단서를 쓴다. 아직 들여다보지 않았거나 눈이 없으면 그렇다고 쓴다. 시신을 먼저 찾는 눈이면 제목과 단서 대신 신원의 단서를 어디서 얻는지 쓴다.
        /// 판독기의 눈과 단서, 시신을 조사했는지를 사용하며, _readingsTitle과 _readings의 글을 바꾼다.
        /// </summary>
        private void WriteReadings()
        {
            _readingsTitle.text = _reader.HasEye ? Strings.Fill(Strings.Scene(_readingsLabel), "number", NumberOf(_reader.Selected)) : "";
            if (!HasReadings)
            {
                _readings.text = Hint(Strings.Scene(_reader.HasEye ? _notReadText : _noEyeText));
                return;
            }
            if (_reader.SelectedBodyFirst)
            {
                _readingsTitle.text = "";
                _readings.text = Hint(Strings.Scene(_reader.SelectedNeedsBody ? _needsBodyText : _bodyFoundText));
                return;
            }
            _builder.Clear();
            string mark = ColorUtility.ToHtmlStringRGB(_signalInk);
            foreach (string clue in _reader.SelectedClues)
                _builder.Append("<color=#").Append(mark).Append(">■</color> <indent=8%>").Append(Strings.Scene(clue)).Append("</indent>\n");
            _readings.text = _builder.ToString();
        }

        /// <summary>
        /// 사람의 자세한 정보를 만든다. 이름, 나이, 직업, 주 사용 손, 신고인, 비고 순이다.
        /// passenger와 명단의 카테고리 이름을 사용하며, 꾸민 글을 반환한다.
        /// </summary>
        private string DetailOf(PassengerManifest.Passenger passenger)
        {
            _builder.Clear();
            _builder.Append("<size=150%>").Append(Strings.Name(passenger.Name)).Append("</size>\n");
            AppendRow(Strings.Scene(_ageLabel), passenger.Age.ToString());
            AppendRow(Strings.Scene(_jobLabel), Strings.Scene(passenger.Job));
            AppendOption(PassengerManifest.CategoryKind.Hand, (int)passenger.Hand);
            AppendOption(PassengerManifest.CategoryKind.Reporter, (int)passenger.Reporter);
            _builder.Append('\n').Append(Hint(Strings.Scene(_noteLabel))).Append('\n').Append(Strings.Scene(passenger.Note));
            return _builder.ToString();
        }

        /// <summary>
        /// 자세한 정보에 카테고리 한 줄을 덧붙인다.
        /// kind(카테고리)와 option(값 번호)을 사용하며, _builder를 바꾼다.
        /// </summary>
        private void AppendOption(PassengerManifest.CategoryKind kind, int option)
        {
            PassengerManifest.Category category = _manifest.Categories[(int)kind];
            AppendRow(Strings.Scene(category.Label), Strings.Scene(category.Options[option]));
        }

        /// <summary>
        /// 자세한 정보에 항목 한 줄을 덧붙인다.
        /// label과 value를 사용하며, _builder를 바꾼다.
        /// </summary>
        private void AppendRow(string label, string value) => _builder.Append(Hint(label)).Append("  ").Append(value).Append('\n');

        /// <summary>
        /// 글을 항목 이름 색으로 감싼다.
        /// text와 _hintInk를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private string Hint(string text) => $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{text}</color>";

        /// <summary>
        /// 보이는 눈에서 고른 값과 그 값에 맞는 사람 수를 읽는다.
        /// 보이는 눈과 명단을 사용하며, _picks, _used, _matches를 바꾼다.
        /// </summary>
        private void ReadPicks()
        {
            _picks = EyeReaderProgress.PicksOf(_reader.Selected, _manifest.Categories.Length);
            _used.Clear();
            for (int i = 0; i < _picks.Length; i++)
                if (_picks[i] != NONE) _used.Add(i);
            _matches = 0;
            foreach (PassengerManifest.Passenger passenger in _manifest.Passengers)
                if (_manifest.Matches(passenger, _picks)) _matches++;
        }

        /// <summary>
        /// 이 쪽의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 주인을 맞혔는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => !_reader.HasEye ? NONE - 1 : _reader.Selected * 4 + (_reader.SelectedSeen ? 1 : 0) + (_reader.SelectedApproved ? 2 : 0);

        /// <summary>
        /// 고른 값에 맞는 사람을 이름순으로 찾는다.
        /// _picks와 명단을 사용하며, 명단 번호의 목록을 반환한다. 맞는 사람이 너무 많으면 빈 목록이다.
        /// </summary>
        private List<int> MatchingPeople()
        {
            List<int> people = new List<int>();
            if (IsTooMany) return people;
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            for (int i = 0; i < passengers.Length; i++)
                if (_manifest.Matches(passengers[i], _picks)) people.Add(i);
            people.Sort((a, b) => string.Compare(Strings.Name(passengers[a].Name), Strings.Name(passengers[b].Name), System.StringComparison.CurrentCulture));
            return people;
        }

        /// <summary>
        /// 남은 사람 수를 쓰고, 검색 상태에 맞춰 열 제목과 찾는 중 글을 보인다. 보일 사람이 없으면 명단 자리에 알린다.
        /// searched(추려졌는지)와 _searching을 사용하며, 열 제목과 _count, _searchText, _noResult, 검색 버튼의 글을 바꾼다.
        /// </summary>
        private void WriteSearch(bool searched)
        {
            bool listed = _found.Count > 0 || _searching;
            _nameColumn.text = listed ? Strings.Scene(_nameLabel) : "";
            _ageColumn.text = listed ? Strings.Scene(_ageLabel) : "";
            _jobColumn.text = listed ? Strings.Scene(_jobLabel) : "";
            WriteCount(searched ? ResultCount() : _manifest.TotalCount);
            _noResult.text = !searched || listed ? "" : Strings.Scene(IsTooMany ? _tooManyText : _noResultText);
            _searchButtonText.text = Strings.Scene(_searchLabel);
            _searchText.text = _searching ? Strings.Scene(_searchingText) : "";
        }

        /// <summary>
        /// 그 사람의 눈이라고 맞힌 기계눈 번호를 모두 이어 쓴다.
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
        /// 판독기의 눈 자리를 기록부에 적힌 두 자리 눈 번호로 바꾼다.
        /// index(판독기 안의 눈 번호)와 기록부를 사용하며, 번호 글을 반환한다.
        /// </summary>
        private string NumberOf(int index) => (_ledger.IndexOf(_reader.SocketAt(index).LedgerId) + 1).ToString("00");

        /// <summary>
        /// 명단의 줄 색을 가리킨 줄과 고른 줄에 맞춰 칠한다. 검색하는 동안의 색은 _slots가 정한다.
        /// hovered(가리킨 사람의 명단 번호, 없으면 -1)와 _person, _found를 사용하며, 줄 색을 바꾼다.
        /// </summary>
        private void PaintRows(int hovered)
        {
            if (_searching) return;
            for (int i = 0; i < _rows.Length; i++)
            {
                int person = i < _found.Count ? _found[i] : NONE;
                bool selected = person != NONE && person == _person;
                _rows[i].Paint(selected ? _selectedBack : person != NONE && person == hovered ? _hoverBack : _idleBack, selected ? _selectedInk : _ink);
            }
        }
    }
}
