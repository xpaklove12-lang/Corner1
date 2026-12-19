using System;
using System.Text;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>음성 기록의 한 줄. 몇 번 눈의 말인지와 그 말을 보이고, 말은 깨진 글자로 나타났다가 한 글자씩 제 글자로 바뀐다. 말 속의 이름은 하나씩 가리킬 수 있다.</summary>
    [Serializable]
    public class VoiceRecordRow
    {
        private const int NONE = -1;

        [Tooltip("줄 전체의 바탕. 이 그림이 움직이고, 이 영역을 잡아 끈다")]
        [SerializeField] private Image _back;
        [Tooltip("몇 번 눈의 말인지 보이는 글")]
        [SerializeField] private TMP_Text _eye;
        [SerializeField] private TMP_Text _line;

        private string _plain = "";
        private string[] _names = new string[0];

        public RectTransform Area => _back.rectTransform;
        /// <summary>말의 글자 수</summary>
        public int Length => _plain.Length;
        /// <summary>말이 채워졌거나 채워지는 중인지</summary>
        public bool IsFilled => _plain.Length > 0;
        /// <summary>줄의 세로 자리</summary>
        public float Y => Area.anchoredPosition.y;

        /// <summary>
        /// 줄에 채울 말을 정한다. 말은 Scramble이나 Resolve를 불러야 보인다.
        /// eye(눈 번호 글), line(말), names(말 속에서 가리킬 수 있는 이름들)를 사용하며, 눈 번호 글과 _plain, _names를 바꾼다.
        /// </summary>
        public void Write(string eye, string line, string[] names)
        {
            _eye.text = eye;
            _plain = line;
            _names = names;
            _line.text = "";
        }

        /// <summary>
        /// 앞의 몇 글자만 제 글자로, 나머지는 깨진 글자로 쓴다. 부를 때마다 깨진 글자가 바뀐다.
        /// solved(제 글자로 보일 수), shown(깨진 글자까지 더해 보일 수), noise(깨진 자리에 쓸 글자들), ink(깨진 글자의 색)를 사용하며, 줄의 글을 바꾼다.
        /// </summary>
        public void Scramble(int solved, int shown, string noise, Color ink)
        {
            StringBuilder text = new StringBuilder(_plain, 0, solved, _plain.Length * 2);
            text.Append($"<color=#{ColorUtility.ToHtmlStringRGBA(ink)}>");
            for (int i = solved; i < shown; i++)
                text.Append(_plain[i] == ' ' ? ' ' : noise[UnityEngine.Random.Range(0, noise.Length)]);
            _line.text = text.ToString();
        }

        /// <summary>
        /// 말을 모두 제 글자로 쓰고 이름을 가리킬 수 있게 한다.
        /// _plain과 _names를 사용하며, 줄의 글을 바꾼다.
        /// </summary>
        public void Resolve() => PaintName(NONE, Color.white);

        /// <summary>
        /// 줄을 비운다.
        /// 입력값은 없으며, 줄의 글과 _plain을 지운다.
        /// </summary>
        public void Clear()
        {
            _plain = "";
            _eye.text = "";
            _line.text = "";
        }

        /// <summary>
        /// 줄을 세로 자리에 놓는다.
        /// y를 사용하며, 줄의 세로 자리만 바꾼다.
        /// </summary>
        public void Place(float y) => Area.anchoredPosition = new Vector2(Area.anchoredPosition.x, y);

        /// <summary>
        /// 줄 바탕의 색을 정한다.
        /// color를 사용하며, 바탕의 색을 바꾼다.
        /// </summary>
        public void PaintBack(Color color)
        {
            if (_back.color != color) _back.color = color;
        }

        /// <summary>
        /// 화면의 한 점에 있는 이름을 찾는다. 아직 깨진 글자가 남은 줄의 이름은 찾지 않는다.
        /// point(화면 자리)와 cam을 사용하며, 찾으면 true를 반환하고 spot에 이 줄의 몇 번째 이름인지, name에 이름 번호를 쓴다.
        /// </summary>
        public bool FindName(Vector3 point, Camera cam, out int spot, out int name)
        {
            name = NONE;
            spot = TMP_TextUtilities.FindIntersectingLink(_line, point, cam);
            if (spot == NONE) return false;
            name = int.Parse(_line.textInfo.linkInfo[spot].GetLinkID());
            return true;
        }

        /// <summary>
        /// 이름 하나가 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// spot(이 줄의 몇 번째 이름인지)과 space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        public Rect AreaOf(int spot, Transform space)
        {
            TMP_TextInfo info = _line.textInfo;
            TMP_LinkInfo link = info.linkInfo[spot];
            TMP_CharacterInfo first = info.characterInfo[link.linkTextfirstCharacterIndex];
            TMP_CharacterInfo last = info.characterInfo[link.linkTextfirstCharacterIndex + link.linkTextLength - 1];
            Vector2 min = space.InverseTransformPoint(_line.transform.TransformPoint(new Vector3(first.origin, first.descender)));
            Vector2 max = space.InverseTransformPoint(_line.transform.TransformPoint(new Vector3(last.xAdvance, first.ascender)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 이름 하나만 다른 색으로 쓴다.
        /// spot(이 줄의 몇 번째 이름인지, 없으면 -1)과 ink, _plain, _names를 사용하며, 말의 글을 다시 쓴다.
        /// </summary>
        public void PaintName(int spot, Color ink)
        {
            StringBuilder text = new StringBuilder();
            int found = 0;
            for (int i = 0; i < _plain.Length;)
            {
                int name = NameAt(i);
                if (name == NONE)
                {
                    text.Append(_plain[i++]);
                    continue;
                }
                string shown = found++ == spot ? $"<color=#{ColorUtility.ToHtmlStringRGBA(ink)}>{_names[name]}</color>" : _names[name];
                text.Append($"<link=\"{name}\">{shown}</link>");
                i += _names[name].Length;
            }
            _line.text = text.ToString();
        }

        /// <summary>
        /// 말의 그 자리에서 시작하는 이름을 찾는다.
        /// index(글자 자리)와 _plain, _names를 사용하며, 이름 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int NameAt(int index)
        {
            for (int i = 0; i < _names.Length; i++)
                if (string.CompareOrdinal(_plain, index, _names[i], 0, _names[i].Length) == 0) return i;
            return NONE;
        }
    }
}
