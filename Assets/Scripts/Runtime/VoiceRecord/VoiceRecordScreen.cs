using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 다 들여다본 눈에서 추출한 말이 쌓이는 음성 기록 창. 창 위의 버튼으로 보이는 눈의 음성 기억을 추출한다.
    /// 버튼을 누르면 그 눈의 말들이 대화 순서와 상관없이 앞서 추출한 말 아래에 깨진 글자로 나타났다가 한 글자씩 제 글자로 바뀐다. 그동안 버튼이 추출한 만큼 차오르고, 눈 옆에 파형이 뛰고 눈의 빛이 떨린다.
    /// 말 속의 이름을 누르면 보이는 눈의 주인으로 적히고, 입력 버튼을 누르면 보이는 눈의 이름만 맞는지 판정한다. 맞힌 눈은 승인되어 이름을 바꿀 수 없다.
    /// 채워진 줄은 끌어서 자유롭게 순서를 바꿀 수 있고, 순서는 판정하지 않는다.
    /// 이름을 명단에서 찾는 눈에서는 말을 추출해 읽기만 하고, 창 아래의 이름 칸과 입력 버튼을 감춘다.
    /// 판독기에 음성추출 모듈이 있을 때만 쓸 수 있고, 추출한 말과 적은 이름은 다른 씬에 다녀와도 남는다. 판독기의 눈들이 바뀌면 앞선 눈들의 말은 지워진다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class VoiceRecordScreen : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>눈 하나에서 추출되는 말들</summary>
        [Serializable]
        private class Voice
        {
            [Tooltip("음성 기록에 위에서부터 이 순서로 쌓인다. 대화 순서가 드러나지 않게 섞어 적는다")]
            [SerializeField, SceneText] private string[] _lines = new string[0];
            [Tooltip("이 눈의 진짜 주인. 아래 이름 목록에 있는 이름과 똑같이 적는다. 이름을 명단에서 찾는 눈은 비운다")]
            [SerializeField] private string _owner;

            public string[] Lines => _lines;
            public string Owner => _owner;
        }

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;

        [Header("추출한 말")]
        [Tooltip("눈마다의 말. 아래에 적은 눈부터 순서대로다")]
        [SerializeField] private Voice[] _voices = new Voice[0];
        [Tooltip("첫 말이 판독기의 몇 번째 눈의 것인지. 첫 눈이 0이다")]
        [SerializeField, Min(0)] private int _firstEye;
        [Tooltip("말 속에서 누를 수 있는 이름. 가짜 후보도 모두 적는다")]
        [SerializeField] private string[] _names = new string[0];

        [Header("기계 화면")]
        [Tooltip("보이는 눈의 이름을 적는 글")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("이름 라벨 옆의 입력 버튼")]
        [SerializeField] private EyeReaderSubmit _submit;
        [Tooltip("누른 이름이 이름 라벨로 날아가는 연출. 이름을 음성 기록에서 고르지 않는 때에는 이 오브젝트를 통째로 감추므로, 이름 라벨과 입력 버튼의 부모에 둔다")]
        [SerializeField] private EyeReaderNameFlight _nameFlight;
        [Tooltip("보이는 눈의 조각 목록과 단서 화면. 다른 컴포넌트가 맡는 판독기에서는 비워 둔다")]
        [SerializeField] private VoiceRecordFragments _fragments;
        [Tooltip("추출하는 동안 눈 옆에 보이는 파형")]
        [SerializeField] private VoiceWave _wave;

        [Header("음성 기록 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("추출 버튼의 바탕")]
        [SerializeField] private Image _extractBack;
        [SerializeField] private TMP_Text _extractText;
        [Tooltip("추출하는 동안 버튼 안에서 추출한 만큼 차는 막대. 버튼의 너비 안에서 늘어나고, 버튼 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _progressBar;
        [Tooltip("채운 말의 수")]
        [SerializeField] private TMP_Text _count;
        [SerializeField] private VoiceRecordRow[] _rows = new VoiceRecordRow[0];
        [Tooltip("가리킨 이름 뒤에 까는 밝은 바탕. 줄보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(4f, 2f);

        [Header("문구")]
        [Tooltip("{name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [Tooltip("모든 눈의 이름이 맞았을 때 이름 줄에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _approvedText;
        [Tooltip("하나라도 틀렸을 때 이름 줄에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _deniedText;
        [SerializeField, SceneText] private string _extractLabel;
        [Tooltip("추출하는 동안 버튼의 글. {percent}가 추출한 정도로 바뀐다")]
        [SerializeField, SceneText] private string _extractingLabel;
        [SerializeField, SceneText] private string _extractedLabel;
        [SerializeField, SceneText] private string _handleLabel;
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("{count}가 채운 말의 수, {total}이 지금 판독기에 드는 눈들의 말의 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;

        [Header("추출")]
        [Tooltip("버튼을 누르고 깨진 글자가 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _startSeconds = 0.25f;
        [Tooltip("깨진 글자가 줄 끝까지 다 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 0.3f;
        [Tooltip("깨진 글자가 나오고 제 글자로 바뀌기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _noiseSeconds = 0.7f;
        [Tooltip("글자가 바뀌기 시작할 때까지 진행도가 차는 비율. 나머지는 글자가 바뀌는 만큼 찬다")]
        [SerializeField, Range(0f, 1f)] private float _noiseProgress = 0.15f;
        [Tooltip("1초에 제 글자로 바뀌는 글자 수")]
        [SerializeField, Min(1f)] private float _lettersPerSecond = 30f;
        [Tooltip("말 하나가 다 바뀌고 다음 말이 시작되기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _gapSeconds = 0.12f;
        [Tooltip("깨진 자리에 나오는 글자들")]
        [SerializeField] private string _noiseLetters = "▒■□ㅡㅣㅇㄱㄴㅁㅅ";
        [Tooltip("깨진 글자가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _flickerSeconds = 0.04f;
        [SerializeField] private Color _noiseInk = new Color(0.86f, 0.89f, 0.9f, 0.4f);

        [Header("파형과 눈의 빛")]
        [Tooltip("파형이 평평하다가 가득 차는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _waveSeconds = 0.35f;
        [Tooltip("파형이 클 때 눈의 빛이 약해지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _eyeTremble = 0.9f;
        [Tooltip("눈의 빛이 떨리는 빠르기")]
        [SerializeField, Min(0f)] private float _trembleRate = 14f;

        [Header("줄 옮기기")]
        [Tooltip("누른 채 이만큼 위아래로 움직여야 줄이 끌려 온다. 이보다 적게 움직이고 놓으면 누른 것으로 본다")]
        [SerializeField, Min(0f)] private float _dragDistance = 8f;
        [Tooltip("자리를 비켜 주거나 놓은 줄이 제자리로 가는 빠르기(1초에 가는 거리)")]
        [SerializeField, Min(1f)] private float _slideSpeed = 600f;

        [Header("판정")]
        [Tooltip("맞았을 때 승인 글이 이름 줄에 나와 있는 시간(초). 틀렸을 때의 시간은 판독기를 따른다")]
        [SerializeField, Min(0f)] private float _approvedSeconds = 2f;

        [Header("색")]
        [Tooltip("누를 수 있을 때의 추출 버튼 바탕")]
        [SerializeField] private Color _readyBack = new Color(1f, 1f, 1f, 0.22f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.42f);
        [Tooltip("누를 수 없을 때의 추출 버튼 바탕")]
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0.05f);
        [Tooltip("누를 수 없을 때 추출 버튼 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _idleAlpha = 0.4f;
        [SerializeField] private Color _rowBack = new Color(1f, 1f, 1f, 0.012f);
        [Tooltip("옮길 수 있는 줄을 가리켰을 때의 줄 바탕")]
        [SerializeField] private Color _rowHoverBack = new Color(1f, 1f, 1f, 0.05f);
        [Tooltip("끌고 있는 줄의 바탕. 밑의 줄이 비치지 않게 불투명하게 둔다")]
        [SerializeField] private Color _rowDragBack = new Color(0.24f, 0.24f, 0.24f, 1f);
        [Tooltip("밝은 바탕을 깐 이름의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("승인 글과 맞힌 이름의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _approvedInk = new Color(0.02f, 0.36f, 0.14f);
        [Tooltip("거부 글의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _deniedInk = new Color(0.6f, 0.05f, 0.03f);

        // 추출하는 중인 눈 번호와 채우는 중인 말의 순서. 추출하는 중이 아니면 눈 번호가 -1이다.
        private int _eye = NONE;
        private int _line;
        // 추출을 시작한 뒤의 시간, 다음 말까지 쉬는 시간, 깨진 글자가 바뀌기까지 남은 시간
        private float _elapsed;
        private float _wait;
        private float _flickerLeft;
        // 지금 말에서 제 글자로 바뀐 수와, 이 눈의 모든 말에서 바뀐 수, 이 눈의 모든 글자 수
        private float _letters;
        private float _solved;
        private float _total = 1f;
        // 추출하는 눈의 말을 줄에 맡겼는지
        private bool _written;
        // 추출하는 눈의 말들이 들어간 줄 번호
        private readonly List<int> _targets = new List<int>();
        // 파형이 나타내는 눈 번호와 파형의 크기
        private int _waveEye = NONE;
        private float _waveLevel;
        // 다 채운 말의 수와, 지금 판독기에 드는 눈들의 말의 수
        private int _filled;
        private int _lineTotal;
        // 줄에 말이 쌓인 눈들의 첫 번호. 판독기의 눈들이 바뀐 것을 알아차리는 데 쓴다.
        private int _shownFirst;
        private bool _extractHovered;
        // 가리킨 이름이 있는 줄 번호와 그 줄의 몇 번째 이름인지. 없으면 -1이다.
        private int _hoveredRow = NONE;
        private int _hoveredSpot = NONE;
        // 위에서부터 자리마다의 세로 위치와, 그 자리에 있는 줄 번호
        private float[] _slots = new float[0];
        private readonly List<int> _order = new List<int>();
        // 줄마다 들어 있는 말. x가 눈 번호, y가 그 눈의 몇 번째 말인지다.
        private Vector2Int[] _contents = new Vector2Int[0];
        // 마우스로 가리킨 줄과 누르고 있는 줄 번호. 없으면 -1이다.
        private int _pointed = NONE;
        private int _grabbed = NONE;
        // 누른 자리와, 누른 자리에서 줄까지의 거리, 누른 이름 번호(없으면 -1), 줄이 끌려 오는 중인지
        private float _pressY;
        private float _grabOffset;
        private int _pressedName = NONE;
        private bool _dragging;
        // 제자리로 가는 중인 줄이 있는지
        private bool _sliding;
        private float _approvedLeft;

        /// <summary>음성 기록을 쓸 수 있는지. 판독기에 음성추출 모듈이 있을 때다</summary>
        private static bool IsReady => EyeReaderProgress.HasVoiceModule;

        /// <summary>보이는 눈이 음성을 추출하는 눈들 가운데 몇 번째인지</summary>
        private int Eye => _reader.Selected - _firstEye;

        /// <summary>조사 글을 펼쳐 두었는지. 조각 목록을 다른 컴포넌트가 맡으면 거짓이다</summary>
        private bool IsFragmentOpen => _fragments != null && _fragments.IsOpen;

        /// <summary>보이는 눈에서 음성을 추출할 수 있는지. 다 들여다본 눈이고, 아직 추출하지 않았고, 다른 눈을 추출하는 중이 아닐 때다</summary>
        private bool CanExtract => _reader.HasEye && _reader.SelectedSeen && _eye == NONE && !VoiceRecordProgress.IsExtracted(Eye);

        /// <summary>이름을 누를 수 있는지. 이름을 음성 기록에서 고르는 때이고, 다 들여다본 눈이 보이고, 판정을 알리는 중이 아니고, 보이는 눈의 주인을 아직 맞히지 않았을 때다</summary>
        private bool CanPickName => EyeReaderProgress.NamesByVoice && _panel.IsOpen && _reader.HasEye && _reader.SelectedSeen && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        /// <summary>입력 버튼으로 판정할 수 있는지. 추출하는 중이 아니고, 보이는 눈을 추출했고, 그 눈에 이름이 적혔고, 그 눈의 주인을 아직 맞히지 않았고, 판정을 알리는 중이 아닐 때다</summary>
        private bool CanSubmit => _eye == NONE && _reader.HasEye && VoiceRecordProgress.IsExtracted(Eye) && VoiceRecordProgress.Picks[Eye] != NONE
            && !_reader.SelectedApproved && !_reader.ShowsVerdict && _approvedLeft <= 0f;

        void Start()
        {
            VoiceRecordProgress.Prepare(_voices.Length);
            _hoverMark.enabled = false;
            _slots = Array.ConvertAll(_rows, row => row.Y);
            for (int i = 0; i < _rows.Length; i++) _order.Add(i);
            _contents = new Vector2Int[_rows.Length];
            Refill();
        }

        void Update()
        {
            _panel.SetAvailable(IsReady && _reader.CanBrowse);
            if (!IsReady)
            {
                _wave.enabled = false;
                return;
            }
            if (_shownFirst != _reader.FirstEye) Refill();
            // 동료가 와 있는 동안 창을 넣어, 다시 다가갔을 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            _reader.SetVoiceView(_panel.IsOpen);
            _extractHovered = false;
            _pointed = NONE;
            if (_reader.CanBrowse && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                HoverName(NONE, NONE);
                if (_fragments != null) _fragments.ClearHover();
                Drop();
            }
            SlideRows(Time.deltaTime);
            _approvedLeft = Mathf.Max(0f, _approvedLeft - Time.deltaTime);
            // 이름을 명단에서 찾는 때에는 이 창의 이름 칸을 쓰지 않는다.
            _nameFlight.gameObject.SetActive(EyeReaderProgress.NamesByVoice);
            if (EyeReaderProgress.NamesByVoice)
            {
                _submit.SetReady(CanSubmit);
                if (_submit.WasPressed && CanSubmit) Judge();
            }
            if (_eye != NONE) TickExtract(Time.deltaTime);
            TickWave(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (!IsReady) return;
            // 눈을 넘긴 결과가 같은 프레임에 보이도록 판독기가 움직인 뒤에 쓴다.
            WriteTexts();
            Color back = !CanExtract ? _idleBack : _extractHovered ? _hoverBack : _readyBack;
            if (_extractBack.color != back) _extractBack.color = back;
            _extractText.alpha = CanExtract || _eye != NONE ? 1f : _idleAlpha;
        }

        /// <summary>
        /// 추출 버튼과 음성 기록 손잡이, 음성 기록의 줄, 조각 목록을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 추출 시작, 창의 열림, 버튼과 손잡이의 밝기를 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            bool onHandle = _panel.CanPress && EyeReaderScreen.Hits(_panel.Handle, ray);
            _panel.PaintHandle(onHandle);
            _extractHovered = _panel.IsOpen && CanExtract && EyeReaderScreen.Hits(_extractBack.rectTransform, ray);
            Vector3 point = _flow.Cam.ViewportToScreenPoint(frame);
            int name = NameAt(point);
            if (_fragments != null) _fragments.ReadMouse(_flow.Cam, point, ray, mouse.leftButton.wasPressedThisFrame);
            _pointed = _panel.IsOpen ? RowAt(ray) : NONE;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (onHandle) _panel.SetOpen(!_panel.IsOpen);
                else if (_extractHovered) BeginExtract();
                else if (_pointed != NONE) Grab(_pointed, name, PointerY(ray));
            }
            if (_grabbed == NONE) return;
            Drag(PointerY(ray));
            if (mouse.leftButton.isPressed) return;
            // 끌지 않고 같은 이름 위에서 놓았으면 그 이름을 고른 것이다.
            if (!_dragging && name != NONE && name == _pressedName) PickName(name);
            Drop();
        }

        /// <summary>
        /// 마우스가 가리킨, 말이 채워진 줄을 찾는다.
        /// ray를 사용하며, 줄 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int RowAt(Ray ray) => Array.FindIndex(_rows, row => row.IsFilled && EyeReaderScreen.Hits(row.Area, ray));

        /// <summary>
        /// 마우스의 세로 자리를 줄들이 놓인 창의 좌표로 구한다.
        /// ray를 사용하며, 세로 자리를 반환한다.
        /// </summary>
        private float PointerY(Ray ray)
        {
            Transform space = _rows[0].Area.parent;
            new Plane(space.forward, space.position).Raycast(ray, out float distance);
            return space.InverseTransformPoint(ray.GetPoint(distance)).y;
        }

        /// <summary>
        /// 줄을 누르기 시작한다. 움직이기 전까지는 끌지 않는다.
        /// row(줄 번호), name(누른 이름 번호, 없으면 -1), y(마우스의 세로 자리)를 사용하며, 누른 줄과 이름, 누른 자리를 바꾼다.
        /// </summary>
        private void Grab(int row, int name, float y)
        {
            _grabbed = row;
            _pressedName = name;
            _pressY = y;
            _grabOffset = _rows[row].Y - y;
            _dragging = false;
        }

        /// <summary>
        /// 누른 줄을 마우스를 따라 옮기고, 가장 가까운 자리에 끼워 넣어 다른 줄이 비켜 주게 한다.
        /// y(마우스의 세로 자리)와 _dragDistance, _slots를 사용하며, _dragging, 누른 줄의 자리, _order를 바꾼다.
        /// </summary>
        private void Drag(float y)
        {
            if (!_dragging)
            {
                if (Mathf.Abs(y - _pressY) < _dragDistance) return;
                _dragging = true;
                HoverName(NONE, NONE);
                _rows[_grabbed].Area.SetAsLastSibling();
            }
            // 빈 줄 사이로는 옮기지 못하게 해, 말이 늘 위에서부터 이어지게 한다.
            int last = FilledRows() - 1;
            float at = Mathf.Clamp(y + _grabOffset, _slots[last], _slots[0]);
            _rows[_grabbed].Place(at);
            int nearest = 0;
            for (int i = 1; i <= last; i++)
                if (Mathf.Abs(_slots[i] - at) < Mathf.Abs(_slots[nearest] - at)) nearest = i;
            if (_order[nearest] == _grabbed) return;
            _order.Remove(_grabbed);
            _order.Insert(nearest, _grabbed);
            SaveLines();
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 누르던 줄을 놓는다. 끌고 있었으면 끼워 넣은 자리로 미끄러져 간다.
        /// 입력값은 없으며, _grabbed, _pressedName, _dragging을 비운다.
        /// </summary>
        private void Drop()
        {
            _grabbed = NONE;
            _pressedName = NONE;
            _dragging = false;
        }

        /// <summary>
        /// 끌고 있는 줄을 뺀 줄들을 제자리로 옮기고 줄 바탕을 칠한다.
        /// dt와 _order, _slots, _slideSpeed를 사용하며, 줄의 자리와 바탕, _sliding을 바꾼다.
        /// </summary>
        private void SlideRows(float dt)
        {
            _sliding = false;
            for (int i = 0; i < _order.Count; i++)
            {
                VoiceRecordRow row = _rows[_order[i]];
                bool held = _dragging && _order[i] == _grabbed;
                row.PaintBack(held ? _rowDragBack : !_dragging && _order[i] == _pointed ? _rowHoverBack : _rowBack);
                if (held || Mathf.Approximately(row.Y, _slots[i])) continue;
                row.Place(Mathf.MoveTowards(row.Y, _slots[i], _slideSpeed * dt));
                _sliding = true;
            }
        }

        /// <summary>
        /// 마우스가 가리킨 이름을 음성 기록에서 찾아 밝게 보인다.
        /// point(화면 자리)와 줄들을 사용하며, 가리킨 이름을 바꾸고 이름 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int NameAt(Vector3 point)
        {
            for (int i = 0; CanPickName && !_dragging && !_sliding && i < _rows.Length; i++)
            {
                if (!_rows[i].FindName(point, _flow.Cam, out int spot, out int name)) continue;
                HoverName(i, spot);
                return name;
            }
            HoverName(NONE, NONE);
            return NONE;
        }

        /// <summary>
        /// 가리킨 이름이 바뀌면 그 뒤에 밝은 바탕을 깔고 글자색을 뒤집는다.
        /// row(줄 번호)와 spot(그 줄의 몇 번째 이름인지, 없으면 둘 다 -1), _markPadding을 사용하며, 가리킨 이름과 바탕, 줄의 글을 바꾼다.
        /// </summary>
        private void HoverName(int row, int spot)
        {
            if (row == _hoveredRow && spot == _hoveredSpot) return;
            if (_hoveredRow != NONE) _rows[_hoveredRow].PaintName(NONE, _invertedInk);
            _hoveredRow = row;
            _hoveredSpot = spot;
            _hoverMark.enabled = row != NONE;
            if (row == NONE) return;
            RectTransform mark = _hoverMark.rectTransform;
            Rect area = _rows[row].AreaOf(spot, mark.parent);
            mark.localPosition = area.center;
            mark.sizeDelta = area.size + _markPadding * 2f;
            _rows[row].PaintName(spot, _invertedInk);
        }

        /// <summary>
        /// 보이는 눈의 주인으로 이름을 적는다. 다른 눈에 적혀 있던 이름이면 그 눈에서 옮겨 오고, 이미 이 눈에 적은 이름이면 지운다.
        /// name(이름 번호), 보이는 눈, 가리킨 이름 바탕의 자리를 사용하며, 적은 이름을 바꾸고 이름이 가루가 되어 라벨로 날아가거나 흩어지게 한다.
        /// </summary>
        private void PickName(int name)
        {
            int[] picks = VoiceRecordProgress.Picks;
            bool same = picks[Eye] == name;
            int other = Array.IndexOf(picks, name);
            // 주인을 맞힌 눈의 이름은 그 눈에 남긴다.
            if (other >= 0 && EyeReaderProgress.OwnerOf(_firstEye + other).Length == 0) picks[other] = NONE;
            picks[Eye] = same ? NONE : name;
            if (same) _nameFlight.Vanish(_names[name]);
            else _nameFlight.Fly(_names[name], _hoverMark.rectTransform);
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 보이는 눈에 적은 이름을 판정한다. 맞으면 그 눈을 승인하고, 틀리면 그 눈의 불빛으로 거부를 알린다. 틀려도 적은 이름은 남는다.
        /// 보이는 눈의 적은 이름과 진짜 주인을 사용하며, 판독기에 적힌 주인과 _approvedLeft를 바꾼다.
        /// </summary>
        private void Judge()
        {
            bool approved = _names[VoiceRecordProgress.Picks[Eye]] == _voices[Eye].Owner;
            _reader.ShowVerdict(approved, _voices[Eye].Owner);
            // 이름을 찾은 순간의 장면이 나오면 맞았다는 글과 소리는 그 장면이 낸다.
            if (_reader.IsRevealing) return;
            if (approved) _approvedLeft = _approvedSeconds;
            GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 개발용. 그 눈의 주인 이름을 맞게 적어 둔다.
        /// eye(음성을 추출하는 눈들 가운데의 순서)를 사용하며, 적은 이름을 바꾸고 주인 이름을 반환한다.
        /// </summary>
        public string PickOwner(int eye)
        {
            VoiceRecordProgress.Prepare(_voices.Length);
            VoiceRecordProgress.Picks[eye] = Array.IndexOf(_names, _voices[eye].Owner);
            return _voices[eye].Owner;
        }

        /// <summary>
        /// 개발용. 그 눈의 말을 모두 추출한 것으로 기억한다. 씬이 열린 뒤 Start가 돌기 전에 부른다.
        /// eye(음성을 추출하는 눈들 가운데의 순서)를 사용하며, 추출한 말의 기억을 바꾼다.
        /// </summary>
        public void RememberLines(int eye)
        {
            for (int i = 0; i < _voices[eye].Lines.Length; i++) VoiceRecordProgress.Lines.Add(new Vector2Int(eye, i));
        }
#endif

        /// <summary>
        /// 이름 줄에 쓸 글을 정한다. 판정을 알리는 동안에는 판정 글이고, 보이는 눈의 주인을 맞힌 뒤에는 이름이 승인 색이다.
        /// 보이는 눈과 적은 이름, 판정 상태를 사용하며, 이름 줄의 글을 반환한다.
        /// </summary>
        private string NameLine()
        {
            if (_approvedLeft > 0f) return Colored(Strings.Scene(_approvedText), _approvedInk);
            if (_reader.ShowsVerdict) return Colored(Strings.Scene(_deniedText), _deniedInk);
            int pick = VoiceRecordProgress.Picks[Eye];
            string line = Strings.Fill(Strings.Scene(_nameLineLabel), "name", pick == NONE ? Strings.Scene(_unknownName) : _names[pick]);
            return _reader.SelectedApproved ? Colored(line, _approvedInk) : line;
        }

        /// <summary>
        /// 문구에 색을 입힌다.
        /// text와 ink를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private static string Colored(string text, Color ink) => $"<color=#{ColorUtility.ToHtmlStringRGBA(ink)}>{text}</color>";

        /// <summary>
        /// 조사 글을 펼쳤거나 음성 기록 창을 꺼내 두었을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 조사 글, 창 순으로 닫는다.
        /// 물러나기 입력을 사용하며, 조사 글과 창의 열림, 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if ((!IsFragmentOpen && !_panel.IsOpen) || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            if (IsFragmentOpen) _fragments.Close();
            else _panel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 보이는 눈의 음성을 추출하기 시작한다.
        /// 보이는 눈을 사용하며, _eye, _waveEye, _line과 추출한 정도를 바꾼다.
        /// </summary>
        private void BeginExtract()
        {
            _eye = Eye;
            _line = 0;
            _elapsed = 0f;
            _wait = 0f;
            _letters = 0f;
            _solved = 0f;
            _total = 1f;
            _written = false;
            _waveEye = _eye;
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 추출하는 눈의 말들을 깨진 글자로 한꺼번에 띄우고, 잠시 뒤 위에서부터 한 글자씩 제 글자로 바꾼다. 눈을 넘기거나 창을 넣어도 이어진다.
        /// dt와 _voices, 추출 설정을 사용하며, 줄의 글과 _line, _letters, _solved, _filled를 바꾸고 다 바꾸면 _eye를 비운다.
        /// </summary>
        private void TickExtract(float dt)
        {
            _elapsed += dt;
            float since = _elapsed - _startSeconds;
            if (since < 0f) return;
            string[] lines = _voices[_eye].Lines;
            if (!_written) WriteLines(lines);

            _wait -= dt;
            if (since >= _noiseSeconds && _wait <= 0f)
            {
                VoiceRecordRow row = _rows[_targets[_line]];
                float before = _letters;
                _letters = Mathf.Min(_letters + _lettersPerSecond * dt, row.Length);
                _solved += _letters - before;
                GameSound.TryPlayTextBlip(TextSpeed.Level);
                if (_letters >= row.Length)
                {
                    row.Resolve();
                    _filled++;
                    _line++;
                    _letters = 0f;
                    _wait = _gapSeconds;
                }
                if (_line == lines.Length)
                {
                    _eye = NONE;
                    return;
                }
            }

            _flickerLeft -= dt;
            if (_flickerLeft > 0f) return;
            _flickerLeft = _flickerSeconds;
            float appear = Mathf.Clamp01(since / _appearSeconds);
            for (int i = _line; i < lines.Length; i++)
            {
                VoiceRecordRow row = _rows[_targets[i]];
                int solved = i == _line ? Mathf.FloorToInt(_letters) : 0;
                row.Scramble(solved, Mathf.Max(solved, Mathf.CeilToInt(appear * row.Length)), _noiseLetters, _noiseInk);
            }
        }

        /// <summary>
        /// 추출하는 눈의 말들을 이미 채워진 줄 바로 아래부터 차례로 맡긴다.
        /// lines와 _eye, _order를 사용하며, 줄의 말과 _targets, _total, _written, 추출한 말의 기억을 바꾼다.
        /// </summary>
        private void WriteLines(string[] lines)
        {
            _total = 0f;
            _targets.Clear();
            int next = FilledRows();
            for (int i = 0; i < lines.Length; i++)
            {
                int row = _order[next++];
                _targets.Add(row);
                Fill(row, new Vector2Int(_eye, i));
                _total += _rows[row].Length;
            }
            _written = true;
            SaveLines();
        }

        /// <summary>
        /// 지금 판독기에 드는 눈들에서 추출한 말만 남기고 줄을 다시 채운다. 추출하던 도중에 씬을 떠났어도 그 눈의 말은 다 채워진 것으로 본다.
        /// 판독기에 드는 눈들과 추출한 말의 기억을 사용하며, 줄의 말과 _filled, _lineTotal, _shownFirst, 추출한 말의 기억을 바꾼다.
        /// </summary>
        private void Refill()
        {
            _shownFirst = _reader.FirstEye;
            _filled = 0;
            _lineTotal = 0;
            for (int i = 0; i < _voices.Length; i++)
                if (IsInReader(i)) _lineTotal += _voices[i].Lines.Length;
            foreach (VoiceRecordRow row in _rows) row.Clear();
            VoiceRecordProgress.Lines.RemoveAll(line => !IsInReader(line.x));
            foreach (Vector2Int content in VoiceRecordProgress.Lines)
            {
                int row = _order[_filled++];
                Fill(row, content);
                _rows[row].Resolve();
            }
        }

        /// <summary>
        /// 그 눈이 지금 판독기에 드는 눈인지 알려 준다.
        /// eye(음성을 추출하는 눈들 가운데의 순서)와 _firstEye를 사용하며, 드는 눈이면 true를 반환한다.
        /// </summary>
        private bool IsInReader(int eye)
        {
            int index = _firstEye + eye - _reader.FirstEye;
            return index >= 0 && index < _reader.EyeCount;
        }

        /// <summary>
        /// 줄 하나에 말을 맡긴다.
        /// row(줄 번호)와 content(눈 번호와 그 눈의 몇 번째 말인지), _firstEye를 사용하며, 줄의 말과 _contents를 바꾼다.
        /// </summary>
        private void Fill(int row, Vector2Int content)
        {
            _contents[row] = content;
            _rows[row].Write(EyeReaderScreen.NumberOf(_firstEye + content.x), Strings.Scene(_voices[content.x].Lines[content.y]), _names);
        }

        /// <summary>
        /// 채워진 말들을 지금 보이는 순서로 기억한다.
        /// _order와 _contents를 사용하며, 추출한 말의 기억을 바꾼다.
        /// </summary>
        private void SaveLines()
        {
            VoiceRecordProgress.Lines.Clear();
            foreach (int row in _order)
                if (_rows[row].IsFilled) VoiceRecordProgress.Lines.Add(_contents[row]);
        }

        /// <summary>
        /// 말이 들어간 줄의 수를 센다. 말은 늘 위에서부터 빈틈없이 들어 있다.
        /// _rows를 사용하며, 수를 반환한다.
        /// </summary>
        private int FilledRows()
        {
            int count = 0;
            foreach (VoiceRecordRow row in _rows)
                if (row.IsFilled) count++;
            return count;
        }

        /// <summary>
        /// 추출하는 중인 눈이 얼마나 됐는지 구한다. 처음 조금은 잡음을 듣는 동안, 나머지는 글자가 바뀌는 만큼 찬다.
        /// _elapsed, _solved, _total, _noiseProgress를 사용하며, 정도(0~1)를 반환한다.
        /// </summary>
        private float Progress()
        {
            float listened = Mathf.Clamp01(_elapsed / (_startSeconds + _noiseSeconds));
            return _noiseProgress * listened + (1f - _noiseProgress) * Mathf.Clamp01(_solved / _total);
        }

        /// <summary>
        /// 추출하는 눈의 빛을 떨고, 눈 옆에 파형을 보인다. 말이 풀릴수록 잡음이 걷히고, 끝나면 평평해진 뒤 사라진다.
        /// dt와 추출한 정도, 보이는 눈을 사용하며, _waveLevel과 파형, 판독기의 불빛을 바꾼다.
        /// </summary>
        private void TickWave(float dt)
        {
            bool running = _eye != NONE;
            bool talking = running && _solved > 0f && _wait <= 0f;
            // 글자마다 크기를 다르게 해 말하는 것처럼 들썩이게 한다.
            float goal = !running ? 0f : talking ? Mathf.Lerp(0.45f, 1f, Mathf.PerlinNoise(_solved * 0.6f, 0.5f)) : 0.4f;
            _waveLevel = Mathf.MoveTowards(_waveLevel, goal, dt / _waveSeconds);
            bool shown = _waveEye == Eye && (running || _waveLevel > 0f);
            _wave.enabled = shown;
            if (shown) _wave.Show(_waveLevel, 1f - Mathf.Clamp01(_solved / _total));
            // 끄는 것은 마음의 목소리가 맡는다. 여기서 끄면 조각을 펼쳤을 때 낮춘 빛이 되돌아온다.
            if (shown) _reader.SetSpeaking(true);
            _reader.SetSpeakingPulse(shown ? 1f - _eyeTremble * _waveLevel * Mathf.PerlinNoise(Time.time * _trembleRate, 0f) : 1f);
        }

        /// <summary>
        /// 보이는 눈과 추출한 정도에 맞춰 기계 화면과 창의 글을 현재 언어로 쓴다.
        /// 보이는 눈, _eye, 추출한 말, _filled, _lineTotal을 사용하며, 줄을 뺀 모든 글을 바꾼다. 이름을 명단에서 찾는 때에는 이름 줄을 쓰지 않는다.
        /// </summary>
        private void WriteTexts()
        {
            if (EyeReaderProgress.NamesByVoice) _nameLine.text = _reader.HasEye ? NameLine() : "";
            bool extracted = VoiceRecordProgress.IsExtracted(Eye);
            // 다른 눈으로 넘겨도 추출이 이어지므로, 추출하는 동안에는 어느 눈에서든 진행도를 보인다.
            bool running = _eye != NONE;
            float progress = Progress();
            _progressBar.enabled = running;
            _progressBar.rectTransform.anchorMax = new Vector2(progress, 1f);
            _extractText.text = running
                ? Strings.Fill(Strings.Scene(_extractingLabel), "percent", Mathf.FloorToInt(progress * 100f).ToString())
                : Strings.Scene(extracted ? _extractedLabel : _extractLabel);
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            _count.text = Strings.Fill(Strings.Fill(Strings.Scene(_countLabel), "count", _filled.ToString()), "total", _lineTotal.ToString());
        }
    }
}
