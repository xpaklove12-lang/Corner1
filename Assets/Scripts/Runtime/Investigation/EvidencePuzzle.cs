using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    public sealed class EvidencePuzzle : MonoBehaviour, IPointerClickHandler
    {
        [Header("빛 연결")]
        [SerializeField] private IrisBeamStage[] _stages;
        [Tooltip("이번 사건에서 푸는 판 수. 한 판에 사진 한 장을 받으며 나머지 판은 열리지 않는다")]
        [SerializeField, Min(1)] private int _plates = 3;
        [SerializeField] private IrisOverlay _overlay;
        [SerializeField] private IrisScope _scope;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [SerializeField] private PhotoInvestigation _photos;
        [SerializeField] private MemoryGlimpse _glimpse;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private string[] _instructions;

        [Header("조작과 연출 시간")]
        [SerializeField, Min(0.05f)] private float _repeat = 0.24f;
        [SerializeField, Min(0.05f)] private float _turnSeconds = 0.12f;
        [SerializeField, Min(0.1f)] private float _passDelay = 1.4f;
        private IrisDial _dial;
        private int _index;
        private float _remaining;
        private float _heldUntil;
        private float _nextAt;
        private bool _dragging;
        private bool _solved;
        private bool _recovering;
        private bool _received;
        private bool _glimpsed;
        private string _guide;

        internal float DialAngle => _dial.ShownTurn(_dial.Selected) * _dial.Step;
        internal int Ring => _dial.Selected + 1;
        internal int PlateCount => Mathf.Min(_stages.Length, _plates);
        internal int Plate => Mathf.Min(_index + 1, PlateCount);
        internal bool Browsing => _reader.Browsing;
        internal bool InScope => _scope.gameObject.activeSelf;
        internal string Hint => _status.text;
        public bool Finished { get; private set; }

        void OnEnable()
        {
            if (_dial == null) Restart();
        }

        void OnDisable()
        {
            LeaveScope();
            // 광경을 보다가 컴퓨터를 열면 광경이 화면을 가린 채 남지 않게 지운다.
            if (_glimpse.Holding) _glimpse.Stop();
        }

        /// <summary>첫 판에서 시작하도록 수사 진행 상태와 그림을 초기화한다.</summary>
        public void Restart()
        {
            Finished = false;
            _index = 0;
            Begin();
        }

        /// <summary>현재 판의 배치를 읽어 조작 상태와 안내 문구를 되돌린다.</summary>
        private void Begin()
        {
            _dial = new IrisDial(_stages[_index]);
            _remaining = 0f;
            _heldUntil = 0f;
            _dragging = _solved = _glimpsed = false;
            _guide = _instructions[_index];
            _status.text = Strings.Get(_guide);
            _overlay.Show(_dial);
            if (InScope) _scope.Open(_dial);
            else EnterScope();
        }

        /// <summary>조작 중인 판의 고리와 광선을 전체 화면 관측부에 연결한다.</summary>
        internal void EnterScope()
        {
            if (!isActiveAndEnabled || Browsing || _solved || InScope) return;
            _scope.Open(_dial);
        }

        /// <summary>렌즈를 누른 포인터 입력으로 진행 중인 판을 전체 화면에 연다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (_reader.Reading) _reader.OpenResult();
            else EnterScope();
        }

        /// <summary>고리 배치를 유지한 채 전체 화면과 드래그를 종료하고 책상으로 복귀한다.</summary>
        public void LeaveScope()
        {
            _dragging = false;
            _heldUntil = 0f;
            _scope.gameObject.SetActive(false);
        }

        /// <summary>방금 받은 사진을 렌즈 안에 떠올리고 그때의 마음의 소리와 조사 글을 보여 준다. 렌즈를 떠난 뒤면 사진 창에서 읽게 건너뛴다.</summary>
        private void Glimpse()
        {
            _glimpsed = true;
            if (!InScope) return;
            _route.Project(_glimpse.Photo, Plate - 1);
            _glimpse.Play(_photos.VoiceOf(Plate - 1), _photos.SurveyOf(Plate - 1));
        }

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            Keyboard keys = Keyboard.current;
            if (InScope && keys != null && (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame))
            {
                if (keys.escapeKey.wasPressedThisFrame) OptionsWindow.ConsumeEscape();
                if (_glimpse.Holding) _glimpse.Release();
                else LeaveScope();
                return;
            }
            if (Browsing || (keys != null && keys.tabKey.wasPressedThisFrame))
            {
                _dragging = false;
                return;
            }
            if (keys != null && keys.rKey.wasPressedThisFrame && (!_solved || Finished))
            {
                ResetPlate();
                return;
            }
            if (_solved)
            {
                if (Finished || Time.unscaledTime < _nextAt) return;
                if (_received && !_recovering)
                {
                    if (!_glimpsed) Glimpse();
                    if (_glimpse.Holding) return;
                    LeaveScope();
                    _recovering = true;
                    _reader.Begin();
                    if (_glimpse.IsPlaying) _glimpse.Land(_route.PhotoArea);
                }
                if (_reader.Reading) return;
                _recovering = false;
                if (++_index < PlateCount) Begin();
                else
                {
                    LeaveScope();
                    Finished = true;
                    _status.text = Strings.Get("case.end");
                }
                return;
            }
            if (!InScope && keys != null && (keys.enterKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame ||
                keys.sKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame ||
                keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame ||
                keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame))
                EnterScope();
            if (_remaining != 0f)
            {
                float next = Mathf.MoveTowards(_remaining, 0f, Time.unscaledDeltaTime / _turnSeconds);
                _dial.Rotate(_remaining - next);
                _remaining = next;
                if (_remaining == 0f)
                    _dial.Rotate(Mathf.Round(_dial.ShownTurn(_dial.Selected)) - _dial.ShownTurn(_dial.Selected));
                _overlay.Show(_dial);
                _scope.Refresh(_dial);
                return;
            }
            if (_dragging) return;
            if (_dial.Complete)
            {
                _solved = true;
                // 다시 푸는 판은 이미 받은 사진이라 사진 창을 열지 않는다.
                _received = _reader.Receive(Plate);
                _nextAt = Time.unscaledTime + _passDelay;
                _status.text = Strings.Get(_received ? "case.link" : "case.continuePlate");
                return;
            }
            if (_index == 0) GuideFirstPlate();
            if (_dial.Stage.HasPrism && _dial.Stage.HasDeflector) GuideRefraction();
            if (keys == null) return;
            if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) Select(1);
            if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) Select(-1);
            bool left = keys.aKey.isPressed || keys.leftArrowKey.isPressed || keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame;
            bool right = keys.dKey.isPressed || keys.rightArrowKey.isPressed || keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame;
            if (left == right)
            {
                _heldUntil = 0f;
                return;
            }
            if (Time.unscaledTime < _heldUntil) return;
            _remaining = left ? -1f : 1f;
            _heldUntil = Time.unscaledTime + _repeat;
        }

        /// <summary>프리즘 입사와 양옆 표적의 점등 상태를 읽어 현재 필요한 조작을 안내한다.</summary>
        private void GuideRefraction()
        {
            string next = _instructions[_index];
            if (_dial.Rays[0].Split)
                next = _dial.Lit[0] && _dial.Lit[2] ? "case.refract.turn" : "case.refract.sides";
            if (next == _guide) return;
            _guide = next;
            _status.text = Strings.Get(next);
        }

        /// <summary>첫 판에서 빛의 도달 거리와 표적 상태를 읽고 고리 전환과 가림막 안내를 갱신한다.</summary>
        private void GuideFirstPlate()
        {
            string next = _instructions[0];
            for (int i = 0; i < _dial.RayCount; i++)
            {
                IrisBeamPath ray = _dial.Rays[i];
                if (ray.Target >= 0)
                {
                    next = _dial.Selected == i ? "case.brief.second" : "case.brief.aim";
                    break;
                }
                if (ray.End.sqrMagnitude < (IrisDial.GOAL - .01f) * (IrisDial.GOAL - .01f))
                    next = "case.brief.wall";
            }
            if (next == _guide) return;
            _guide = next;
            _status.text = Strings.Get(_guide);
        }

        /// <summary>선택 키를 누르면 현재 판의 다음 고리로 이동한다.</summary>
        internal void NextRing()
        {
            if (!_solved && !_dragging && _remaining == 0f)
            {
                EnterScope();
                Select(_dial.Selected + 1 == _dial.Stage.Layout.RingCount ? -_dial.Selected : 1);
            }
        }

        /// <summary>다이얼 회전 방향 direction으로 현재 고리를 한 칸 움직인다.</summary>
        internal void Turn(int direction)
        {
            if (_solved || _dragging || _remaining != 0f) return;
            EnterScope();
            _remaining = direction;
        }

        /// <summary>현재 판을 초기화하거나 분석이 끝났을 때 첫 판으로 돌아간다.</summary>
        internal void ResetPlate()
        {
            if (Finished) Restart();
            else if (!_solved) Begin();
        }

        /// <summary>현재 선택에서 direction만큼 이동해 안쪽 또는 바깥쪽 고리를 강조한다.</summary>
        private void Select(int direction)
        {
            _dial.Select(_dial.Selected + direction);
            _heldUntil = 0f;
            _overlay.Show(_dial);
            _scope.Refresh(_dial);
        }

        /// <summary>관측부 중심에서의 상대 거리 radius로 고리를 선택하고 조작 가능 여부를 반환한다.</summary>
        internal bool Pick(float radius)
        {
            if (_solved || _remaining != 0f || !_dial.Pick(radius)) return false;
            _overlay.Show(_dial);
            _scope.Refresh(_dial);
            return true;
        }

        /// <summary>드래그한 각도 degrees를 고리의 칸 수로 바꾸어 반영하고 실제로 돌린 각도를 반환한다.</summary>
        internal float Drag(float degrees)
        {
            if (_solved || _remaining != 0f) return 0f;
            _dragging = true;
            int steps = Mathf.RoundToInt(degrees / _dial.Step);
            if (steps == 0) return 0f;
            _dial.Rotate(steps);
            _overlay.Show(_dial);
            _scope.Refresh(_dial);
            return steps * _dial.Step;
        }

        /// <summary>드래그 상태를 해제해 다음 프레임에 완성 판정을 허용한다.</summary>
        internal void EndDrag() => _dragging = false;
    }
}
