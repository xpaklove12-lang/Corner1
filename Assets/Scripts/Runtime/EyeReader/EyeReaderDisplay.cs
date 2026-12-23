using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 화면. 눈 창 모서리의 번호판과, 보고 온 눈에서 얻은 조각의 목록, 누른 조각의 조사 글과 기억 그림을 보인다.
    /// 조각을 누르면 눈 안에 그 조각의 목소리가 떠오르고, 다시 누르거나 조사 글을 누르면 접힌다.
    /// 이름 칸에는 터미널에서 보낸 이름과 그 판정, 맞힌 눈의 주인이 나온다. 이름은 터미널에서 찾아 보낸다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EyeReaderDisplay : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("화면이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;

        [Header("보이는 눈")]
        [Tooltip("눈 창 모서리의 번호판에 나오는 글. 눈들이 다 들어와 있을 때만 켜진다")]
        [SerializeField] private TMP_Text _numberText;
        [Tooltip("눈 번호를 읽을 기계눈 기록부")]
        [SerializeField] private EyeLedger _ledger;
        [Tooltip("번호판의 글이 서서히 켜지거나 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _numberSeconds = 0.5f;
        [Tooltip("이름 칸 묶음. 이름을 음성 기록에서 고르는 동안에는 숨긴다")]
        [SerializeField] private GameObject _namePlate;
        [Tooltip("이름 칸의 글")]
        [SerializeField] private TMP_Text _nameLine;

        [Header("조각")]
        [Tooltip("눈 오른쪽 창에 얻은 조각의 이름을 보이는 글")]
        [SerializeField] private TMP_Text _fragmentList;
        [Tooltip("펼친 조각의 이름")]
        [SerializeField] private TMP_Text _textTitle;
        [Tooltip("펼친 조각의 조사 글. 펼친 조각이 없으면 단서를 터미널로 보냈다고 알린다")]
        [SerializeField] private TMP_Text _text;
        [Tooltip("펼친 조각의 마음의 목소리를 눈 안에 띄우는 것")]
        [SerializeField] private EyeReaderVoice _voice;
        [Tooltip("펼친 조각의 작은 기억 그림")]
        [SerializeField] private EyeReaderPicture _picture;
        [Tooltip("가리킨 조각 뒤에 까는 밝은 바탕. 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("조사 글을 펼친 조각 뒤에 까는 바탕")]
        [SerializeField] private Image _openMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("문구")]
        [Tooltip("이름 칸의 글. {name}이 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLabel;
        [Tooltip("주인을 아직 맞히지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [Tooltip("보낸 이름이 틀렸을 때 이름 칸에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _deniedText;
        [Tooltip("조각 목록 위에 두어, 조각을 누르면 조사 글을 볼 수 있다고 알리는 글")]
        [SerializeField, SceneText] private string _readHint;
        [Tooltip("보고 온 눈의 단서가 터미널로 갔다고 알리는 글")]
        [SerializeField, SceneText] private string _sentHint;

        [Header("색")]
        [Tooltip("밝은 바탕을 깐 조각의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("안내 글의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("맞은 이름의 색")]
        [SerializeField] private Color _approvedInk = new Color(0.3f, 1f, 0.55f);
        [Tooltip("틀렸다는 글의 색")]
        [SerializeField] private Color _deniedInk = new Color(1f, 0.3f, 0.25f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 마우스로 가리킨 조각 번호와, 조사 글을 펼친 조각 번호. 없으면 -1이다.
        private int _hoveredFragment = NONE;
        private int _openFragment = NONE;
        private int _shownEye = NONE;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            _numberText.alpha = 0f;
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (_reader.CanUseScreen && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else HoverFragment(NONE);
            _namePlate.SetActive(!EyeReaderProgress.NamesByVoice);
        }

        void LateUpdate()
        {
            // 눈을 고르거나 보고 돌아온 결과가 같은 프레임에 화면에 나오도록 판독기가 움직인 뒤에 쓴다.
            if (ShownKey() != _shownEye)
            {
                _hoveredFragment = NONE;
                _openFragment = NONE;
                Refresh();
            }
            WriteNameLine();
            _numberText.alpha = Mathf.MoveTowards(_numberText.alpha, _reader.IsFilled ? 1f : 0f, Time.deltaTime / _numberSeconds);
            _voice.Show(_openFragment != NONE ? _reader.SelectedFragments[_openFragment] : "");
        }

        /// <summary>
        /// 조각 목록과 펼친 조사 글을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 가리킨 조각과 펼친 조각을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            HoverFragment(FragmentAt(frame));
            if (!mouse.leftButton.wasPressedThisFrame) return;
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            bool onOpenText = _openFragment != NONE && (EyeReaderScreen.Hits(_text.rectTransform, ray) || EyeReaderScreen.Hits(_textTitle.rectTransform, ray));
            if (onOpenText) OpenFragment(NONE);
            else if (_hoveredFragment != NONE) OpenFragment(_hoveredFragment == _openFragment ? NONE : _hoveredFragment);
        }

        /// <summary>
        /// 조사 글을 펼쳤을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 조사 글을 접는다.
        /// 물러나기 입력을 사용하며, 펼친 조각과 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if (_openFragment == NONE || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            OpenFragment(NONE);
            _reader.SkipBack();
        }

        /// <summary>
        /// 마우스가 가리킨 조각을 조각 목록에서 찾는다.
        /// frame(화면 안의 마우스 자리, 0~1)과 조각 목록 글, 카메라를 사용하며, 조각 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FragmentAt(Vector2 frame)
        {
            if (!_reader.ShowsFragments) return NONE;
            return TMP_TextUtilities.FindIntersectingLink(_fragmentList, _flow.Cam.ViewportToScreenPoint(frame), _flow.Cam);
        }

        /// <summary>
        /// 가리킨 조각이 바뀌면 조각 목록을 다시 쓴다.
        /// fragment(조각 번호, 없으면 -1)를 사용하며, _hoveredFragment와 조각 목록의 글을 바꾼다.
        /// </summary>
        private void HoverFragment(int fragment)
        {
            if (fragment == _hoveredFragment) return;
            _hoveredFragment = fragment;
            WriteFragments();
        }

        /// <summary>
        /// 조각의 조사 글을 펼치거나 접는다.
        /// fragment(펼칠 조각 번호, 접으려면 -1)를 사용하며, _openFragment와 조사 글, 조각 목록의 글을 바꾼다.
        /// </summary>
        private void OpenFragment(int fragment)
        {
            _openFragment = fragment;
            WriteText();
            WriteFragments();
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 화면의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 주인을 맞혔는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => !_reader.HasEye ? NONE - 1 : _reader.Selected * 4 + (_reader.SelectedSeen ? 1 : 0) + (_reader.SelectedApproved ? 2 : 0);

        /// <summary>
        /// 화면의 모든 글을 보이는 눈에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈을 사용하며, 화면 글과 _shownEye를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            // 눈이 나간 뒤에도 앞의 번호를 남겨, 꺼지는 동안 글이 바뀌지 않게 한다.
            if (_reader.HasEye) _numberText.text = (_ledger.IndexOf(_reader.SocketAt(_reader.Selected).LedgerId) + 1).ToString("00");
            _shownEye = ShownKey();
            WriteText();
            WriteFragments();
        }

        /// <summary>
        /// 이름 칸의 글을 쓴다. 맞힌 눈은 주인 이름을, 터미널에서 보낸 이름이 있으면 그 이름을 쓴다. 판정을 알리는 동안 맞았으면 이름이 승인 색이고, 틀렸으면 거부 글을 쓴다.
        /// 보이는 눈과 보낸 이름, 판정을 사용하며, _nameLine의 글을 바꾼다.
        /// </summary>
        private void WriteNameLine()
        {
            bool approved = _reader.SelectedApproved;
            string person = approved ? Strings.Name(_reader.SelectedOwner)
                : _reader.PresentedName != null ? Strings.Name(_reader.PresentedName) : Strings.Scene(_unknownName);
            string line = !_reader.HasEye ? "" : _reader.ShowsVerdict && !approved ? Strings.Scene(_deniedText) : Strings.Fill(Strings.Scene(_nameLabel), "name", person);
            if (_reader.ShowsVerdict) line = $"<color=#{ColorUtility.ToHtmlStringRGBA(approved ? _approvedInk : _deniedInk)}>{line}</color>";
            if (_nameLine.text != line) _nameLine.text = line;
        }

        /// <summary>
        /// 조각을 펼쳤으면 그 조각의 이름과 조사 글, 기억 그림을 보인다. 아니면 아직 주인을 찾아야 하는 보고 온 눈에만 단서를 터미널로 보냈다고 쓴다.
        /// 보이는 눈과 _openFragment, Flags의 이름과 글을 사용하며, _textTitle과 _text의 글, 작은 그림을 바꾼다.
        /// </summary>
        private void WriteText()
        {
            string fragment = _openFragment != NONE ? _reader.SelectedFragments[_openFragment] : "";
            _picture.Show(fragment);
            if (_openFragment != NONE)
            {
                _textTitle.text = Flags.TitleOf(fragment) ?? fragment;
                _text.text = Flags.TextOf(fragment) ?? "";
                return;
            }
            _textTitle.text = "";
            _text.text = _reader.ShowsFragments && !_reader.SelectedApproved ? Hint(_sentHint) : "";
        }

        /// <summary>
        /// 글 한 줄이 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// text와 line(줄 번호), space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        private static Rect LineArea(TMP_Text text, int line, Transform space)
        {
            text.ForceMeshUpdate();
            Extents extents = text.textInfo.lineInfo[line].lineExtents;
            Vector2 min = space.InverseTransformPoint(text.transform.TransformPoint(extents.min));
            Vector2 max = space.InverseTransformPoint(text.transform.TransformPoint(extents.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 글 한 줄 뒤에 바탕을 깐다. 줄이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림)와 text, line(줄 번호, 없으면 -1), _markPadding을 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, TMP_Text text, int line)
        {
            mark.enabled = line != NONE;
            if (line == NONE) return;
            RectTransform rect = mark.rectTransform;
            Rect area = LineArea(text, line, rect.parent);
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }

        /// <summary>
        /// 조각 목록에서 그 조각이 놓인 줄을 찾는다. 위의 안내 글이 여러 줄로 나뉘어도 맞는 줄을 찾는다.
        /// fragment(조각 번호, 없으면 -1)와 조각 목록의 링크를 사용하며, 줄 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FragmentLine(int fragment)
        {
            if (fragment == NONE || !_reader.ShowsFragments) return NONE;
            _fragmentList.ForceMeshUpdate();
            TMP_TextInfo info = _fragmentList.textInfo;
            return info.characterInfo[info.linkInfo[fragment].linkTextfirstCharacterIndex].lineNumber;
        }

        /// <summary>
        /// 눈 오른쪽 창에 안내와 얻은 조각의 이름을 한 줄씩 쓴다. 마우스로 찾을 수 있게 조각마다 링크로 묶고, 가리키거나 펼친 조각은 밝은 바탕에 검은 글자로 흑백을 뒤집는다.
        /// 보이는 눈의 조각과 _hoveredFragment, _openFragment를 사용하며, _fragmentList의 글과 조각 뒤의 바탕을 바꾼다.
        /// </summary>
        private void WriteFragments()
        {
            _builder.Clear();
            if (_reader.ShowsFragments)
            {
                string[] fragments = _reader.SelectedFragments;
                _builder.Append(Hint(_readHint));
                for (int i = 0; i < fragments.Length; i++)
                {
                    _builder.Append("\n<link=\"").Append(i).Append("\">");
                    AppendLine(Flags.TitleOf(fragments[i]) ?? fragments[i], i == _hoveredFragment || i == _openFragment);
                    _builder.Append("</link>");
                }
            }
            _fragmentList.text = _builder.ToString();
            PlaceMark(_hoverMark, _fragmentList, FragmentLine(_hoveredFragment));
            // 펼친 조각을 가리키면 가리킨 바탕만 보인다.
            PlaceMark(_openMark, _fragmentList, _openFragment == _hoveredFragment ? NONE : FragmentLine(_openFragment));
        }

        /// <summary>
        /// 옅고 작은 안내 글을 만든다.
        /// hint(안내 문구 key)와 _hintInk를 사용하며, 꾸민 글을 반환한다.
        /// </summary>
        private string Hint(string hint) =>
            $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{Strings.Scene(hint)}</color>";

        /// <summary>
        /// 목록의 한 줄을 이어 쓴다.
        /// text와 inverted(밝은 바탕 위에 놓일 줄인지), _invertedInk를 사용하며, _builder에 글을 더한다.
        /// </summary>
        private void AppendLine(string text, bool inverted)
        {
            if (inverted) _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(_invertedInk)).Append('>');
            _builder.Append("· ").Append(text);
            if (inverted) _builder.Append("</color>");
        }
    }
}
