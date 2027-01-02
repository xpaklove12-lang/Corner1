using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    public sealed class EvidencePuzzle : MonoBehaviour, IPointerClickHandler, IScrollHandler
    {
        /// <summary>눈 하나의 판과 판독 진행</summary>
        private sealed class Reading
        {
            internal IrisDial Dial { get; set; }
            internal int Index { get; set; }
            internal bool Solved { get; set; }
            internal bool Recovering { get; set; }
            internal bool Received { get; set; }
            internal bool Glimpsed { get; set; }
            internal bool Finished { get; set; }
            internal bool EyeRead { get; set; }
            internal float NextAt { get; set; }
            internal LocalizedString Status { get; set; }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textEnd;
        [SerializeField] private LocalizedString _textRecover;
        [SerializeField] private LocalizedString _textLink;
        [SerializeField] private LocalizedString _textContinuePlate;

        [Header("빛 연결")]
        [SerializeField] private IrisOverlay _overlay;
        [SerializeField] private IrisScope _scope;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [SerializeField] private PhotoInvestigation _photos;
        [SerializeField] private MemoryGlimpse _glimpse;
        [SerializeField] private RedMessage _message;
        [SerializeField] private TMP_Text _status;

        [Header("조작과 연출 시간")]
        [SerializeField, Min(0.05f)] private float _repeat = 0.24f;
        [SerializeField, Min(0.05f)] private float _turnGlideSeconds = 0.28f;
        [SerializeField, Min(1f)] private float _turnEasePower = 3f;
        [SerializeField, Min(0.1f)] private float _passDelay = 1.4f;
        // 사진을 받는 판이 풀린 뒤 기억이 시작되기까지의 시간. 빛이 동공으로 들어갈 때 화면이 어두워지게 맞춘다
        [SerializeField, Min(0.1f)] private float _memoryDelay = 0.68f;
        // 고리가 이보다 빠르게(초당 칸 수) 도는 동안에는 표적이 새로 켜지지 않는다
        [SerializeField, Min(0.5f)] private float _litSpeedLimit = 5f;
        // 고리를 잡고 있는 동안 나는 표적 확인음의 크기 배율
        [SerializeField, Range(0f, 1f)] private float _heldChimeVolume = 0.6f;
        private readonly CaseStates<Reading> _readings = new CaseStates<Reading>();
        private int _held;
        private float _untilRepeat;
        private Vector2 _dragOrigin;
        private float _dragSteps;
        private bool _dragging;
        private bool _waitForTurnRelease;
        private int _enabledFrame;

        private Reading Now => _readings.Of(_reader.Day);
        internal float DialAngle => Now.Dial.ShownTurn(Now.Dial.Selected) * Now.Dial.Step;
        internal int Ring => Now.Dial.Selected + 1;
        internal int PlateCount => _reader.Day.Plates;
        internal int Plate => Mathf.Min(Now.Index + 1, PlateCount);
        internal bool Browsing => _reader.Browsing;
        internal bool CanStartReading => !Browsing && !_reader.Reading &&
            (!Now.Solved || Now.Recovering || Finished || !Now.Received);
        internal IrisScope Scope => _scope;
        internal bool InScope => _scope.InScope;
        /// <summary>렌즈를 확대했거나 기억이 떠오르는 중이라 눈을 바꿀 수 없는지</summary>
        internal bool Busy => InScope || _scope.IsZooming || _glimpse.IsPlaying;
        public bool Finished => Now.Finished;
        /// <summary>지금 눈이 퍼즐로 바뀌는 연출을 이미 보았는지</summary>
        internal bool EyeRead => Now.EyeRead;
        /// <summary>판을 풀어 사진을 받았고 아직 기억이 시작되지 않았는지</summary>
        internal bool AwaitingMemory => Now.Solved && Now.Received && !Now.Glimpsed && !Now.Recovering;

        void Awake() => Loc.LanguageChanged += RefreshStatus;

        void OnDestroy() => Loc.LanguageChanged -= RefreshStatus;

        void OnEnable()
        {
            _enabledFrame = Time.frameCount;
            if (Now.Dial == null) Restart();
        }

        void OnDisable()
        {
            if (AwaitingMemory) _glimpse.RestoreSound();
            DropMessage();
            LeaveScope();
            // 확대한 채 컴퓨터로 넘어가면 확대 상태가 먼저 풀리므로 판독 바탕 소리를 여기서도 끈다.
            InvestigationAmbience.CloseScope();
            // 광경을 보다가 컴퓨터를 열면 광경이 화면을 가린 채 남지 않게 지운다.
            if (_glimpse && _glimpse.IsPlaying) _glimpse.Stop();
        }

        /// <summary>첫 판에서 시작하도록 수사 진행 상태와 그림을 초기화한다.</summary>
        public void Restart()
        {
            Now.Finished = false;
            Now.Recovering = false;
            Now.Index = 0;
            Begin();
        }

        /// <summary>판독을 시작할 때 수신 기록을 확인해 닫힌 조리개 뒤에 첫 판 또는 사진 확인 뒤의 다음 판을 준비한다.</summary>
        internal void PrepareReading()
        {
            if (Now.Dial == null || Finished || (Now.Solved && Now.Index + 1 >= PlateCount)) Restart();
            else if (Now.Solved) AdvancePlate();
        }

        /// <summary>지금 눈이 퍼즐로 바뀌는 연출을 끝까지 보았다고 적어 다시 나오지 않게 한다.</summary>
        internal void MarkRead() => Now.EyeRead = true;

        /// <summary>확인한 사진의 판 번호를 넘기고 다음 판을 준비하거나 마지막 판의 종료 상태를 기록한다.</summary>
        private void AdvancePlate()
        {
            Now.Recovering = false;
            if (++Now.Index < PlateCount) Begin();
            else
            {
                LeaveScope();
                Now.Finished = true;
                SetStatus(_textEnd);
            }
        }

        /// <summary>바꾼 눈의 판을 돌려 둔 그대로 렌즈에 보여 준다. 처음 보는 눈이면 첫 판부터 준비한다.</summary>
        internal void ShowCase()
        {
            _held = 0;
            _dragging = false;
            if (Now.Dial == null) Restart();
            else _overlay.Show(Now.Dial);
            RefreshStatus();
        }

        /// <summary>현재 눈의 판독 여부와 저장한 단계 문구를 읽어 장비의 안내를 현재 언어로 표시한다.</summary>
        private void RefreshStatus()
        {
            LocalizedString status = _reader.Reading ? _textRecover : Now.Status;
            // 첫 판을 준비하기 전에는 표시할 안내가 없다.
            if (status != null) _status.text = status.GetLocalizedString();
        }

        /// <summary>안내 문구 key를 지금 보는 눈의 안내로 기억하고 표시한다.</summary>
        private void SetStatus(LocalizedString key)
        {
            Now.Status = key;
            _status.text = key.GetLocalizedString();
        }

        /// <summary>현재 판의 배치를 읽어 조작 상태와 안내 문구를 되돌린다.</summary>
        private void Begin()
        {
            Now.Dial = new IrisDial(_reader.Day.Stages[Now.Index]);
            _held = 0;
            _untilRepeat = 0f;
            _dragging = Now.Solved = Now.Glimpsed = false;
            SetStatus(_reader.Day.Instructions[Now.Index]);
            _overlay.Show(Now.Dial);
        }

        /// <summary>현재 판의 고리와 광선을 유지하고 장비의 렌즈로 카메라를 이동한다.</summary>
        internal void EnterScope()
        {
            if (!isActiveAndEnabled || Browsing || Now.Solved || InScope || _enabledFrame == Time.frameCount) return;
            _waitForTurnRelease = GameInputManager.TurnKeysHeld;
            _scope.Open();
            // 고리와 날이 움직이지 않는 확대에는 확대 길이에 맞춘 소리를 낸다.
            PlayScopeOpen(SoundCue.ScopeZoom);
        }

        /// <summary>렌즈로 들어가는 소리 cue를 내고 판독 바탕 소리를 깐다. 시신을 찾았는지를 보고, 찾기 전이면 음악도 깐다.</summary>
        internal void PlayScopeOpen(SoundCue cue)
        {
            GameSound.Play(cue);
            InvestigationAmbience.OpenScope(!_reader.SiteFound);
        }

        /// <summary>포인터 입력 data가 왼쪽 클릭이면 사진을 열거나 렌즈를 확대한다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (OptionsWindow.BlocksInput || data.button != PointerEventData.InputButton.Left) return;
            if (_message.Playing) _message.Continue();
            if (InScope) return;
            if (_reader.Reading) _reader.OpenResult();
            else EnterScope();
        }

        /// <summary>확대한 렌즈에서 휠 입력 data의 방향에 따라 고리를 한 칸 돌린다.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (!OptionsWindow.BlocksInput && InScope && data.scrollDelta.y != 0f) Turn(data.scrollDelta.y < 0f ? -1 : 1);
        }

        /// <summary>고리 배치를 유지한 채 드래그를 종료하고 장비 구도로 복귀한다. 막 푼 판의 기억이 끝나기 전에는 떠나지 않는다.</summary>
        public void LeaveScope()
        {
            if (!InScope) return;
            // 키나 단추로 기억을 건너뛰지 못하게 막는다. 장비 조작이 꺼지며 불릴 때는 그대로 물러난다.
            if (isActiveAndEnabled && (AwaitingMemory || _glimpse.Holding)) return;
            _dragging = false;
            _held = 0;
            _scope.Close();
            // 렌즈에서 물러나면 판독 바탕 소리를 줄여 끈다.
            InvestigationAmbience.CloseScope();
        }

        /// <summary>붉은 글을 진행하고 확인 키를 누르면 넘긴다. 글이 다 사라지면 글을 비우고 가라앉힌 소리를 되돌린다.</summary>
        private void ShowMessage()
        {
#if UNITY_EDITOR
            if (GameInputManager.TryConsumeConfirm())
            {
                DropMessage();
                return;
            }
#endif
            if (!_message.Playing) _message.Begin();
            else if (GameInputManager.TryConsumeConfirm()) _message.Continue();
            _message.Advance(Time.unscaledDeltaTime);
            if (!_message.Done) return;
            _message.Clear();
            _glimpse.RestoreSound();
        }

        /// <summary>다 본 광경을 숫자로 거두기 시작한다. 붉은 글이 기다리면 깔리는 소리를 함께 가라앉힌다.</summary>
        private void PutAwayGlimpse()
        {
            if (_glimpse.Returning) return;
            _glimpse.ReturnToLens();
            if (_message.Active) _message.Quiet();
        }

        /// <summary>기다리거나 나오던 붉은 글이 있으면 비우고, 앞뒤로 이어지던 광경과 가라앉힌 소리를 되돌린다.</summary>
        private void DropMessage()
        {
            if (!_message.Active) return;
            _message.Clear();
            // 씬이 닫히는 중이면 광경이 먼저 없어졌을 수 있다.
            if (_glimpse) _glimpse.Stop();
            if (_glimpse) _glimpse.RestoreSound();
        }

        /// <summary>방금 받은 사진을 렌즈 안에 떠올려 볼 곳을 차례로 보여 주고 조사 글을 적는다. 렌즈를 떠난 뒤면 사진 창에서 읽게 건너뛴다.</summary>
        private void Glimpse()
        {
            Now.Glimpsed = true;
            if (!InScope) return;
            _route.Project(_glimpse.Photo, Plate - 1);
            _glimpse.Play(_photos.SurveyOf(Plate - 1), _photos.LooksOf(Plate - 1), Plate == 1, _message.Active);
        }

        /// <summary>
        /// 사진을 받고 기억을 다 보기 전에 컴퓨터로 가면 남은 기억을 건너뛰고 사진 창에서 이어서 읽게 한다.
        /// 지금 판의 수신 상태를 사용하며, 기억을 본 것으로 적고 판독 대기 상태로 바꾼다.
        /// </summary>
        internal void PassToComputer()
        {
            if (!Now.Solved || !Now.Received || Now.Recovering || Finished) return;
            if (AwaitingMemory) _glimpse.RestoreSound();
            DropMessage();
            Now.Glimpsed = Now.Recovering = true;
            _reader.Arrive();
        }

