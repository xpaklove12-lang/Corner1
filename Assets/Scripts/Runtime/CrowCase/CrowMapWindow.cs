using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 왼쪽에서 손잡이를 누르면 미끄러져 나오는 지도 프로그램 창. 눈 주인의 이름을 맞혀 죽기 전 기억이 열리면 다음 장소의 단서가 지도 아래 목록에 나오고,
    /// 단서를 고르면 지도에 범위가 그려진다. 범위가 겹치는 장소를 찍고 수사관을 보낼 수 있고, 잠시 뒤 보고가 온다.
    /// 틀린 곳을 정해 둔 횟수만큼 찍으면 징계 통지 뒤 게임오버 창이 뜬다. 물러나기 입력을 판독기보다 먼저 읽도록 판독기보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CrowMapWindow : MonoBehaviour
    {
        private const int NONE = -1;
        private const string DISPATCH_LINK = "go";

        // 지도에 장소 번호를 찍는 3x5 숫자. 숫자마다 다섯 줄을 위에서부터 세 비트(왼쪽이 높은 비트)로 적는다.
        private static readonly int[][] DigitRows =
        {
            new[] { 7, 5, 5, 5, 7 }, new[] { 2, 6, 2, 2, 7 }, new[] { 7, 1, 7, 4, 7 }, new[] { 7, 1, 7, 1, 7 }, new[] { 5, 5, 7, 1, 1 },
            new[] { 7, 4, 7, 1, 7 }, new[] { 7, 4, 7, 5, 7 }, new[] { 7, 1, 2, 2, 2 }, new[] { 7, 5, 7, 5, 7 }, new[] { 7, 5, 7, 1, 7 },
        };

        private enum Step { Idle, Travelling, Solved, Dismissed, Over }

        [Header("연결")]
        [Tooltip("창이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("이 창을 꺼내고 넣는 판독기 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [Tooltip("같은 판독기의 다른 창들. 이 창을 꺼내면 들어가고, 그중 하나를 꺼내면 이 창이 들어간다")]
        [SerializeField] private EyeReaderPanel[] _sidePanels = new EyeReaderPanel[0];
        [Tooltip("징계 뒤 뜨는 게임오버 창")]
        [SerializeField] private GameOverWindow _gameOver;
        [Tooltip("장소를 맞혔을 때 화면을 덮고 재생하는 시신을 찾은 장면")]
        [SerializeField] private FoundCutscene _foundCutscene;
        [Tooltip("틀린 장소에 수사관을 보냈을 때 화면을 덮고 재생하는 헛걸음 장면. 어느 장소에나 같다")]
        [SerializeField] private FoundCutscene _emptyCutscene;

        [Header("글")]
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("장소와 파견을 적는 목록. 줄마다 링크를 단다")]
        [SerializeField] private TMP_Text _list;
        [Tooltip("지도 아래에 다음 장소의 단서를 적는 목록. 줄마다 링크를 단다")]
        [SerializeField] private TMP_Text _clueList;
        [Tooltip("수사관의 보고와 남은 기회를 적는 칸")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("가리킨 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("고른 장소 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _selectedMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("사건")]
        [Tooltip("이 지도에서 푸는 까마귀 사건")]
        [SerializeField] private CrowCase _case;
        [Tooltip("이만큼 틀리면 징계를 받는다")]
        [SerializeField, Min(1)] private int _maxMistakes = 3;
        [Tooltip("수사관을 보낸 뒤 보고가 올 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _travelSeconds = 2.5f;
        [Tooltip("징계 통지를 읽은 뒤 게임오버 창이 뜰 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _noticeSeconds = 3f;
        [Tooltip("단서가 새로 나왔을 때 나는 소리")]
        [SerializeField] private SoundCue _cluesSound = SoundCue.PanelOpen;

        [Header("문구")]
        [SerializeField, SceneText] private string _handleLabel;
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("단서 목록 위에 붙는 이름")]
        [SerializeField, SceneText] private string _cluesLabel;
        [Tooltip("장소 목록 위에 붙는 이름")]
        [SerializeField, SceneText] private string _placesLabel;
        [Tooltip("장소를 고른 뒤 누르는 파견 줄")]
        [SerializeField, SceneText] private string _dispatchLabel;
        [Tooltip("눈 주인의 이름을 맞히기 전에 파견 줄 자리에 나오는 글")]
        [SerializeField, SceneText] private string _needNameLabel;
        [Tooltip("아직 단서가 없을 때 나오는 글")]
        [SerializeField, SceneText] private string _waitingLabel;
        [Tooltip("장소를 고르라는 글")]
        [SerializeField, SceneText] private string _pickLabel;
        [Tooltip("수사관이 가는 동안 나오는 글")]
        [SerializeField, SceneText] private string _travelLabel;
        [Tooltip("남은 기회. {0} 자리에 남은 횟수가 들어간다")]
        [SerializeField, SceneText] private string _chancesLabel;
        [Tooltip("징계 통지")]
        [SerializeField, SceneText(2)] private string _dismissLabel;

        [Header("지도 그림")]
        [Tooltip("지도 그림 칸")]
        [SerializeField] private RawImage _map;
        [Tooltip("지도 그림의 한 변 화소 수")]
        [SerializeField, Min(16)] private int _mapPixels = 120;
        [SerializeField] private Color _groundColor = new Color(0.05f, 0.06f, 0.07f);
        [SerializeField] private Color _streetColor = new Color(0.16f, 0.18f, 0.2f);
        [SerializeField] private Color _riverColor = new Color(0.1f, 0.14f, 0.2f);
        [Tooltip("고른 단서의 범위")]
        [SerializeField] private Color _rangeColor = new Color(0.35f, 0.4f, 0.42f);
        [Tooltip("고른 단서의 범위가 모두 겹치는 곳")]
        [SerializeField] private Color _overlapColor = new Color(0.86f, 0.89f, 0.9f);
        [SerializeField] private Color _placeColor = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("고른 장소의 표시")]
        [SerializeField] private Color _pinColor = new Color(0.9f, 0.25f, 0.2f);
        [Tooltip("수사관이 다녀와 아무것도 없던 장소의 표시")]
        [SerializeField] private Color _checkedColor = new Color(0.4f, 0.4f, 0.4f);
        [Tooltip("단서 범위의 출처(종탑, 철길, 공장) 표시")]
        [SerializeField] private Color _landmarkColor = new Color(0.55f, 0.58f, 0.6f);

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("항목 이름의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("밝은 바탕을 깐 고른 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 오른쪽과 왼쪽의 다른 창마다 지난 프레임에 나와 있었는지
        private bool[] _sideWasOpen = new bool[0];
        private bool _wasOpen;
        private Texture2D _texture;
        private Color32[] _pixels;
        private bool[] _shownClues = new bool[0];
        private bool[] _checked = new bool[0];
        // 가리킨 링크의 번호(그 목록에 나온 순서)와 그 링크가 있는 목록
        private int _hovered = NONE;
        private TMP_Text _hoveredText;
        private int _selectedPlace = NONE;
        private string _report;
        private Step _step;
        private float _timer;
        private bool _dirty = true;
        // 지난 프레임에 단서가 나와 있었는지와 수사관을 보낼 수 있었는지. 바뀌면 바로 다시 쓰려고 기억한다.
        private bool _hadClues;
        private bool _couldDispatch;

        /// <summary>다음 장소의 단서가 나왔는지. 단서가 담긴 눈의 주인 이름을 맞혀 죽기 전 기억이 열렸을 때다</summary>
        private bool HasClues => EyeReaderProgress.OwnerOf(_case.Eye).Length > 0;

        /// <summary>수사관을 보낼 수 있는지. 단서가 담긴 눈의 주인 이름을 맞혔을 때다(맞힌 이름만 적힌다)</summary>
        private bool CanDispatch => EyeReaderProgress.OwnerOf(_case.Eye).Length > 0;

        void Start()
        {
            Loc.LanguageChanged += MarkDirty;
            _sideWasOpen = new bool[_sidePanels.Length];
            _shownClues = new bool[_case.Clues.Length];
            _checked = new bool[_case.Places.Length];
            _texture = new Texture2D(_mapPixels, _mapPixels, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _pixels = new Color32[_mapPixels * _mapPixels];
            _map.texture = _texture;
            // 미로에 다녀오기 전부터 나와 있던 단서는 새로 나온 것으로 치지 않는다.
            _hadClues = HasClues;
            _couldDispatch = CanDispatch;
            if (CrowCaseProgress.IsSolved(_case))
            {
                _step = Step.Solved;
                _selectedPlace = _case.Answer;
                _report = _case.FoundReport;
            }
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= MarkDirty;
            if (_texture != null) Destroy(_texture);
        }

        void Update()
        {
            bool usable = _reader.CanBrowse && _step != Step.Over;
            _panel.SetAvailable(usable);
            // 동료가 와 있는 동안 넣어, 다시 다가갔을 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            KeepOneSide();

            bool watching = _foundCutscene.IsPlaying || _emptyCutscene.IsPlaying;
            if (usable && !watching && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                Hover(null, NONE);
                // 장면을 건너뛰는 Esc에 판독기가 물러나지 않게 한다.
                if (watching && EyeReader.BackPressed()) _reader.SkipBack();
            }

            if (_panel.IsOpen && !_wasOpen) CloseSidePanels();
            _wasOpen = _panel.IsOpen;
            _reader.SetMapView(_panel.IsOpen);
            if (HasClues != _hadClues)
            {
                _hadClues = HasClues;
                _dirty = true;
                if (HasClues) GameSound.Play(_cluesSound);
            }
            if (CanDispatch != _couldDispatch)
            {
                _couldDispatch = CanDispatch;
                _dirty = true;
            }
            Tick(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (_dirty) Write();
        }

        /// <summary>
        /// 수사관이 가는 동안과 징계 통지 동안의 시간을 잰다. 다 가면 보고를 받고, 통지를 다 읽으면 게임오버 창을 띄운다. 통지 시간은 헛걸음 장면이 끝난 뒤부터 잰다.
        /// dt와 _step을 사용하며, _timer와 _step을 바꾼다.
        /// </summary>
        private void Tick(float dt)
        {
            if (_step != Step.Travelling && _step != Step.Dismissed) return;
            // 징계 통지는 헛걸음 장면이 끝난 뒤부터 잰다.
            if (_step == Step.Dismissed && _emptyCutscene.IsPlaying) return;
            _timer += dt;
            if (_step == Step.Travelling && _timer >= _travelSeconds) Arrive();
            else if (_step == Step.Dismissed && _timer >= _noticeSeconds)
            {
                _step = Step.Over;
                _panel.SetOpen(false);
                _gameOver.Open(Retry);
            }
        }

        /// <summary>
        /// 수사관이 고른 장소에 닿아 보고를 보낸다. 답이면 사건을 끝내고 시신을 찾은 장면을 재생하며, 아니면 헛걸음 장면을 재생하고 틀린 횟수를 늘려 정해 둔 횟수에 닿으면 징계를 시작한다.
        /// _selectedPlace, _case, _maxMistakes, 두 장면을 사용하며, 사건 진행, _checked, _report, _step, _timer를 바꾼다.
        /// </summary>
        private void Arrive()
        {
            _dirty = true;
            if (_selectedPlace == _case.Answer)
            {
                CrowCaseProgress.MarkSolved(_case);
                _report = _case.FoundReport;
                _step = Step.Solved;
                GameSound.Play(SoundCue.Select);
                _foundCutscene.Play();
                return;
            }
            _checked[_selectedPlace] = true;
            _selectedPlace = NONE;
            _report = _case.EmptyReport;
            _emptyCutscene.Play();
            if (CrowCaseProgress.AddMistake(_case) >= _maxMistakes)
            {
                _step = Step.Dismissed;
                _timer = 0f;
                return;
            }
            _step = Step.Idle;
        }

        /// <summary>
        /// 징계 뒤 다시 하기를 누르면 이 사건의 틀린 횟수를 지우고 이 씬을 처음부터 다시 부른다.
        /// _case와 지금 씬을 사용하며, 사건의 틀린 횟수와 열린 씬을 바꾼다.
        /// </summary>
        private void Retry()
        {
            CrowCaseProgress.ClearMistakes(_case);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// 다른 창이 새로 나오면 이 창을 넣는다.
        /// 다른 창들의 열림과 지난 프레임의 열림을 사용하며, 이 창의 열림과 _sideWasOpen을 바꾼다.
        /// </summary>
        private void KeepOneSide()
        {
            for (int i = 0; i < _sidePanels.Length; i++)
            {
                bool open = _sidePanels[i].IsOpen;
                if (open && !_sideWasOpen[i]) _panel.SetOpen(false);
                _sideWasOpen[i] = open;
            }
        }

        /// <summary>
        /// 이 창이 막 나왔을 때 다른 창들을 넣는다.
        /// 다른 창들을 사용하며, 그 열림과 _sideWasOpen을 바꾼다.
        /// </summary>
        private void CloseSidePanels()
        {
            for (int i = 0; i < _sidePanels.Length; i++)
            {
                _sidePanels[i].SetOpen(false);
                _sideWasOpen[i] = false;
            }
        }

        /// <summary>
        /// 손잡이와 목록의 링크를 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 가리킨 링크, 고른 단서와 장소, 파견, 손잡이 색을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            bool onHandle = _panel.CanPress && EyeReaderScreen.Hits(_panel.Handle, ray);
            _panel.PaintHandle(onHandle);
            // 넣어 둔 창은 기계 뒤에 있으므로 누를 수 없다.
            Vector3 screen = _flow.Cam.ViewportToScreenPoint(frame);
            int place = _panel.IsOpen ? TMP_TextUtilities.FindIntersectingLink(_list, screen, _flow.Cam) : NONE;
            int clue = _panel.IsOpen && place == NONE ? TMP_TextUtilities.FindIntersectingLink(_clueList, screen, _flow.Cam) : NONE;
            if (place != NONE) Hover(_list, place);
            else Hover(_clueList, clue);
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hovered != NONE) Press(_hoveredText.textInfo.linkInfo[_hovered].GetLinkID());
        }

        /// <summary>
        /// 누른 링크에 맞춰 단서의 범위를 켜고 끄거나, 장소를 고르거나, 수사관을 보낸다. 수사관이 가 있거나 사건이 끝났으면 누를 수 없다.
        /// link(링크 이름. 단서는 c, 장소는 p 뒤에 번호, 파견은 go)와 _step을 사용하며, _shownClues, _selectedPlace, _step, _timer, _report를 바꾼다.
        /// </summary>
        private void Press(string link)
        {
            if (_step != Step.Idle || string.IsNullOrEmpty(link)) return;
            if (link == DISPATCH_LINK)
            {
                if (!CanDispatch) return;
                _step = Step.Travelling;
                _timer = 0f;
                _report = null;
            }
            else if (link[0] == 'c' && int.TryParse(link.Substring(1), out int clue)) _shownClues[clue] = !_shownClues[clue];
            else if (link[0] == 'p' && int.TryParse(link.Substring(1), out int place) && !_checked[place]) _selectedPlace = place == _selectedPlace ? NONE : place;
            else return;
            _dirty = true;
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 창을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 창을 넣는다.
        /// 물러나기 입력을 사용하며, 창의 열림과 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if (!_panel.IsOpen || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            _panel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 가리킨 링크가 바뀌면 다시 쓰게 한다.
        /// text(링크가 있는 목록), link(링크 번호, 없으면 -1)를 사용하며, _hovered, _hoveredText, _dirty를 바꾼다.
        /// </summary>
        private void Hover(TMP_Text text, int link)
        {
            if (link == NONE) text = null;
            if (link == _hovered && text == _hoveredText) return;
            _hovered = link;
            _hoveredText = text;
            _dirty = true;
        }

        /// <summary>
        /// 다음 LateUpdate에 창의 글과 지도를 다시 그리게 한다.
        /// 입력값은 없으며, _dirty를 바꾼다.
        /// </summary>
        private void MarkDirty() => _dirty = true;

        /// <summary>
        /// 손잡이, 제목, 목록, 보고를 지금 언어로 쓰고 줄 바탕을 놓은 뒤 지도를 다시 그린다.
        /// 사건, 단서가 나왔는지, 고른 단서와 장소, _step을 사용하며, 창의 글, 줄 바탕, 지도 그림, _dirty를 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            _list.text = HasClues ? ListText() : "";
            _clueList.text = HasClues ? ClueText() : "";
            _status.text = StatusText();
            int selectedLink = NONE;
            if (HasClues && _selectedPlace != NONE) selectedLink = _selectedPlace;
            bool hoverSelected = _hoveredText == _list && _hovered == selectedLink;
            PlaceMark(_hoverMark, _hoveredText, hoverSelected || _step != Step.Idle ? NONE : _hovered);
            PlaceMark(_selectedMark, _list, selectedLink);
            PaintMap();
        }

        /// <summary>
        /// 지도 아래 단서 줄의 목록 글을 만든다. 켠 단서는 채운 네모로 쓴다.
        /// 사건과 _shownClues를 사용하며, 목록 글을 반환한다.
        /// </summary>
        private string ClueText()
        {
            string ink = ColorUtility.ToHtmlStringRGBA(_ink);
            _builder.Clear();
            _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(_hintInk)).Append('>').Append(Strings.Scene(_cluesLabel)).Append("</color>");
            for (int i = 0; i < _case.Clues.Length; i++)
                _builder.Append("\n<link=c").Append(i).Append("><color=#").Append(ink).Append('>').Append(_shownClues[i] ? "■ " : "□ ")
                    .Append(Strings.Scene(_case.Clues[i].Text)).Append("</color></link>");
            return _builder.ToString();
        }

        /// <summary>
        /// 장소와 파견 줄의 목록 글을 만든다. 다녀와 아무것도 없던 장소는 줄을 긋는다. 이름을 맞히기 전에는 파견 줄 대신 안내 글을 쓴다.
        /// 사건, _checked, _selectedPlace, _step, 이름을 맞혔는지를 사용하며, 목록 글을 반환한다.
        /// </summary>
        private string ListText()
        {
            string ink = ColorUtility.ToHtmlStringRGBA(_ink);
            string hint = ColorUtility.ToHtmlStringRGBA(_hintInk);
            _builder.Clear();
            _builder.Append("<color=#").Append(hint).Append('>').Append(Strings.Scene(_placesLabel)).Append("</color>");
            for (int i = 0; i < _case.Places.Length; i++)
            {
                Color color = i == _selectedPlace ? _invertedInk : _checked[i] ? _hintInk : _ink;
                _builder.Append("\n<link=p").Append(i).Append("><color=#").Append(ColorUtility.ToHtmlStringRGBA(color)).Append('>')
                    .Append(_checked[i] ? "<s>" : "").Append(i + 1).Append(". ").Append(Strings.Scene(_case.Places[i].Name)).Append(_checked[i] ? "</s>" : "")
                    .Append("</color></link>");
            }

            if (_step == Step.Idle && _selectedPlace != NONE)
            {
                if (CanDispatch) _builder.Append("\n\n<link=").Append(DISPATCH_LINK).Append("><color=#").Append(ink).Append(">[ ").Append(Strings.Scene(_dispatchLabel)).Append(" ]</color></link>");
                else _builder.Append("\n\n<color=#").Append(hint).Append('>').Append(Strings.Scene(_needNameLabel)).Append("</color>");
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 아래 칸의 글을 만든다. 단서가 없을 때, 수사관이 가는 동안, 보고와 남은 기회, 징계 통지 가운데 하나다.
        /// 단서가 나왔는지, _step, _report, 사건의 틀린 횟수, _maxMistakes를 사용하며, 칸의 글을 반환한다.
        /// </summary>
        private string StatusText()
        {
            if (!HasClues) return Strings.Scene(_waitingLabel);
            switch (_step)
            {
                case Step.Travelling: return Strings.Scene(_travelLabel);
                case Step.Solved: return Strings.Scene(_report);
                case Step.Dismissed:
                case Step.Over: return Strings.Scene(_report) + "\n\n" + Strings.Scene(_dismissLabel);
            }
            string chances = string.Format(Strings.Scene(_chancesLabel), _maxMistakes - CrowCaseProgress.MistakesOf(_case));
            string head = string.IsNullOrEmpty(_report) ? Strings.Scene(_pickLabel) : Strings.Scene(_report);
            return head + "\n\n<color=#" + ColorUtility.ToHtmlStringRGBA(_hintInk) + ">" + chances + "</color>";
        }

        /// <summary>
        /// 지도를 그린다. 땅, 길, 강 위에 켠 단서의 범위를 겹친 만큼 밝게 깔고, 단서 범위의 출처와 장소 점, 고른 장소의 표시를 얹는다.
        /// 사건, _shownClues, _checked, _selectedPlace와 지도 색을 사용하며, _pixels와 지도 그림을 바꾼다.
        /// </summary>
        private void PaintMap()
        {
            int size = _mapPixels;
            int shown = 0;
            if (HasClues) for (int i = 0; i < _shownClues.Length; i++) if (_shownClues[i]) shown++;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 uv = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    _pixels[y * size + x] = GroundAt(x, y, uv, shown);
                }

            foreach (MapClue clue in _case.Clues) DrawLandmark(clue);
            if (HasClues)
                for (int i = 0; i < _case.Places.Length; i++)
                {
                    Vector2Int at = ToPixel(_case.Places[i].Position);
                    Color color = _checked[i] ? _checkedColor : _placeColor;
                    if (_checked[i]) DrawCross(at, 2, color, true);
                    else DrawBox(at, 1, color);
                    // 목록의 번호와 맞춰 볼 수 있게 표시 오른쪽 위에 번호를 찍는다.
                    DrawNumber(new Vector2Int(at.x + 3, at.y + 1), i + 1, color);
                }
            if (HasClues && _selectedPlace != NONE) DrawCross(ToPixel(_case.Places[_selectedPlace].Position), 4, _pinColor, false);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        /// <summary>
        /// 지도 한 화소의 바탕색을 구한다. 강과 길을 깔고, 켠 단서의 범위 안이면 겹친 수만큼 밝히며 모두 겹친 곳은 가장 밝게 한다. 범위의 테두리는 선으로 긋는다.
        /// x, y(화소 자리), uv(0~1 자리), shown(켠 단서 수)과 사건의 단서를 사용하며, 화소 색을 반환한다.
        /// </summary>
        private Color32 GroundAt(int x, int y, Vector2 uv, int shown)
        {
            Color color = _groundColor;
            float river = 0.32f + 0.08f * Mathf.Sin(uv.x * 7f) + 0.04f * Mathf.Sin(uv.x * 17f + 1f);
            if (Mathf.Abs(uv.y - river) < 0.035f) color = _riverColor;
            else if (x % 15 == 7 || (y % 13 == 5 && (x / 15) % 3 != 1)) color = _streetColor;
            if (shown == 0) return color;

            int inside = 0;
            bool edge = false;
            for (int i = 0; i < _shownClues.Length; i++)
            {
                if (!_shownClues[i]) continue;
                MapClue clue = _case.Clues[i];
                if (!clue.Contains(uv)) continue;
                inside++;
                // 이웃 화소 하나라도 범위 밖이면 테두리다.
                float step = 1f / _mapPixels;
                if (!clue.Contains(uv + new Vector2(step, 0f)) || !clue.Contains(uv - new Vector2(step, 0f))
                    || !clue.Contains(uv + new Vector2(0f, step)) || !clue.Contains(uv - new Vector2(0f, step))) edge = true;
            }
            // 범위 안은 체크무늬로 깔아 도트 화면처럼 보이게 한다.
            bool dot = ((x + y) & 1) == 0;
            if (inside == shown && shown > 1 && dot) color = Color.Lerp(color, _overlapColor, 0.55f);
            else if (inside > 0 && dot) color = Color.Lerp(color, _rangeColor, (float)inside / shown * 0.6f);
            if (edge) color = _rangeColor;
            return color;
        }

        /// <summary>
        /// 단서 범위의 출처를 지도에 그린다. 원은 가운데에 종탑 같은 빈 네모, 띠는 길을 따라 침목이 박힌 철길, 부채꼴은 시작점에 굴뚝 달린 공장이다.
        /// clue(단서)와 _landmarkColor를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawLandmark(MapClue clue)
        {
            Vector2Int at = ToPixel(clue.Center);
            switch (clue.Shape)
            {
                case ClueShape.Band:
                    for (int i = 1; i < clue.Path.Length; i++) DrawRail(clue.Path[i - 1], clue.Path[i]);
                    break;
                case ClueShape.Fan:
                    DrawBox(at, 1, _landmarkColor);
                    SetPixel(at.x + 1, at.y + 2, _landmarkColor);
                    SetPixel(at.x + 1, at.y + 3, _landmarkColor);
                    break;
                default:
                    for (int d = -2; d <= 2; d++)
                    {
                        SetPixel(at.x + d, at.y + 2, _landmarkColor);
                        SetPixel(at.x + d, at.y - 2, _landmarkColor);
                        SetPixel(at.x + 2, at.y + d, _landmarkColor);
                        SetPixel(at.x - 2, at.y + d, _landmarkColor);
                    }
                    SetPixel(at.x, at.y + 3, _landmarkColor);
                    break;
            }
        }

        /// <summary>
        /// 두 점 사이에 철길을 긋는다. 선을 따라 일정한 간격마다 침목을 가로로 박는다.
        /// from, to(지도 위 자리, 0~1)와 _mapPixels, _landmarkColor를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawRail(Vector2 from, Vector2 to)
        {
            Vector2 a = from * (_mapPixels - 1);
            Vector2 b = to * (_mapPixels - 1);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b)));
            Vector2 side = Vector2.Perpendicular((b - a).normalized);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(a, b, (float)i / steps);
                SetPixel(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y), _landmarkColor);
                if (i % 3 != 0) continue;
                SetPixel(Mathf.RoundToInt(point.x + side.x), Mathf.RoundToInt(point.y + side.y), _landmarkColor);
                SetPixel(Mathf.RoundToInt(point.x - side.x), Mathf.RoundToInt(point.y - side.y), _landmarkColor);
            }
        }

        /// <summary>
        /// 지도 위 자리(0~1)를 화소 자리로 바꾼다.
        /// position과 _mapPixels를 사용하며, 화소 자리를 반환한다.
        /// </summary>
        private Vector2Int ToPixel(Vector2 position) => new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(position.x * (_mapPixels - 1)), 0, _mapPixels - 1),
            Mathf.Clamp(Mathf.RoundToInt(position.y * (_mapPixels - 1)), 0, _mapPixels - 1));

        /// <summary>
        /// 3x5 숫자로 수를 찍는다. 숫자 사이는 한 화소 띄운다.
        /// at(첫 숫자의 왼쪽 아래 화소), number, color, DigitRows를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawNumber(Vector2Int at, int number, Color color)
        {
            string digits = number.ToString();
            for (int d = 0; d < digits.Length; d++)
            {
                int[] rows = DigitRows[digits[d] - '0'];
                for (int row = 0; row < rows.Length; row++)
                    for (int bit = 0; bit < 3; bit++)
                        // 그림의 y는 아래에서 위로 늘므로 위 줄을 가장 높은 화소에 둔다.
                        if ((rows[row] & (4 >> bit)) != 0) SetPixel(at.x + d * 4 + bit, at.y + 4 - row, color);
            }
        }

        /// <summary>
        /// 가운데에서 반지름만큼의 네모를 칠한다.
        /// at, half(반지름 화소 수), color를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawBox(Vector2Int at, int half, Color color)
        {
            for (int dy = -half; dy <= half; dy++)
                for (int dx = -half; dx <= half; dx++) SetPixel(at.x + dx, at.y + dy, color);
        }

        /// <summary>
        /// 가운데에서 팔 길이만큼의 표시를 그린다. 기울이면 X, 아니면 +이며 가운데는 비운다.
        /// at, arm(팔 화소 수), color, diagonal을 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void DrawCross(Vector2Int at, int arm, Color color, bool diagonal)
        {
            for (int i = 1; i <= arm; i++)
            {
                if (diagonal)
                {
                    SetPixel(at.x + i, at.y + i, color);
                    SetPixel(at.x - i, at.y - i, color);
                    SetPixel(at.x + i, at.y - i, color);
                    SetPixel(at.x - i, at.y + i, color);
                }
                else
                {
                    SetPixel(at.x + i, at.y, color);
                    SetPixel(at.x - i, at.y, color);
                    SetPixel(at.x, at.y + i, color);
                    SetPixel(at.x, at.y - i, color);
                }
            }
        }

        /// <summary>
        /// 지도 안의 화소 하나를 칠한다. 지도 밖이면 건너뛴다.
        /// x, y, color, _mapPixels를 사용하며, _pixels를 바꾼다.
        /// </summary>
        private void SetPixel(int x, int y, Color color)
        {
            if (x < 0 || y < 0 || x >= _mapPixels || y >= _mapPixels) return;
            _pixels[y * _mapPixels + x] = color;
        }

        /// <summary>
        /// 목록의 한 링크 줄 뒤에 바탕을 깐다. 링크가 없으면 바탕을 숨긴다.
        /// mark(바탕 그림), text(링크가 있는 목록), link(링크 번호, 없으면 -1), _markPadding을 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, TMP_Text text, int link)
        {
            mark.enabled = link != NONE;
            if (link == NONE) return;
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            if (link >= info.linkCount)
            {
                mark.enabled = false;
                return;
            }
            Extents extents = info.lineInfo[info.characterInfo[info.linkInfo[link].linkTextfirstCharacterIndex].lineNumber].lineExtents;
            RectTransform rect = mark.rectTransform;
            Vector2 min = rect.parent.InverseTransformPoint(text.transform.TransformPoint(extents.min));
            Vector2 max = rect.parent.InverseTransformPoint(text.transform.TransformPoint(extents.max));
            Rect area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }
    }
}
