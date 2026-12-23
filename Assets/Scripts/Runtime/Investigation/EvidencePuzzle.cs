using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    public sealed class EvidencePuzzle : MonoBehaviour, IPointerClickHandler
    {
        private const int PLATES_PER_VICTIM = 2;

        [Header("빛 연결")]
        [SerializeField] private IrisBeamStage[] _stages;
        [SerializeField] private IrisOverlay _overlay;
        [SerializeField] private IrisScope _scope;
        [SerializeField] private EvidenceReader _reader;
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
        private string _guide;
        private bool[] _wasLit;
        private int _splitCount;
        private int _bendCount;

        internal float DialAngle => _dial.ShownTurn(_dial.Selected) * _dial.Step;
        internal int Ring => _dial.Selected + 1;
        internal int StageNumber => Mathf.Min(_index + 1, _stages.Length);
        internal int Victim => (StageNumber - 1) / PLATES_PER_VICTIM + 1;
        internal int Plate => (StageNumber - 1) % PLATES_PER_VICTIM + 1;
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
            // 새 판의 처음 빛 상태는 소리 없이 기억만 한다.
            _wasLit = new bool[_dial.Lit.Length];
            NoteBeams(true);
            _remaining = 0f;
            _heldUntil = 0f;
            _dragging = _solved = false;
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
            // 판독 화면이 열리는 소리를 낸다.
            GameSound.Play(SoundCue.ScopeOpen);
            // 판독 화면이 열려 있는 동안 장비 소리를 깔고 방 소리를 줄인다. 범행지를 넘기기 전이면 음악도 깐다.
            InvestigationAmbience.OpenScope(!_reader.Dispatched);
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
            // 판독 화면이 닫히면 장비 소리를 줄여 끄고 방 소리를 되돌린다.
            InvestigationAmbience.CloseScope();
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            if (InScope && keys != null && (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame))
            {
                LeaveScope();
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
                if (Plate < PLATES_PER_VICTIM)
                {
                    _index++;
                    Begin();
                    return;
                }
                if (!_recovering)
                {
                    LeaveScope();
                    _recovering = true;
                    _reader.Begin(Victim - 1);
                }
                if (_reader.Reading) return;
                _recovering = false;
                if (++_index < _stages.Length) Begin();
                else
                {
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
                {
                    _dial.Rotate(Mathf.Round(_dial.ShownTurn(_dial.Selected)) - _dial.ShownTurn(_dial.Selected));
                    // 고리가 칸에 멈춘 자리에서만 빛의 변화를 소리로 알린다.
                    NoteBeams(false);
                }
                _overlay.Show(_dial);
                _scope.Refresh(_dial);
                return;
            }
            if (_dragging) return;
            if (_dial.Complete)
            {
                _solved = true;
                // 판이 완성된 소리를 낸다.
                GameSound.Play(SoundCue.ScopeSolved);
                bool complete = Plate == PLATES_PER_VICTIM;
                if (complete) _reader.Receive(Victim - 1);
                _nextAt = Time.unscaledTime + _passDelay;
                _status.text = Strings.Get(complete ? "case.link" : "case.continuePlate");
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
            StartStep(left ? -1f : 1f);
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
            StartStep(direction);
        }

        /// <summary>현재 판을 초기화하거나 분석이 끝났을 때 첫 판으로 돌아간다. 되돌렸을 때만 되돌리는 소리를 낸다.</summary>
        internal void ResetPlate()
        {
            if (Finished) Restart();
            else if (!_solved) Begin();
            else return;
            GameSound.Play(SoundCue.ScopeReset);
        }

        /// <summary>현재 선택에서 direction만큼 이동해 안쪽 또는 바깥쪽 고리를 강조한다. 고른 고리가 바뀌면 고르는 소리를 낸다.</summary>
        private void Select(int direction)
        {
            int before = _dial.Selected;
            _dial.Select(_dial.Selected + direction);
            if (_dial.Selected != before) GameSound.Play(SoundCue.ScopeRingPick);
            _heldUntil = 0f;
            _overlay.Show(_dial);
            _scope.Refresh(_dial);
        }

        /// <summary>관측부 중심에서의 상대 거리 radius로 고리를 선택하고 조작 가능 여부를 반환한다. 고른 고리가 바뀌면 고르는 소리를 낸다.</summary>
        internal bool Pick(float radius)
        {
            int before = _dial.Selected;
            if (_solved || _remaining != 0f || !_dial.Pick(radius)) return false;
            if (_dial.Selected != before) GameSound.Play(SoundCue.ScopeRingPick);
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
            // 드래그는 칸 단위로만 돌므로 돌 때마다 고리 소리와 빛의 변화를 알린다.
            // 빠르게 끌 때만 부드러운 소리로 이어지도록 끌기 전용 신호로 낸다.
            GameSound.Play(SoundCue.ScopeRingDrag);
            NoteBeams(false);
            _overlay.Show(_dial);
            _scope.Refresh(_dial);
            return steps * _dial.Step;
        }

        /// <summary>드래그 상태를 해제해 다음 프레임에 완성 판정을 허용한다.</summary>
        internal void EndDrag() => _dragging = false;

        /// <summary>
        /// 고른 고리를 direction 방향으로 한 칸 돌리기 시작하고 고리 소리를 낸다.
        /// direction을 사용하며, 남은 회전량을 _remaining에 저장한다.
        /// </summary>
        private void StartStep(float direction)
        {
            _remaining = direction;
            GameSound.Play(SoundCue.ScopeRingStep);
        }

        /// <summary>
        /// 고리가 멈춘 자리의 빛 상태를 앞 상태와 견주어 새로 켜진 표적, 프리즘에 닿은 빛, 화살표 벽에서 꺾인 빛의 소리를 낸다.
        /// silent가 true면 소리 없이 기억만 맞춘다. 견준 상태를 _wasLit, _splitCount, _bendCount에 저장한다.
        /// </summary>
        private void NoteBeams(bool silent)
        {
            bool lit = false;
            for (int i = 0; i < _wasLit.Length; i++)
            {
                lit |= _dial.Lit[i] && !_wasLit[i];
                _wasLit[i] = _dial.Lit[i];
            }
            int split = 0;
            int bend = 0;
            for (int i = 0; i < _dial.RayCount; i++)
            {
                if (_dial.Rays[i].Split) split++;
                if (_dial.Rays[i].Bend.HasValue) bend++;
            }
            if (!silent)
            {
                if (split > _splitCount) GameSound.Play(SoundCue.ScopePrismSplit);
                if (bend > _bendCount) GameSound.Play(SoundCue.ScopeDeflect);
                if (lit) GameSound.Play(SoundCue.ScopeTargetLit);
            }
            _splitCount = split;
            _bendCount = bend;
        }
    }
}
