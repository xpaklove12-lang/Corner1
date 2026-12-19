using System;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 왼쪽에서 손잡이를 누르면 미끄러져 나오는, 연합국과 적국의 자료 창. 왼쪽 목록에서 나라를 누르면 그 나라의 쪽이 오른쪽에 펼쳐진다.
    /// 창을 꺼내면 시선이 왼쪽으로 옮겨 가고, 오른쪽 창(명단, 음성 기록)은 들어간다. 오른쪽 창을 꺼내면 이 창이 들어간다.
    /// 물러나기 입력을 판독기보다 먼저 읽도록 판독기보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AlliedArchiveWindow : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>나라 하나의 쪽</summary>
        [Serializable]
        private class Nation
        {
            [Tooltip("나라 이름")]
            [SerializeField, SceneText] private string _name;
            [Tooltip("항목마다의 글. 항목 이름과 같은 순서로 같은 수만큼 적는다")]
            [SerializeField, SceneText(2)] private string[] _texts = new string[0];

            public string Name => _name;
            public string[] Texts => _texts;
        }

        [Header("연결")]
        [Tooltip("창이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("이 창을 꺼내고 넣는 판독기 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [Tooltip("판독기 오른쪽에 나오는 창들. 이 창을 꺼내면 들어가고, 그중 하나를 꺼내면 이 창이 들어간다")]
        [SerializeField] private EyeReaderPanel[] _sidePanels = new EyeReaderPanel[0];

        [Header("글")]
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("나라 이름 목록. 줄마다 링크로 나라 번호를 단다")]
        [SerializeField] private TMP_Text _list;
        [Tooltip("고른 나라의 쪽")]
        [SerializeField] private TMP_Text _detail;
        [Tooltip("가리킨 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("고른 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _selectedMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("문구")]
        [SerializeField, SceneText] private string _handleLabel;
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("쪽마다 나오는 항목 이름. 위에서부터 나오는 순서다")]
        [SerializeField, SceneText] private string[] _sectionLabels = new string[0];
        [Tooltip("나라들. 목록에 나오는 순서다")]
        [SerializeField] private Nation[] _nations = new Nation[0];

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("항목 이름의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("밝은 바탕을 깐 고른 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 오른쪽 창마다 지난 프레임에 나와 있었는지
        private bool[] _sideWasOpen = new bool[0];
        private bool _wasOpen;
        private int _hovered = NONE;
        private int _selected;
        private bool _dirty = true;

        void Start()
        {
            Loc.LanguageChanged += MarkDirty;
            _sideWasOpen = new bool[_sidePanels.Length];
        }

        void OnDestroy() => Loc.LanguageChanged -= MarkDirty;

        void Update()
        {
            bool usable = _reader.CanBrowse;
            _panel.SetAvailable(usable);
            // 동료가 와 있는 동안 넣어, 다시 다가갔을 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            KeepOneSide();

            if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else Hover(NONE);

            if (_panel.IsOpen && !_wasOpen) CloseSidePanels();
            _wasOpen = _panel.IsOpen;
            _reader.SetArchiveView(_panel.IsOpen);
        }

        void LateUpdate()
        {
            if (_dirty) Write();
        }

        /// <summary>
        /// 오른쪽 창이 새로 나오면 이 창을 넣는다.
        /// 오른쪽 창들의 열림과 지난 프레임의 열림을 사용하며, 이 창의 열림과 _sideWasOpen을 바꾼다.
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
        /// 이 창이 막 나왔을 때 오른쪽 창들을 넣는다.
        /// 오른쪽 창들을 사용하며, 그 열림과 _sideWasOpen을 바꾼다.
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
        /// 손잡이와 나라 목록을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 가리킨 줄, 고른 나라, 손잡이 색을 바꾼다.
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
            Hover(_panel.IsOpen ? TMP_TextUtilities.FindIntersectingLink(_list, _flow.Cam.ViewportToScreenPoint(frame), _flow.Cam) : NONE);
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hovered != NONE && _hovered != _selected)
            {
                _selected = _hovered;
                _dirty = true;
                GameSound.Play(SoundCue.Select);
            }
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
        /// 가리킨 줄이 바뀌면 다시 쓰게 한다.
        /// line(나라 번호, 없으면 -1)을 사용하며, _hovered와 _dirty를 바꾼다.
        /// </summary>
        private void Hover(int line)
        {
            if (line == _hovered) return;
            _hovered = line;
            _dirty = true;
        }

        /// <summary>
        /// 다음 LateUpdate에 창의 글을 다시 쓰게 한다.
        /// 입력값은 없으며, _dirty를 바꾼다.
        /// </summary>
        private void MarkDirty() => _dirty = true;

        /// <summary>
        /// 손잡이, 제목, 나라 목록, 고른 나라의 쪽을 지금 언어로 쓰고 줄 바탕을 놓는다.
        /// _nations, _hovered, _selected를 사용하며, 창의 글과 줄 바탕, _dirty를 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);

            _builder.Clear();
            for (int i = 0; i < _nations.Length; i++)
            {
                if (i > 0) _builder.Append('\n');
                _builder.Append("<link=").Append(i).Append("><color=#").Append(ColorUtility.ToHtmlStringRGBA(i == _selected ? _invertedInk : _ink)).Append('>')
                    .Append(Strings.Scene(_nations[i].Name)).Append("</color></link>");
            }
            _list.text = _builder.ToString();
            PlaceMark(_hoverMark, _hovered == _selected ? NONE : _hovered);
            PlaceMark(_selectedMark, _selected);
            _detail.text = PageOf(_nations[_selected]);
        }

        /// <summary>
        /// 나라 한 쪽의 글을 만든다. 나라 이름 아래에 항목 이름과 글이 차례로 나온다.
        /// nation과 _sectionLabels를 사용하며, 쪽의 글을 반환한다.
        /// </summary>
        private string PageOf(Nation nation)
        {
            string hint = ColorUtility.ToHtmlStringRGBA(_hintInk);
            _builder.Clear();
            _builder.Append("<size=120%>").Append(Strings.Scene(nation.Name)).Append("</size>");
            for (int i = 0; i < _sectionLabels.Length; i++)
                _builder.Append("\n\n<color=#").Append(hint).Append('>').Append(Strings.Scene(_sectionLabels[i])).Append("</color>\n")
                    .Append(Strings.Scene(nation.Texts[i]));
            return _builder.ToString();
        }

        /// <summary>
        /// 목록의 한 줄 뒤에 바탕을 깐다. 줄이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림), line(나라 번호, 없으면 -1), 목록 글과 _markPadding을 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, int line)
        {
            mark.enabled = line != NONE;
            if (line == NONE) return;
            _list.ForceMeshUpdate();
            TMP_TextInfo info = _list.textInfo;
            if (line >= info.linkCount) return;
            Extents extents = info.lineInfo[info.characterInfo[info.linkInfo[line].linkTextfirstCharacterIndex].lineNumber].lineExtents;
            RectTransform rect = mark.rectTransform;
            Vector2 min = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.min));
            Vector2 max = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.max));
            Rect area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }
    }
}
