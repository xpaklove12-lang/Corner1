using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 터미널의 지도 쪽. 눈에서 죽기 전 기억을 보면 판독기가 읽은 다음 장소의 단서가 목록에 나오고,
    /// 단서를 고르면 지도에 범위가 그려진다. 범위가 겹치는 장소를 찍고 수사관을 보낼 수 있고, 잠시 뒤 보고가 온다.
    /// 틀린 곳을 정해 둔 횟수만큼 찍으면 협력이 끝난다. 언제 보일지는 터미널 화면이 정한다.
    /// </summary>
    public class CrowMapWindow : TerminalPage
    {
        private const int NONE = -1;

        private enum Step { Idle, Travelling, Solved, Dismissed, Over }

        [Header("연결")]
        [Tooltip("협력이 끝난 뒤 뜨는 게임오버 창")]
        [SerializeField] private GameOverWindow _gameOver;
        [Tooltip("장소를 맞혔을 때 화면을 덮고 재생하는 시신을 찾은 장면")]
        [SerializeField] private FoundCutscene _foundCutscene;
        [Tooltip("틀린 장소에 수사관을 보냈을 때 화면을 덮고 재생하는 헛걸음 장면. 어느 장소에나 같다")]
        [SerializeField] private FoundCutscene _emptyCutscene;

        [Header("글")]
        [Tooltip("장소를 적는 목록. 줄마다 링크를 단다")]
        [SerializeField] private TMP_Text _list;
        [Tooltip("판독기에서 온 다음 장소의 단서를 적는 목록. 줄마다 링크를 단다")]
        [SerializeField] private TMP_Text _clueList;
        [Tooltip("고른 장소로 수사관을 보내는 버튼. 단서가 있을 때만 보인다")]
        [SerializeField] private Button _dispatch;
        [SerializeField] private TMP_Text _dispatchText;
        [Tooltip("버튼 옆의 남은 기회")]
        [SerializeField] private TMP_Text _chances;
        [Tooltip("수사관의 보고를 적는 칸")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("가리킨 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("고른 장소 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _selectedMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);
        [Tooltip("줄 바탕의 너비. 0이면 글 너비에 맞춘다")]
        [SerializeField, Min(0f)] private float _markWidth;

        [Header("사건")]
        [Tooltip("이 지도에서 푸는 까마귀 사건")]
        [SerializeField] private CrowCase _case;
        [Tooltip("이만큼 틀리면 협력이 끝난다")]
        [SerializeField, Min(1)] private int _maxMistakes = 3;
        [Tooltip("수사관을 보낸 뒤 보고가 올 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _travelSeconds = 2.5f;

        [Header("문구")]
        [Tooltip("단서 목록 위에 붙는 이름")]
        [SerializeField, SceneText] private string _cluesLabel;
        [Tooltip("장소 목록 위에 붙는 이름")]
        [SerializeField, SceneText] private string _placesLabel;
        [Tooltip("파견 버튼의 글")]
        [SerializeField, SceneText] private string _dispatchLabel;
        [Tooltip("아직 단서가 없을 때 나오는 글")]
        [SerializeField, SceneText] private string _waitingLabel;
        [Tooltip("수사관이 가는 동안 나오는 글")]
        [SerializeField, SceneText] private string _travelLabel;
        [Tooltip("남은 기회. {0} 자리에 남은 횟수가 들어간다")]
        [SerializeField, SceneText] private string _chancesLabel;

        [Header("지도 그림")]
        [Tooltip("지도와 목록의 단서 무늬를 그리는 그림")]
        [SerializeField] private CrowMapPicture _picture;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("판독기에서 온 단서의 제목 색")]
        [SerializeField] private Color _signalInk = new Color(0.72f, 0.855f, 0.925f);
        [Tooltip("누를 수 없는 파견 버튼의 색")]
        [SerializeField] private Color _idleInk = new Color(0.3f, 0.3f, 0.3f);
        [Tooltip("항목 이름의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("밝은 바탕을 깐 고른 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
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
        // 지난 프레임에 단서가 나와 있었는지. 바뀌면 바로 다시 쓰려고 기억한다.
        private bool _hadClues;

        /// <summary>다음 장소의 단서가 나왔는지. 단서가 담긴 눈의 죽기 전 기억을 봤을 때다</summary>
        public bool HasClues => EyeReaderProgress.IsMemorySeen(_case.Eye);

        /// <summary>고른 장소로 수사관을 보낼 수 있는지</summary>
        private bool CanDispatch => HasClues && _step == Step.Idle && _selectedPlace != NONE;

        /// <summary>판독기에서 온 단서를 아직 보지 않아 탭에 점을 켤지</summary>
        public override bool HasNews => HasNewClues;

        /// <summary>판독기에서 단서가 새로 와 아직 지도에서 보지 않았는지</summary>
        public bool HasNewClues => HasClues && !CrowCaseProgress.IsCluesRead(_case) && !CrowCaseProgress.IsSolved(_case);

        /// <summary>아직 장소를 찾아야 하는 사건이 있는지. 단서가 왔고 답을 찍지 않았을 때다</summary>
        public bool HasOpenCase => HasClues && !CrowCaseProgress.IsSolved(_case);

        /// <summary>보고를 기다리거나 장면을 보는 중이라 이 쪽을 떠날 수 없는지</summary>
        public override bool IsBusy => _step == Step.Travelling || _step == Step.Dismissed || _foundCutscene.IsPlaying || _emptyCutscene.IsPlaying;

        /// <summary>정해 둔 횟수만큼 틀려 협력이 끝났고 헛걸음 장면까지 다 봤는지. 게임오버 창이 뜨면 거짓이다</summary>
        public bool IsDismissed => _step == Step.Dismissed && !_emptyCutscene.IsPlaying;

        void Start()
        {
            Loc.LanguageChanged += MarkDirty;
            _shownClues = new bool[_case.Clues.Length];
            _checked = new bool[_case.Places.Length];
            _hadClues = HasClues;
            _dispatch.onClick.AddListener(Dispatch);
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
        }

        void Update()
        {
            if (AcceptsInput && !IsBusy && !ModalInput.Blocks(Modal.Encounter)) ReadMouse();
            else Hover(null, NONE);
            if (HasClues != _hadClues)
            {
                _hadClues = HasClues;
                _dirty = true;
            }
            Tick(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (_dirty) Write();
        }

        /// <summary>
        /// 지도 쪽을 보이거나 숨긴다. 보이면 온 단서를 본 것으로 기록한다.
        /// on을 사용하며, 지도 쪽이 보이는지와 단서를 봤는지를 바꾼다.
        /// </summary>
        public override void SetShown(bool on)
        {
            base.SetShown(on);
            if (on && HasClues) CrowCaseProgress.MarkCluesRead(_case);
        }

        /// <summary>
        /// 수사관이 가는 동안의 시간을 재고, 다 가면 보고를 받는다.
        /// dt와 _step을 사용하며, _timer를 바꾼다.
        /// </summary>
        private void Tick(float dt)
        {
            if (_step != Step.Travelling) return;
            _timer += dt;
            if (_timer >= _travelSeconds) Arrive();
        }

        /// <summary>
        /// 협력이 끝났다는 대화를 다 본 뒤 게임오버 창을 띄운다.
        /// 입력값은 없으며, _step과 게임오버 창을 바꾼다.
        /// </summary>
        public void EndCooperation()
        {
            _step = Step.Over;
            _gameOver.Open(Retry);
        }

        /// <summary>
        /// 수사관이 고른 장소에 닿아 보고를 보낸다. 답이면 사건을 끝내고 시신을 찾은 장면을 재생하며, 아니면 헛걸음 장면을 재생하고 틀린 횟수를 늘려 정해 둔 횟수에 닿으면 협력을 끝낸다.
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
                return;
            }
            _step = Step.Idle;
        }

        /// <summary>
        /// 협력이 끝난 뒤 다시 하기를 누르면 이 사건의 틀린 횟수를 지우고 이 씬을 처음부터 다시 부른다.
        /// _case와 지금 씬을 사용하며, 사건의 틀린 횟수와 열린 씬을 바꾼다.
        /// </summary>
        private void Retry()
        {
            CrowCaseProgress.ClearMistakes(_case);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// 목록의 링크를 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 화면 카메라를 사용하며, 가리킨 링크, 고른 단서와 장소를 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pointer = mouse.position.ReadValue();
            Camera cam = _list.canvas.worldCamera;
            int place = TMP_TextUtilities.FindIntersectingLink(_list, pointer, cam);
            if (place != NONE) Hover(_list, place);
            else Hover(_clueList, TMP_TextUtilities.FindIntersectingLink(_clueList, pointer, cam));
            if (mouse.leftButton.wasPressedThisFrame && _hovered != NONE) Press(_hoveredText.textInfo.linkInfo[_hovered].GetLinkID());
        }

        /// <summary>
        /// 누른 링크에 맞춰 단서의 범위를 켜고 끄거나 장소를 고른다. 수사관이 가 있거나 사건이 끝났으면 누를 수 없다.
        /// link(링크 이름. 단서는 c, 장소는 p 뒤에 번호)와 _step을 사용하며, _shownClues, _selectedPlace를 바꾼다.
        /// </summary>
        private void Press(string link)
        {
            if (_step != Step.Idle || string.IsNullOrEmpty(link)) return;
            if (link[0] == 'c' && int.TryParse(link.Substring(1), out int clue)) _shownClues[clue] = !_shownClues[clue];
            else if (link[0] == 'p' && int.TryParse(link.Substring(1), out int place) && !_checked[place]) _selectedPlace = place == _selectedPlace ? NONE : place;
            else return;
            _dirty = true;
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 고른 장소로 수사관을 보낸다. 장소를 고르지 않았거나 이미 가 있으면 무시한다.
        /// _selectedPlace와 _step을 사용하며, _step, _timer, _report를 바꾼다.
        /// </summary>
        private void Dispatch()
        {
            if (!AcceptsInput || !CanDispatch) return;
            _step = Step.Travelling;
            _timer = 0f;
            _report = null;
            _dirty = true;
            GameSound.Play(SoundCue.Select);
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
        /// 목록과 보고를 지금 언어로 쓰고 줄 바탕을 놓은 뒤 지도를 다시 그린다.
        /// 사건, 단서가 나왔는지, 가리키거나 고른 단서와 장소, _step을 사용하며, 창의 글, 줄 바탕, 지도 그림과 단서 무늬, _dirty를 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _list.text = HasClues ? ListText() : "";
            _clueList.text = ClueText();
            _status.text = StatusText();
            _chances.text = HasClues ? string.Format(Strings.Scene(_chancesLabel), _maxMistakes - CrowCaseProgress.MistakesOf(_case)) : "";
            _dispatch.gameObject.SetActive(HasClues);
            _dispatch.interactable = CanDispatch;
            _dispatch.image.color = CanDispatch ? _ink : _idleInk;
            _dispatchText.color = CanDispatch ? _ink : _hintInk;
            _dispatchText.text = Strings.Scene(_dispatchLabel);
            int selectedLink = NONE;
            if (HasClues && _selectedPlace != NONE) selectedLink = _selectedPlace;
            bool hoverSelected = _hoveredText == _list && _hovered == selectedLink;
            PlaceMark(_hoverMark, _hoveredText, hoverSelected || _step != Step.Idle ? NONE : _hovered);
            PlaceMark(_selectedMark, _list, selectedLink);
            _picture.SetHover(_hoveredText == _list ? _hovered : NONE, _hoveredText == _clueList ? _hovered : NONE);
            _picture.Paint(_case, HasClues, _shownClues, _checked, _selectedPlace, _step != Step.Solved);
            if (HasClues) PlaceSwatches();
        }

        /// <summary>
        /// 단서 줄마다 비워 둔 첫 글자 자리에 무늬 칸을 놓는다.
        /// _clueList의 글자 자리를 사용하며, 지도 그림의 무늬 칸 위치를 바꾼다.
        /// </summary>
        private void PlaceSwatches()
        {
            _clueList.ForceMeshUpdate();
            TMP_TextInfo info = _clueList.textInfo;
            for (int i = 0; i < info.linkCount; i++)
            {
                TMP_CharacterInfo mark = info.characterInfo[info.linkInfo[i].linkTextfirstCharacterIndex];
                _picture.PlaceSwatch(i, _clueList.transform.TransformPoint((mark.bottomLeft + mark.topRight) * 0.5f));
            }
        }

        /// <summary>
        /// 단서 줄의 목록 글을 만든다. 줄마다 첫 글자는 무늬 칸이 놓일 자리라 보이지 않게 쓴다. 단서가 없으면 그렇다고 쓴다.
        /// 사건의 단서를 사용하며, 목록 글을 반환한다.
        /// </summary>
        private string ClueText()
        {
            string ink = ColorUtility.ToHtmlStringRGBA(_ink);
            _builder.Clear();
            _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(_signalInk)).Append('>').Append(Strings.Scene(_cluesLabel)).Append("</color>");
            if (!HasClues) return _builder.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGBA(_hintInk)).Append('>').Append(Strings.Scene(_waitingLabel)).Append("</color>").ToString();
            for (int i = 0; i < _case.Clues.Length; i++)
                _builder.Append("\n<link=c").Append(i).Append("><color=#00000000>□</color> <color=#").Append(ink).Append('>')
                    .Append(Strings.Scene(_case.Clues[i].Text)).Append("</color></link>");
            return _builder.ToString();
        }

        /// <summary>
        /// 장소의 목록 글을 만든다. 다녀와 아무것도 없던 장소는 줄을 긋는다.
        /// 사건, _checked, _selectedPlace를 사용하며, 목록 글을 반환한다.
        /// </summary>
        private string ListText()
        {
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
            return _builder.ToString();
        }

        /// <summary>
        /// 아래 칸의 글을 만든다. 수사관이 가는 동안의 글이나 마지막 보고다.
        /// _step과 _report를 사용하며, 칸의 글(없으면 빈 글)을 반환한다.
        /// </summary>
        private string StatusText()
        {
            if (_step == Step.Travelling) return Strings.Scene(_travelLabel);
            return string.IsNullOrEmpty(_report) ? "" : Strings.Scene(_report);
        }

        /// <summary>
        /// 목록의 한 링크 줄 뒤에 바탕을 깐다. 링크가 없으면 바탕을 숨긴다.
        /// mark(바탕 그림), text(링크가 있는 목록), link(링크 번호, 없으면 -1), _markPadding, _markWidth를 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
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
            if (_markWidth > 0f) area.width = _markWidth;
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }
    }
}
