using System.Text;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 면담 기록의 대화에 나오는 이름을 눌러 보이는 눈의 주인으로 적고 판정받는다. 누른 이름은 창 아래 이름 라벨로 날아간다.
    /// 어떤 이름을 가리키고 누르는지는 면담 기록 창이 마우스를 읽어 알려 준다. 글자가 번진 이름은 누를 수 없다.
    /// </summary>
    public class InterviewRecordNames : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주고 이름을 판정하는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("이름을 찾을 면담 기록의 글")]
        [SerializeField] private TMP_Text _body;

        [Header("이름")]
        [Tooltip("대화 속에서 누를 수 있는 이름. 실종자 명단이나 눈 자리에 적은 이름과 똑같이 적는다")]
        [SerializeField] private string[] _names = new string[0];
        [Tooltip("가리킨 이름 뒤에 까는 밝은 바탕. 기록의 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(4f, 2f);

        [Header("이름 칸")]
        [Tooltip("보이는 눈의 이름을 적는 글")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("이름 라벨 옆의 입력 버튼")]
        [SerializeField] private EyeReaderSubmit _submit;
        [Tooltip("누른 이름이 이름 라벨로 날아가는 연출")]
        [SerializeField] private EyeReaderNameFlight _nameFlight;

        [Header("문구")]
        [Tooltip("{name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [SerializeField, SceneText] private string _approvedText;
        [SerializeField, SceneText] private string _deniedText;

        [Header("색")]
        [Tooltip("밝은 바탕을 깐 이름의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("승인 글과 맞힌 이름의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _approvedInk = new Color(0.02f, 0.36f, 0.14f);
        [Tooltip("거부 글의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _deniedInk = new Color(0.6f, 0.05f, 0.03f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 적은 이름 번호와 그 이름을 적은 눈. 없으면 -1이다.
        private int _pick = NONE;
        private int _eye = NONE;
        // 가리킨 이름이 기록의 글에서 몇 번째 이름인지. 없으면 -1이다.
        private int _hovered = NONE;
        // 기록의 글을 쓰는 동안 지금까지 나온 이름의 수
        private int _written;

        /// <summary>이름을 누를 수 있는지. 기계에 든 눈이고, 아직 주인을 맞히지 않았고, 판정을 알리는 중이 아닐 때다</summary>
        private bool CanPick => _reader.HasEye && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        void Update()
        {
            // 다른 눈에 적은 이름이 이 눈의 이름 칸에 보이지 않게 한다.
            if (_eye != _reader.Selected)
            {
                _eye = _reader.Selected;
                _pick = NONE;
            }
            bool ready = CanPick && _pick != NONE;
            _submit.SetReady(ready);
            if (ready && _submit.WasPressed) Judge();
        }

        void LateUpdate() => _nameLine.text = NameLine();

        /// <summary>
        /// 기록의 글을 처음부터 다시 쓰기 시작한다고 알린다.
        /// 입력값은 없으며, _written을 바꾼다.
        /// </summary>
        public void BeginPage() => _written = 0;

        /// <summary>
        /// 말 속의 이름을 마우스로 찾을 수 있게 링크로 묶고, 가리킨 이름은 글자색을 뒤집는다.
        /// line(말)과 _names, _hovered를 사용하며, _written을 늘리고 꾸민 말을 반환한다.
        /// </summary>
        public string Link(string line)
        {
            _builder.Clear();
            for (int i = 0; i < line.Length;)
            {
                int name = NameAt(line, i);
                if (name == NONE)
                {
                    _builder.Append(line[i++]);
                    continue;
                }
                string shown = Strings.Name(_names[name]);
                _builder.Append("<link=\"").Append(name).Append("\">")
                    .Append(_written++ == _hovered ? Colored(shown, _invertedInk) : shown).Append("</link>");
                i += shown.Length;
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 마우스가 가리킨 이름에 밝은 바탕을 깔고, 눌렀으면 그 이름을 적는다.
        /// point(화면 자리), cam, pressed(이번 프레임에 눌렀는지)를 사용하며, 가리킨 이름과 적은 이름을 바꾸고 기록의 글을 다시 써야 하면 true를 반환한다.
        /// </summary>
        public bool ReadMouse(Vector3 point, Camera cam, bool pressed)
        {
            int spot = CanPick ? TMP_TextUtilities.FindIntersectingLink(_body, point, cam) : NONE;
            bool changed = Hover(spot);
            if (pressed && spot != NONE) Pick(int.Parse(_body.textInfo.linkInfo[spot].GetLinkID()));
            return changed;
        }

        /// <summary>
        /// 가리킨 이름이 없는 것으로 한다.
        /// 입력값은 없으며, 가리킨 이름과 바탕을 바꾸고 기록의 글을 다시 써야 하면 true를 반환한다.
        /// </summary>
        public bool ClearHover() => Hover(NONE);

        /// <summary>
        /// 가리킨 이름이 바뀌면 그 뒤에 밝은 바탕을 깐다.
        /// spot(글에서 몇 번째 이름인지, 없으면 -1)과 _markPadding을 사용하며, _hovered와 바탕의 자리, 크기, 보이는지를 바꾸고 바뀌었으면 true를 반환한다.
        /// </summary>
        private bool Hover(int spot)
        {
            if (spot == _hovered) return false;
            _hovered = spot;
            _hoverMark.enabled = spot != NONE;
            if (spot == NONE) return true;
            RectTransform mark = _hoverMark.rectTransform;
            Rect area = AreaOf(spot, mark.parent);
            mark.localPosition = area.center;
            mark.sizeDelta = area.size + _markPadding * 2f;
            return true;
        }

        /// <summary>
        /// 글 속 이름 하나가 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// spot(글에서 몇 번째 이름인지)과 space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        private Rect AreaOf(int spot, Transform space)
        {
            TMP_TextInfo info = _body.textInfo;
            TMP_LinkInfo link = info.linkInfo[spot];
            TMP_CharacterInfo first = info.characterInfo[link.linkTextfirstCharacterIndex];
            TMP_CharacterInfo last = info.characterInfo[link.linkTextfirstCharacterIndex + link.linkTextLength - 1];
            Vector2 min = space.InverseTransformPoint(_body.transform.TransformPoint(new Vector3(first.origin, first.descender)));
            Vector2 max = space.InverseTransformPoint(_body.transform.TransformPoint(new Vector3(last.xAdvance, first.ascender)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 보이는 눈의 주인으로 이름을 적는다. 이미 적은 이름이면 지운다.
        /// name(이름 번호)과 가리킨 이름 바탕의 자리를 사용하며, _pick을 바꾸고 이름이 라벨로 날아가거나 흩어지게 한다.
        /// </summary>
        private void Pick(int name)
        {
            bool same = name == _pick;
            _pick = same ? NONE : name;
            if (same) _nameFlight.Vanish(Strings.Name(_names[name]));
            else _nameFlight.Fly(Strings.Name(_names[name]), _hoverMark.rectTransform);
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 적은 이름을 보이는 눈의 주인으로 입력해 판정받는다. 틀려도 적은 이름은 남는다.
        /// _pick과 _names를 사용하며, 판독기에 적힌 주인과 판정 상태를 바꾼다.
        /// </summary>
        private void Judge()
        {
            bool approved = _reader.SubmitOwner(_names[_pick]);
            // 이름을 찾은 순간의 장면이 나오면 맞은 소리는 그 장면이 낸다.
            if (!_reader.IsRevealing) GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
        }

        /// <summary>
        /// 이름 칸에 쓸 글을 정한다. 판정을 알리는 동안에는 판정 글이고, 주인을 맞힌 눈이면 그 이름이 승인 색이다.
        /// 보이는 눈과 적은 이름, 판정 상태를 사용하며, 이름 칸의 글을 반환한다.
        /// </summary>
        private string NameLine()
        {
            if (!_reader.HasEye) return "";
            bool approved = _reader.SelectedApproved;
            if (_reader.ShowsVerdict) return Colored(Strings.Scene(approved ? _approvedText : _deniedText), approved ? _approvedInk : _deniedInk);
            string name = approved ? Strings.Name(EyeReaderProgress.OwnerOf(_reader.Selected))
                : _pick != NONE ? Strings.Name(_names[_pick]) : Strings.Scene(_unknownName);
            string line = Strings.Fill(Strings.Scene(_nameLineLabel), "name", name);
            return approved ? Colored(line, _approvedInk) : line;
        }

        /// <summary>
        /// 말의 그 자리에서 시작하는 이름을 찾는다.
        /// line과 index(글자 자리), _names를 사용하며, 이름 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int NameAt(string line, int index)
        {
            for (int i = 0; i < _names.Length; i++)
            {
                string name = Strings.Name(_names[i]);
                if (string.CompareOrdinal(line, index, name, 0, name.Length) == 0) return i;
            }
            return NONE;
        }

        /// <summary>
        /// 글에 색을 입힌다.
        /// text와 ink를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private static string Colored(string text, Color ink) => $"<color=#{ColorUtility.ToHtmlStringRGBA(ink)}>{text}</color>";
    }
}
