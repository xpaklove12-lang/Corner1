using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 문에서 파편을 골라 쓰는 화면. 문 옆에서 Space로 문 화면을, 다른 곳에서 Tab으로 파편 보기 화면을 연다.
    /// 열린 동안에는 시선 이동과 깜빡임을 멈춘다. 옆 파편 이름 고르기를 연결하면 가운데 구슬 줄과 글 대신 화면 옆 이름에서 고르고 아래 설명 칸에 적으며, Space 하나로 끼우기와 합치기를 한다.
    /// </summary>
    public class DoorScreen : MonoBehaviour
    {
        private enum View { Closed, Door, Browse }

        // 한글이 든 띄어쓰기 단위 낱말
        private const string HANGUL_WORD = @"[^\s<>]*[가-힣][^\s<>]*";

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("사용과 합치기를 실행하는 버튼 칸. 버튼 칸 자체는 열지 않는다")]
        [SerializeField] private ClueActionMenu _clueActions;
        [SerializeField] private ClueCombiner _combiner;
        [Tooltip("미로를 그리는 카메라. 안내를 문 위에 놓을 때 쓴다")]
        [SerializeField] private Camera _camera;
        [Tooltip("넣으면 가운데 구슬 줄과 이름·설명·안내 글을 숨기고, 화면 옆 파편 이름에서 골라 아래 설명 칸에 적으며, 조각은 Space로도 합친다. 비워 두면 지금처럼 구슬 줄에서 고른다")]
        [SerializeField] private SideClueBrowser _sideBrowser;

        [Tooltip("미로를 어둡게 덮는 칸. 옆 이름에서 고를 때는 눈을 가리지 않도록 끈다")]
        [SerializeField] private Graphic _dim;

        [Header("안내")]
        [SerializeField] private RectTransform _hint;
        [SerializeField] private TMP_Text _hintText;
        [Tooltip("문 가운데에서 안내까지의 거리(캔버스 단위)")]
        [SerializeField] private Vector2 _hintOffset = new Vector2(0f, 48f);

        [Header("화면")]
        [SerializeField] private GameObject _root;
        [Tooltip("문 화면의 캔버스. 합칠 상대를 고르는 동안에는 조합 화면 아래로 내린다")]
        [SerializeField] private Canvas _canvas;
        [Tooltip("조합 화면의 바탕. 문 화면에서 상대를 고르는 동안에는 끈다")]
        [SerializeField] private Graphic _combineBackdrop;
        [SerializeField] private int _order = 35;
        [Tooltip("상대를 고르는 동안의 순서. 조합 화면보다 낮아야 든 구슬이 보인다")]
        [SerializeField] private int _pickingOrder = 19;
        [SerializeField] private RectTransform[] _slots = new RectTransform[0];
        [SerializeField] private KeyGraphic[] _orbs = new KeyGraphic[0];
        [Tooltip("구슬과 같은 순서의 외곽선. 고른 구슬의 것만 켠다")]
        [SerializeField] private OrbOutline[] _outlines = new OrbOutline[0];
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _keys;

        [Header("안 될 때")]
        [Tooltip("합쳐야 하거나 틀린 까닭을 보이는 글")]
        [SerializeField] private TMP_Text _notice;
        [Tooltip("합칠 수 없는 구슬이 흔들리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shakeSeconds = 0.35f;
        [Tooltip("흔들리는 최대 거리(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _shakeDistance = 10f;

        [Header("고른 구슬")]
        [SerializeField, Min(1f)] private float _selectedScale = 1.5f;
        [SerializeField, Range(0f, 1f)] private float _otherAlpha = 0.4f;

        private View _view;
        private int _index;
        private bool _wasSelecting;
        private bool _wasMessageHeld;
        // 합치기 연출과 대화를 어두운 화면에서 보여 주는 중인지, 돌아올 문과 그때의 다시 시작 횟수
        private bool _staging;
        private MazeGate _stageGate;
        private int _stageResetCount;
        private MazeGate _openGate;
        // 옆 이름 방식에서 Esc나 Tab으로 닫아 그 문에서 멀어질 때까지 다시 열지 않을 문
        private MazeGate _dismissedGate;
        // 틀렸다고 알린 구슬, 흔들 구슬 자리와 남은 시간
        private string _wrongFlag;
        private int _shakeIndex;
        private float _shakeT;

        /// <summary>문 화면이나 파편 보기 화면이 열려 있는지</summary>
        public bool IsOpen => _view != View.Closed;

        /// <summary>문 화면이 열려 있어 문 질문을 보여야 하는지</summary>
        public bool IsDoorOpen => _view == View.Door && !_staging && !_combiner.IsSelecting;

        void OnEnable() => _clueActions.WrongKey += OnWrongKey;

        void OnDisable()
        {
            _clueActions.WrongKey -= OnWrongKey;
            SetView(View.Closed);
        }

        void Update()
        {
            MazeGate gate = _director.Inquiry.ActiveGateQuestion != null ? _director.Inquiry.QuestionGate : null;
            bool messageHeld = _director.Judge.MessageHoldsMaze;
            bool combining = _director.Combine.IsCombining || _combiner.IsOpen;
            if (_dismissedGate != null && gate != _dismissedGate) _dismissedGate = null;
            if (_view != View.Closed && !_staging && combining && !_combiner.IsSelecting) BeginStage();

            if (_staging) TickStage(combining, messageHeld);
            else
            {
                if (_view != View.Closed && (!CanStay() || (_view == View.Door && gate == null))) SetView(View.Closed);
                if (_view == View.Closed) TryOpen(Settled(gate), messageHeld);
                else
                {
                    if (gate != null) _openGate = gate;
                    Browse(_wasMessageHeld || messageHeld);
                }
            }

            Layer();
            // 옆 이름 방식은 문 앞에 서면 저절로 열리므로 문 살펴보기 안내를 쓰지 않는다.
            ShowHint(!Side && _view == View.Closed && CanStay() && !messageHeld ? Settled(gate) : null);
            _wasSelecting = _combiner.IsSelecting;
            _wasMessageHeld = _director.Judge.MessageHoldsMaze;
        }

        /// <summary>
        /// 미로가 도는 동안과 눈이 흔들리는 동안에는 문 앞이 아닌 것으로 본다.
        /// gate와 깜빡임, 연출 상태를 사용하며, 그동안이면 null을, 아니면 gate를 반환한다.
        /// </summary>
        private MazeGate Settled(MazeGate gate) => _director.Judge.IsBlinking ? null : gate;

        /// <summary>
        /// 화면 옆 파편 이름에서 고르는 씬인지 판단한다.
        /// _sideBrowser를 사용하며, 연결되어 있으면 true를 반환한다.
        /// </summary>
        private bool Side => _sideBrowser != null;

        /// <summary>
        /// 화면을 열어 둘 수 있는 때인지 판단한다.
        /// 디렉터의 입력, 모드, 연출 상태를 사용하며, 열어 둘 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanStay()
        {
            return _director.AcceptInput && _director.MazeStage && _director.CurrentMode == EyeMazeDirector.Mode.Gaze
                && !_director.Judge.IsReading && !_director.Keys.View.Pending && !_director.Judge.AbyssPulling
                && !_director.Fragments.IsPuzzleOpen && !_director.Gates.IsRevealing
                && (!_director.Combine.IsCombining || _combiner.IsSelecting)
                && !ModalInput.Blocks(Modal.Encounter);
        }

        /// <summary>
        /// 닫힌 상태의 입력을 받아 문 화면이나 파편 보기 화면을 연다. 옆 이름 방식에서는 문 앞에 서면 입력 없이 문 화면을 연다.
        /// gate와 messageHeld, 키 입력, _dismissedGate를 사용하며, _view를 바꾼다.
        /// </summary>
        private void TryOpen(MazeGate gate, bool messageHeld)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !CanStay()) return;
            // 옆 이름 방식에서는 문 앞에 서면 Space 없이 열고, 닫은 문은 Space로 다시 연다.
            if (gate != null && !messageHeld && (kb.spaceKey.wasPressedThisFrame || (Side && gate != _dismissedGate))) SetView(View.Door);
            else if (kb.tabKey.wasPressedThisFrame) SetView(View.Browse);
            if (_view != View.Closed) Refresh();
        }

        /// <summary>
        /// 열린 화면의 고르기, 사용, 합치기, 닫기 입력을 처리한다.
        /// messageHeld(대화 칸 글을 넘기는 중)와 키 입력을 사용하며, _index, _view, 열쇠 사용과 조합 상태를 바꾼다.
        /// </summary>
        private void Browse(bool messageHeld)
        {
            Keyboard kb = Keyboard.current;
            bool selecting = _combiner.IsSelecting;
            int count = ShownCount();
            int indexBefore = _index;
            if (Side)
            {
                _sideBrowser.Step(selecting ? _director.Combine.CombineFirst : null, true);
                SyncSideIndex();
            }
            else
            {
                if (kb != null && count > 0)
                {
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) _index--;
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) _index++;
                    _index = (_index + count) % count;
                }
                // 든 구슬은 상대로 고를 수 없어 그 자리를 건너뛴다.
                if (selecting && count > 1 && Flag(Mathf.Clamp(_index, 0, count - 1)) == _director.Combine.CombineFirst)
                {
                    bool left = kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame);
                    _index = (_index + (left ? count - 1 : 1)) % count;
                }
                HoverSelect(count);
            }
            // 키나 마우스로 고른 구슬이 바뀌면 커서 소리를 낸다.
            if (_index != indexBefore) GameSound.Play(SoundCue.CursorMove);
            Refresh();
            if (kb == null) return;
            // 합치기 취소의 Esc는 조합 화면이 받으므로 그 프레임에는 화면을 닫지 않는다.
            if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
            {
                if (!selecting && !_wasSelecting)
                {
                    // 문에서 닫았으면 그 문에서 멀어질 때까지 저절로 다시 열지 않는다.
                    if (_view == View.Door) _dismissedGate = _openGate;
                    SetView(View.Closed);
                }
                return;
            }
            if (count == 0) return;
            // 대화 칸 글이 떠 있으면 Space는 글 넘기기에만 쓴다.
            bool space = kb.spaceKey.wasPressedThisFrame && !messageHeld;
            bool whole = !_director.Inventory.NeedsCombining(Flag(_index));
            bool e = kb.eKey.wasPressedThisFrame;
            // 옆 이름에서 고를 때는 Space 하나로 한다. 조각은 합치기를 시작하고, 문 앞이 아닌 곳의 온전한 구슬은 쓸 곳이 없어 흔든다.
            bool sideCombine = Side && space && !whole;
            // 옆 이름 방식에서는 문 앞이 아닌 곳에서 조각을 합칠 수 없어 흔들어 알린다.
            bool noCombineHere = Side && _view != View.Door && !whole && (e || space);
            // 온전한 구슬은 합치지 않고 흔들어 알린다.
            if (noCombineHere || (whole && (e || (selecting && space) || (Side && space && _view != View.Door)))) Shake(_index);
            else if (selecting && (space || e))
            {
                _combiner.PickSecond(Flag(_index), Side ? _sideBrowser.SelectedRect : _orbs[_index].rectTransform);
                if (!_combiner.IsSelecting) BeginStage();
            }
            else if (e || sideCombine) _clueActions.CombineClue(Flag(_index), Side ? _sideBrowser.SelectedRect : _slots[_index]);
            else if (space && whole && _view == View.Door) _clueActions.UseClue(Flag(_index), Side ? _sideBrowser.SelectedRect : _slots[_index]);
        }

        /// <summary>
        /// 화면 상태를 바꾼다. 여는 동안 시선 이동과 깜빡임을 멈춘다.
        /// view를 사용하며, _view, 화면 표시, 디렉터의 이동 멈춤과 깜빡임 멈춤을 바꾼다.
        /// </summary>
        private void SetView(View view)
        {
            if (view == View.Closed)
            {
                _staging = false;
                ShowContent(true);
            }
            if (_view == view) return;
            // 화면이 열리거나 닫히는 순간 창 소리를 낸다.
            if ((_view == View.Closed) != (view == View.Closed)) GameSound.Play(view == View.Closed ? SoundCue.PanelClose : SoundCue.PanelOpen);
            if (_view == View.Closed) _index = Mathf.Max(0, ShownCount() - 1);
            bool wasOpen = _view != View.Closed;
            _view = view;
            _wrongFlag = null;
            _shakeT = 0f;
            bool open = view != View.Closed;
            if (_root != null) _root.SetActive(open);
            // 옆 이름에서 고르면 열 때 가장 최근 이름을 고르고 가운데 구슬 줄을 숨긴다.
            if (Side && open && !wasOpen)
            {
                ShowContent(true);
                _sideBrowser.Begin();
                SyncSideIndex();
            }
            else if (Side && !open) _sideBrowser.End();
            _director.SetPanelBrowsing(open);
            _director.SetBlinkPaused(open);
        }

        /// <summary>
        /// 구슬 줄, 이름, 설명, 조작 안내를 지금 단서에 맞춘다.
        /// 단서 목록과 _index, _view를 사용하며, 화면의 표시와 글을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            ClueInventory inventory = _director.Inventory;
            int count = ShownCount();
            _index = Mathf.Clamp(_index, 0, Mathf.Max(0, count - 1));
            _shakeT = Mathf.Max(0f, _shakeT - Time.unscaledDeltaTime);
            // 옆 이름에서 고를 때는 구슬 줄이 숨어 있어 그리지 않는다.
            for (int i = 0; i < (Side ? 0 : _slots.Length); i++)
            {
                bool show = i < count;
                if (_slots[i].gameObject.activeSelf != show) _slots[i].gameObject.SetActive(show);
                if (!show) continue;
                string flag = Flag(i);
                KeyGraphic orb = _orbs[i];
                orb.Seed = KeyGraphic.SeedOf(flag);
                orb.Broken = inventory.NeedsCombining(flag);
                orb.Portion = inventory.CluePortion(flag);
                Color color = inventory.ClueColor(flag);
                bool picked = _combiner.IsSelecting && flag == _director.Combine.CombineFirst;
                if (i != _index || picked) color.a *= _otherAlpha;
                if (orb.color != color) orb.color = color;
                orb.rectTransform.localScale = Vector3.one * (i == _index ? _selectedScale : 1f);
                _outlines[i].enabled = i == _index;
                float shake = i == _shakeIndex ? _shakeT / _shakeSeconds : 0f;
                orb.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(shake * Mathf.PI * 8f) * _shakeDistance * shake, 0f);
            }

            bool selecting = _combiner.IsSelecting;
            if (count == 0)
            {
                if (Side) _sideBrowser.HideCaption();
                SetText(_name, Strings.Get("ui.fragments_none"));
                SetText(_description, "");
                SetText(_notice, "");
                SetText(_keys, Strings.Get("ui.door_keys_empty"));
                return;
            }
            string selected = Flag(_index);
            MemoryFragment f = inventory.ClueFragment(selected);
            string description = f != null ? f.Text : inventory.ClueText(selected);
            SetText(_name, inventory.ClueTitle(selected));
            SetText(_description, KeepWords(description));
            bool broken = inventory.NeedsCombining(selected);
            if (selected != _wrongFlag) _wrongFlag = null;
            // 옆 이름 방식에서는 조각이라는 안내를 쓰지 않고, 틀린 까닭만 보인다.
            string notice = broken && !Side ? Strings.Get("ui.door_broken") : _wrongFlag != null ? Strings.Get("ui.door_wrong") : "";
            SetText(_notice, notice);
            // 옆 이름에서 고르면 안내와 설명을 고른 이름 곁에 펼친다.
            string keys = _view != View.Door ? (broken && !Side ? "ui.door_keys_browse" : "ui.door_keys_browse_whole")
                : broken ? (Side ? "ui.side_keys_door_broken" : "ui.door_keys_broken") : "ui.door_keys_whole";
            string keysText = Strings.Get(selecting ? "ui.door_keys_pick" : keys);
            SetText(_keys, keysText);
            // 조작 안내는 고른 단서에 맞춰 설명 끝에 붙인다.
            if (Side) _sideBrowser.ShowCaption(description, notice, keysText);
        }

        /// <summary>
        /// 끼운 구슬이 틀리면 그 구슬을 흔들고 까닭을 보인다.
        /// _index를 사용하며, _wrongFlag와 흔들림 상태를 바꾼다.
        /// </summary>
        private void OnWrongKey()
        {
            if (_view != View.Door || _index >= ShownCount()) return;
            _wrongFlag = Flag(_index);
            Shake(_index);
        }

        /// <summary>
        /// 구슬 하나를 좌우로 흔들기 시작한다.
        /// index를 사용하며, _shakeIndex와 _shakeT를 바꾼다.
        /// </summary>
        private void Shake(int index)
        {
            _shakeIndex = index;
            _shakeT = _shakeSeconds;
            if (Side) _sideBrowser.Shake();
        }

        /// <summary>
        /// 줄이 낱말 중간에서 바뀌지 않도록 한글 낱말을 줄바꿈 금지 태그로 감싼다.
        /// text를 사용하며, 감싼 글을 반환한다.
        /// </summary>
        private static string KeepWords(string text) => string.IsNullOrEmpty(text) ? text : Regex.Replace(text, HANGUL_WORD, "<nobr>$0</nobr>");

        /// <summary>
        /// 합치기 연출을 시작할 때 구슬 줄과 글을 숨기고 돌아올 문을 기억한다.
        /// _openGate와 디렉터의 다시 시작 횟수를 사용하며, _staging, _stageGate와 화면 표시를 바꾼다.
        /// </summary>
        private void BeginStage()
        {
            if (_staging) return;
            _staging = true;
            _stageGate = _openGate;
            _stageResetCount = _director.ResetCount;
            ShowContent(false);
            if (Side) _sideBrowser.HideCaption();
        }

        /// <summary>
        /// 합치기 연출, 대화, 결과 글이 끝나면 합치기 전 화면으로 돌아온다. 다시 시작했으면 닫는다.
        /// combining과 messageHeld를 사용하며, _staging, 문 질문, 화면 표시를 바꾼다.
        /// </summary>
        private void TickStage(bool combining, bool messageHeld)
        {
            if (_director.ResetCount != _stageResetCount)
            {
                SetView(View.Closed);
                return;
            }
            if (combining || messageHeld || _director.CurrentMode != EyeMazeDirector.Mode.Gaze) return;
            _staging = false;
            // 합치기 대화 동안 지워진 문 질문을 다시 띄운다.
            if (_view == View.Door && _stageGate != null)
            {
                _director.Inquiry.NoteBlocked(_stageGate);
                _director.Inquiry.ShowGateQuestion(_stageGate.RequiredFlag);
            }
            _index = Mathf.Max(0, ShownCount() - 1);
            if (Side)
            {
                _sideBrowser.Begin();
                SyncSideIndex();
            }
            ShowContent(true);
            Refresh();
            // 문 앞에서 합쳐 문이 요구하는 구슬이 만들어졌으면 이름을 바로 문으로 날려 쓴다.
            if (Side && _view == View.Door && _stageGate != null) UseGateClue(_stageGate);
        }

        /// <summary>
        /// 문이 요구하는 구슬이 합쳐서 만들어져 온전하게 있으면 그 구슬을 문에 쓴다. 옆 이름 방식에서 문 앞에서 합친 뒤 이어서 부른다.
        /// gate(문)와 디렉터의 단서 칸을 사용하며, 쓸 구슬이 있으면 열쇠 사용 상태와 이름 날아가기를 시작하게 한다.
        /// </summary>
        private void UseGateClue(MazeGate gate)
        {
            string flag = gate.RequiredFlag;
            ClueInventory inventory = _director.Inventory;
            if (string.IsNullOrEmpty(flag) || !inventory.IsMade(flag) || !inventory.Clues().Contains(flag) || inventory.NeedsCombining(flag) || inventory.IsConsumed(flag)) return;
            RectTransform rect = _sideBrowser.RectOf(flag);
            if (rect != null) _clueActions.UseClue(flag, rect);
        }

        /// <summary>
        /// 옆 이름에서 고른 단서를 단서 목록의 자리 번호로 옮긴다. 고른 이름이 없으면 그대로 둔다.
        /// _sideBrowser의 고른 단서와 단서 목록을 사용하며, _index를 바꾼다.
        /// </summary>
        private void SyncSideIndex()
        {
            string selected = _sideBrowser.Selected;
            if (selected == null) return;
            IReadOnlyList<string> clues = _director.Inventory.Clues();
            for (int i = 0; i < clues.Count; i++)
                if (clues[i] == selected) _index = i;
        }

        /// <summary>
        /// 구슬 줄, 이름, 설명, 조작 안내를 보이거나 숨긴다. 어둠은 그대로 둔다. 옆 이름에서 고르면 구슬 줄, 이름, 설명, 안내 글은 늘 숨긴다.
        /// show와 _sideBrowser를 사용하며, 해당 오브젝트의 활성 상태를 바꾼다.
        /// </summary>
        private void ShowContent(bool show)
        {
            if (_slots.Length > 0 && _slots[0] != null) _slots[0].parent.gameObject.SetActive(show && !Side);
            // 옆 이름에서 고르면 이름, 설명, 안내 글은 아래 설명 칸에 적으므로 가운데 글은 숨긴다.
            if (_name != null) _name.gameObject.SetActive(show && !Side);
            if (_description != null) _description.gameObject.SetActive(show && !Side);
            if (_keys != null) _keys.gameObject.SetActive(show && !Side);
            _notice.gameObject.SetActive(show && !Side);
        }

        /// <summary>
        /// 합칠 상대를 고르는 동안 든 구슬이 문 화면 위에 보이도록 순서와 조합 바탕을 맞춘다. 옆 이름에서 고르면 늘 미로 UI 아래로 내려 어둠 위에 옆 이름이 보이게 한다.
        /// _view, 조합 상태, _sideBrowser를 사용하며, 캔버스 순서와 조합 화면 바탕 표시를 바꾼다.
        /// </summary>
        private void Layer()
        {
            bool picking = _view != View.Closed && (_staging || _combiner.IsSelecting);
            int order = picking || Side ? _pickingOrder : _order;
            if (_root.activeInHierarchy && _canvas.sortingOrder != order) _canvas.sortingOrder = order;
            if (_combineBackdrop.enabled == picking) _combineBackdrop.enabled = !picking;
            // 옆 이름에서 고를 때는 눈을 어둡게 덮지 않는다.
            if (Side && _dim != null && _dim.enabled) _dim.enabled = false;
        }

        /// <summary>
        /// 마우스를 움직여 구슬 위에 올리면 그 구슬을 고른다.
        /// count와 마우스 자리를 사용하며, _index를 바꾼다.
        /// </summary>
        private void HoverSelect(int count)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || mouse.delta.ReadValue() == Vector2.zero) return;
            Vector2 point = mouse.position.ReadValue();
            // 화면 UI가 16:9 틀 카메라로 그려지므로 캔버스 카메라로 판정
            Camera canvasCamera = _canvas.rootCanvas.worldCamera;
            for (int i = 0; i < count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_slots[i], point, canvasCamera)) _index = i;
        }

        /// <summary>
        /// 살펴보기 안내를 문 위에 보이거나 숨긴다.
        /// gate를 사용하며, null이 아니면 안내의 자리와 글을 바꾸고 보인다.
        /// </summary>
        private void ShowHint(MazeGate gate)
        {
            bool show = gate != null;
            if (_hint.gameObject.activeSelf != show) _hint.gameObject.SetActive(show);
            if (!show) return;
            Vector2 point = _camera.WorldToViewportPoint(gate.WorldCenter);
            _hint.anchorMin = point;
            _hint.anchorMax = point;
            _hint.anchoredPosition = _hintOffset;
            SetText(_hintText, Strings.Get("ui.door_inspect"));
        }

        /// <summary>
        /// 화면에 보일 단서 수를 센다.
        /// 단서 목록과 구슬 자리 수를 사용하며, 개수를 반환한다.
        /// </summary>
        private int ShownCount() => Mathf.Min(_director.Inventory.Clues().Count, _slots.Length);

        /// <summary>
        /// 줄 번호의 단서 플래그를 알려 준다.
        /// i를 사용하며, 플래그를 반환한다.
        /// </summary>
        private string Flag(int i) => _director.Inventory.Clues()[i];

        /// <summary>
        /// 글이 바뀔 때만 넣는다.
        /// label과 value를 사용하며, label의 글을 바꾼다.
        /// </summary>
        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
