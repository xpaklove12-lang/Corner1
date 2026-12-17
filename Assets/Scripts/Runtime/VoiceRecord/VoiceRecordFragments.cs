using System.Text;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 보이는 눈에서 얻은 조각의 목록을 눈 오른쪽 칸에 쓰고, 누른 조각의 조사 글을 단서 화면에 펼친다. 펼치지 않았으면 단서 화면에 모은 단서를 쓴다.
    /// 조각을 펼치면 그 조각의 마음의 목소리가 눈 안에 뜬다.
    /// </summary>
    public class VoiceRecordFragments : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("펼친 조각의 마음의 목소리")]
        [SerializeField] private EyeReaderVoice _voice;

        [Header("기계 화면")]
        [SerializeField] private TMP_Text _list;
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField] private TMP_Text _clues;
        [Tooltip("가리킨 조각 뒤에 까는 바탕. 조각 목록보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("펼친 조각 뒤에 까는 바탕. 조각 목록보다 뒤에 그려야 한다")]
        [SerializeField] private Image _openMark;
        [Tooltip("바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("문구")]
        [SerializeField, SceneText] private string _cluesLabel;
        [Tooltip("조각 목록 위의 안내")]
        [SerializeField, SceneText] private string _readHint;

        [Header("색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("바탕을 깐 조각의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
        private int _shownEye = NONE;
        private int _hovered = NONE;
        private int _open = NONE;

        /// <summary>조각의 조사 글을 펼쳐 두었는지</summary>
        public bool IsOpen => _open != NONE;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void LateUpdate()
        {
            int eye = _reader.HasEye ? _reader.Selected : NONE;
            if (eye != _shownEye)
            {
                _shownEye = eye;
                _hovered = NONE;
                _open = NONE;
                Refresh();
            }
            _voice.Show(IsOpen ? _reader.SelectedFragments[_open] : "");
        }

        /// <summary>
        /// 마우스로 조각을 가리키고 누르는 것을 처리한다. 펼친 조각이나 조사 글을 다시 누르면 접는다.
        /// camera, point(화면의 마우스 자리), ray, pressed(이번 프레임에 눌렀는지)를 사용하며, 가리킨 조각과 펼친 조각을 바꾼다.
        /// </summary>
        public void ReadMouse(Camera camera, Vector3 point, Ray ray, bool pressed)
        {
            Hover(_reader.ShowsFragments ? TMP_TextUtilities.FindIntersectingLink(_list, point, camera) : NONE);
            if (!pressed) return;
            bool onText = IsOpen && (EyeReaderScreen.Hits(_clues.rectTransform, ray) || EyeReaderScreen.Hits(_cluesTitle.rectTransform, ray));
            if (onText) Open(NONE);
            else if (_hovered != NONE) Open(_hovered == _open ? NONE : _hovered);
        }

        /// <summary>
        /// 가리킨 조각이 없게 한다.
        /// 입력값은 없으며, 가리킨 조각과 조각 목록의 글을 바꾼다.
        /// </summary>
        public void ClearHover() => Hover(NONE);

        /// <summary>
        /// 펼친 조사 글을 접고 단서 목록으로 돌아간다.
        /// 입력값은 없으며, 펼친 조각과 화면 글을 바꾼다.
        /// </summary>
        public void Close() => Open(NONE);

        /// <summary>
        /// 가리킨 조각이 바뀌면 조각 목록을 다시 쓴다.
        /// fragment(조각 번호, 없으면 -1)를 사용하며, _hovered와 조각 목록의 글을 바꾼다.
        /// </summary>
        private void Hover(int fragment)
        {
            if (fragment == _hovered) return;
            _hovered = fragment;
            WriteList();
        }

        /// <summary>
        /// 조각의 조사 글을 펼치거나 접는다.
        /// fragment(펼칠 조각 번호, 접으려면 -1)를 사용하며, _open과 화면 글을 바꾼다.
        /// </summary>
        private void Open(int fragment)
        {
            _open = fragment;
            Refresh();
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 단서 화면과 조각 목록을 현재 언어로 다시 쓴다.
        /// 보이는 눈과 펼친 조각을 사용하며, 화면 글을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            WriteClues();
            WriteList();
        }

        /// <summary>
        /// 단서 화면에 모은 단서를 쓴다. 조각을 펼쳤으면 대신 그 조각의 이름과 조사 글을 쓴다.
        /// 보이는 눈과 _open, Flags의 이름과 글을 사용하며, _cluesTitle과 _clues의 글을 바꾼다.
        /// </summary>
        private void WriteClues()
        {
            if (IsOpen)
            {
                string fragment = _reader.SelectedFragments[_open];
                _cluesTitle.text = Flags.TitleOf(fragment);
                _clues.text = Flags.TextOf(fragment);
                return;
            }
            _cluesTitle.text = _reader.HasEye ? Strings.Scene(_cluesLabel) : "";
            _builder.Clear();
            if (_reader.HasEye && _reader.SelectedSeen)
                foreach (string clue in _reader.SelectedClues)
                    _builder.Append(_builder.Length > 0 ? "\n" : "").Append("· ").Append(Strings.Scene(clue));
            _clues.text = _builder.ToString();
        }

        /// <summary>
        /// 안내와 얻은 조각의 이름을 한 줄씩 쓴다. 마우스로 찾을 수 있게 조각마다 링크로 묶고, 가리키거나 펼친 조각은 밝은 바탕에 검은 글자로 뒤집는다.
        /// 보이는 눈의 조각과 _hovered, _open을 사용하며, _list의 글과 바탕들을 바꾼다.
        /// </summary>
        private void WriteList()
        {
            _builder.Clear();
            if (_reader.ShowsFragments)
            {
                string[] fragments = _reader.SelectedFragments;
                string inverted = $"<color=#{ColorUtility.ToHtmlStringRGBA(_invertedInk)}>";
                _builder.Append(Hint(_readHint));
                for (int i = 0; i < fragments.Length; i++)
                {
                    bool marked = i == _hovered || i == _open;
                    _builder.Append("\n<link=\"").Append(i).Append("\">").Append(marked ? inverted : "").Append("· ")
                        .Append(Flags.TitleOf(fragments[i])).Append(marked ? "</color>" : "").Append("</link>");
                }
            }
            _list.text = _builder.ToString();
            PlaceMark(_hoverMark, _hovered);
            // 펼친 조각을 가리키면 가리킨 바탕만 보인다.
            PlaceMark(_openMark, _open == _hovered ? NONE : _open);
        }

        /// <summary>
        /// 조각 이름 뒤에 바탕을 깐다. 조각이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림)와 fragment(조각 번호, 없으면 -1), _markPadding을 사용하며, 바탕의 자리와 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, int fragment)
        {
            mark.enabled = fragment != NONE;
            if (fragment == NONE) return;
            _list.ForceMeshUpdate();
            TMP_TextInfo info = _list.textInfo;
            int line = info.characterInfo[info.linkInfo[fragment].linkTextfirstCharacterIndex].lineNumber;
            Extents extents = info.lineInfo[line].lineExtents;
            RectTransform rect = mark.rectTransform;
            Vector3 min = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.min));
            Vector3 max = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.max));
            rect.localPosition = (min + max) * 0.5f;
            rect.sizeDelta = (Vector2)(max - min) + _markPadding * 2f;
        }

        /// <summary>
        /// 옅고 작은 안내 글을 만든다.
        /// hint(안내 문구 key)와 _hintInk를 사용하며, 꾸민 글을 반환한다.
        /// </summary>
        private string Hint(string hint) => $"<size=75%><color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{Strings.Scene(hint)}</color></size>";
    }
}