#if UNITY_EDITOR
        internal bool CanDebugPlate => isActiveAndEnabled && InScope && !_scope.IsZooming &&
            !Browsing && !Now.Solved && !OptionsWindow.Showing;

        /// <summary>판독 중 앞 판의 사진을 받고 plate번째 판을 준비한다. complete가 참이면 해당 판의 정답 연출을 시작한다.</summary>
        internal void JumpToPlate(int plate, bool complete)
        {
            if (!CanDebugPlate || plate < Plate || plate > PlateCount) return;
            if (plate > Plate)
            {
                for (int previous = Plate; previous < plate; previous++)
                    _reader.Receive(previous);
                Now.Index = plate - 1;
                Begin();
            }
            if (complete) CompletePlate();
        }
#endif

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            if (_scope.IsZooming) return;
            if (InScope && (GameInputManager.EscapePressed || GameInputManager.TogglePhotosPressed))
            {
                if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
                // 붉은 글이 있으면 기억과 글이 모두 끝날 때까지, 없으면 숫자가 다 흩어질 때까지 렌즈에 머문다.
                if (_message.Playing) _message.Continue();
                else if (_glimpse.Holding) _glimpse.Continue();
                else if (!_message.Active && !_glimpse.IsPlaying) LeaveScope();
                return;
            }
            if (Browsing || GameInputManager.TogglePhotosPressed)
            {
                _dragging = false;
                return;
            }
            if (GameInputManager.ResetPlatePressed && (!Now.Solved || Finished))
            {
                ResetPlate();
                return;
            }
            if (Now.Solved)
            {
                if (Finished) return;
#if UNITY_EDITOR
                if (AwaitingMemory && InScope && GameInputManager.TryConsumeConfirm())
                {
                    Now.Glimpsed = true;
                    Now.NextAt = Time.unscaledTime;
                    _glimpse.RestoreSound();
                }
#endif
                // 빛이 모이는 동안 방 소리도 함께 가라앉힌다.
                if (AwaitingMemory && InScope && _overlay.Gathering) _glimpse.QuietEarly(_overlay.GatherSeconds);
                if (Time.unscaledTime < Now.NextAt) return;
                if (Now.Received && !Now.Recovering)
                {
                    if (!Now.Glimpsed) Glimpse();
                    if (_glimpse.Holding) return;
                    // 숫자가 다 흩어져 눈만 남은 뒤에 붉은 글을 보이거나 컴퓨터로 옮겨 간다.
                    if (_glimpse.IsPlaying)
                    {
                        PutAwayGlimpse();
                        return;
                    }
                    if (_message.Active)
                    {
                        ShowMessage();
                        if (_message.Active) return;
                    }
                    LeaveScope();
                    Now.Recovering = true;
                    _reader.Begin();
                }
                if (_reader.Reading) return;
                AdvancePlate();
                return;
            }
            if (!InScope)
            {
                if (_enabledFrame != Time.frameCount && GameInputManager.TryEnterScope())
                    EnterScope();
                return;
            }
            ReadInput();
            if (Now.Dial.Turning)
            {
                Now.Dial.Advance(Time.deltaTime, _turnGlideSeconds, _turnEasePower, _litSpeedLimit);
                _overlay.Show(Now.Dial);
            }
            // 고리를 잡고 있는 동안에는 빛이 표적에 닿는 순간마다 확인음만 내고 완성은 놓은 뒤에 판정한다.
            if (_dragging) Now.Dial.Touch(_heldChimeVolume);
            if (_dragging || Now.Dial.Turning) return;
            Now.Dial.Settle(true);
            if (Now.Dial.Complete)
            {
                CompletePlate();
                return;
            }
        }

        /// <summary>현재 판을 완료하고 사진 수신 여부와 대기 시간에 따라 안내 문구와 다음 진행 시점을 설정한다.</summary>
        private void CompletePlate()
        {
            Now.Solved = true;
            Now.Dial.Solve();
            GameSound.Play(SoundCue.ScopeSolved);
            // 다시 푸는 판은 이미 받은 사진이라 사진 창을 열지 않는다.
            Now.Received = _reader.Receive(Plate);
            // 눈마다 마지막 사진을 처음 받았을 때만 사진을 본 뒤에 붉은 글이 나온다.
            if (Now.Received && Plate == PlateCount) _message.Prepare(_reader.RedMessage);
            // 기억이 이어지는 판만 맞춘 빛을 동공으로 모은다.
            if (Now.Received) Now.Dial.Gather();
            Now.NextAt = Time.unscaledTime + (Now.Received ? _memoryDelay : _passDelay);
            SetStatus(Now.Received ? _textLink : _textContinuePlate);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            _held = 0;
            _dragging = false;
        }

        /// <summary>마우스 드래그를 먼저 처리하고 키보드 입력으로 고리 선택과 방향별 연속 회전을 갱신한다.</summary>
        private void ReadInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || _dragging))
            {
                Drag(mouse);
                return;
            }
            if (_waitForTurnRelease)
            {
                _waitForTurnRelease = GameInputManager.TurnKeysHeld;
                if (_waitForTurnRelease) return;
            }
            bool inward = GameInputManager.SelectInnerPressed;
            bool outward = GameInputManager.SelectOuterPressed;
            if (inward != outward) Select(Now.Dial.Selected + (inward ? 1 : -1));
            bool left = GameInputManager.TurnLeft;
            bool right = GameInputManager.TurnRight;
            int direction = left == right ? 0 : right ? 1 : -1;
            _untilRepeat -= Time.deltaTime;
            if (direction != 0 && (_held != direction || _untilRepeat <= 0f))
            {
                Turn(direction);
                _untilRepeat = _repeat;
            }
            _held = direction;
        }

        /// <summary>화면 포인터 screen을 표시 중인 고리의 중심과 반지름 기준으로 바꿔 반환한다.</summary>
        private Vector2 BoardPoint(Vector2 screen)
        {
            RectTransform board = (RectTransform)_overlay.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screen, board.GetComponentInParent<Canvas>().worldCamera, out Vector2 local);
            return (local - board.rect.center) / _overlay.Radius;
        }

        /// <summary>mouse를 누른 고리를 고정하고 직전 포인터와의 부호 있는 각도를 누적해 반 칸을 넘을 때마다 회전한다.</summary>
        private void Drag(Mouse mouse)
        {
            Vector2 point = BoardPoint(mouse.position.ReadValue());
            if (mouse.leftButton.wasPressedThisFrame)
            {
                int ring = Now.Dial.RingAt(point.magnitude);
                if (ring < 0) return;
                Select(ring);
                _dragSteps = 0f;
            }
            else if (point.sqrMagnitude > 0.001f && _dragOrigin.sqrMagnitude > 0.001f)
            {
                _dragSteps -= Vector2.SignedAngle(_dragOrigin, point) / Now.Dial.Step;
                int delta = Mathf.RoundToInt(_dragSteps);
                if (delta != 0) Rotate(delta, SoundCue.ScopeRingDrag);
                _dragSteps -= delta;
            }
            _dragOrigin = point;
            _dragging = mouse.leftButton.isPressed;
        }

        /// <summary>선택 키를 누르면 현재 판의 다음 고리로 이동한다.</summary>
        internal void NextRing()
        {
            if (!Now.Solved && !_dragging && !_scope.IsZooming)
            {
                EnterScope();
                Select((Now.Dial.Selected + 1) % Now.Dial.Stage.Layout.RingCount);
            }
        }

        /// <summary>다이얼 회전 방향 direction으로 현재 고리를 한 칸 움직인다.</summary>
        internal void Turn(int direction)
        {
            if (Now.Solved || _dragging || _scope.IsZooming || direction == 0) return;
            EnterScope();
            Rotate(direction, SoundCue.ScopeRingStep);
        }

        /// <summary>현재 판을 초기화하거나 분석이 끝났을 때 첫 판으로 돌아간다. 되돌렸을 때만 되돌리는 소리를 낸다.</summary>
        internal void ResetPlate()
        {
            if (Finished) Restart();
            else if (!Now.Solved) Begin();
            else return;
            GameSound.Play(SoundCue.ScopeReset);
        }

        /// <summary>선택한 고리의 목표 위치에 steps를 더하고 조작 방식에 맞는 고리 회전음 cue를 재생한다.</summary>
        private void Rotate(int steps, SoundCue cue)
        {
            Now.Dial.Turn(steps);
            GameSound.Play(cue);
        }

        /// <summary>ring을 판 범위로 제한하고 선택이 바뀌면 고리 표시와 반복 입력을 초기화한다.</summary>
        private void Select(int ring)
        {
            int previous = Now.Dial.Selected;
            Now.Dial.Select(ring);
            if (Now.Dial.Selected == previous) return;
            _held = 0;
            GameSound.Play(SoundCue.ScopeRingPick);
            _overlay.Show(Now.Dial);
        }
    }
}
