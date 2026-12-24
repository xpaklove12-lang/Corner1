using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    public sealed class EvidencePuzzle : MonoBehaviour, IPointerClickHandler, IScrollHandler
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textEnd;
        [SerializeField] private LocalizedString _textLink;
        [SerializeField] private LocalizedString _textContinuePlate;
        [SerializeField] private LocalizedString _textRefractTurn;
        [SerializeField] private LocalizedString _textRefractSides;
        [SerializeField] private LocalizedString _textBriefSecond;
        [SerializeField] private LocalizedString _textBriefAim;
        [SerializeField] private LocalizedString _textBriefWall;

        [Header("빛 연결")]
        [SerializeField] private IrisOverlay _overlay;
        [SerializeField] private IrisScope _scope;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [SerializeField] private PhotoInvestigation _photos;
        [SerializeField] private MemoryGlimpse _glimpse;
        [SerializeField] private TMP_Text _status;

        [Header("조작과 연출 시간")]
        [SerializeField, Min(0.05f)] private float _repeat = 0.24f;
        [SerializeField, Min(0.05f)] private float _turnGlideSeconds = 0.28f;
        [SerializeField, Min(1f)] private float _turnEasePower = 3f;
        [SerializeField, Min(0.1f)] private float _passDelay = 1.4f;
        private IrisDial _dial;
        private int _index;
        private int _held;
        private float _untilRepeat;
        private Vector2 _dragOrigin;
        private float _dragSteps;
        private float _nextAt;
        private bool _dragging;
        private bool _solved;
        private bool _recovering;
        private bool _waitForTurnRelease;
        private int _enabledFrame;
        private bool _received;
        private bool _glimpsed;
        private LocalizedString _guide;

        internal float DialAngle => _dial.ShownTurn(_dial.Selected) * _dial.Step;
        internal int Ring => _dial.Selected + 1;
        internal int PlateCount => _reader.Day.Plates;
        internal int Plate => Mathf.Min(_index + 1, PlateCount);
        internal bool Browsing => _reader.Browsing;
        internal bool CanStartReading => !Browsing && !_reader.Reading && !Finished &&
            (!_solved || (_recovering && _index + 1 < PlateCount));
        internal IrisScope Scope => _scope;
        internal bool InScope => _scope.InScope;
        public bool Finished { get; private set; }

        void OnEnable()
        {
            _enabledFrame = Time.frameCount;
            if (_dial == null) Restart();
        }

        void OnDisable()
        {
            LeaveScope();
            // 확대한 채 컴퓨터로 넘어가면 확대 상태가 먼저 풀리므로 판독 바탕 소리를 여기서도 끈다.
            InvestigationAmbience.CloseScope();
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
            _dial = new IrisDial(_reader.Day.Stages[_index]);
            _held = 0;
            _untilRepeat = 0f;
            _dragging = _solved = _glimpsed = false;
            _guide = _reader.Day.Instructions[_index];
            _status.text = _guide.GetLocalizedString();
            _overlay.Show(_dial);
        }

        /// <summary>현재 판의 고리와 광선을 유지하고 장비의 렌즈로 카메라를 이동한다.</summary>
        internal void EnterScope()
        {
            if (!isActiveAndEnabled || Browsing || _solved || InScope || _enabledFrame == Time.frameCount) return;
            _waitForTurnRelease = GameInputManager.TurnKeysHeld;
            _scope.Open();
            PlayScopeOpen();
        }

        /// <summary>렌즈가 확대되는 소리를 내고 판독 바탕 소리를 깐다. 시신을 찾았는지를 보고, 찾기 전이면 음악도 깐다.</summary>
        internal void PlayScopeOpen()
        {
            GameSound.Play(SoundCue.ScopeOpen);
            InvestigationAmbience.OpenScope(!_reader.SiteFound);
        }

        /// <summary>포인터 입력 data가 왼쪽 클릭이면 사진을 열거나 렌즈를 확대한다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (InScope || OptionsWindow.BlocksInput || data.button != PointerEventData.InputButton.Left) return;
            if (_reader.Reading) _reader.OpenResult();
            else EnterScope();
        }

        /// <summary>확대한 렌즈에서 휠 입력 data의 방향에 따라 고리를 한 칸 돌린다.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (!OptionsWindow.BlocksInput && InScope && data.scrollDelta.y != 0f) Turn(data.scrollDelta.y < 0f ? -1 : 1);
        }

        /// <summary>고리 배치를 유지한 채 드래그를 종료하고 장비 구도로 복귀한다.</summary>
        public void LeaveScope()
        {
            if (!InScope) return;
            _dragging = false;
            _held = 0;
            _scope.Close();
            // 렌즈에서 물러나면 판독 바탕 소리를 줄여 끈다.
            InvestigationAmbience.CloseScope();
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
            if (_scope.IsZooming) return;
            if (InScope && (GameInputManager.EscapePressed || GameInputManager.TogglePhotosPressed))
            {
                if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
                if (_glimpse.Holding) _glimpse.Release();
                else LeaveScope();
                return;
            }
            if (Browsing || GameInputManager.TogglePhotosPressed)
            {
                _dragging = false;
                return;
            }
            if (GameInputManager.ResetPlatePressed && (!_solved || Finished))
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
                    _status.text = _textEnd.GetLocalizedString();
                }
                return;
            }
            if (!InScope)
            {
                if (_enabledFrame != Time.frameCount && GameInputManager.TryEnterScope())
                    EnterScope();
                return;
            }
#if UNITY_EDITOR
            if (GameInputManager.CompletePlatePressed)
            {
                CompletePlate();
                return;
            }
#endif
            ReadInput();
            if (_dial.Turning)
            {
                _dial.Advance(Time.deltaTime, _turnGlideSeconds, _turnEasePower);
                _overlay.Show(_dial);
            }
            if (_dragging || _dial.Turning) return;
            _dial.Settle(true);
            if (_dial.Complete)
            {
                CompletePlate();
                return;
            }
            if (_index == 0) GuideFirstPlate();
            if (_dial.Stage.HasPrism && _dial.Stage.HasDeflector) GuideRefraction();
        }

        /// <summary>현재 판을 완료하고 사진 수신 여부와 대기 시간에 따라 안내 문구와 다음 진행 시점을 설정한다.</summary>
        private void CompletePlate()
        {
            _solved = true;
            GameSound.Play(SoundCue.ScopeSolved);
            // 다시 푸는 판은 이미 받은 사진이라 사진 창을 열지 않는다.
            _received = _reader.Receive(Plate);
            _nextAt = Time.unscaledTime + _passDelay;
            _status.text = (_received ? _textLink : _textContinuePlate).GetLocalizedString();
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
            if (inward != outward) Select(_dial.Selected + (inward ? 1 : -1));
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
                int ring = _dial.RingAt(point.magnitude);
                if (ring < 0) return;
                Select(ring);
                _dragSteps = 0f;
            }
            else if (point.sqrMagnitude > 0.001f && _dragOrigin.sqrMagnitude > 0.001f)
            {
                _dragSteps -= Vector2.SignedAngle(_dragOrigin, point) / _dial.Step;
                int delta = Mathf.RoundToInt(_dragSteps);
                if (delta != 0) Rotate(delta, SoundCue.ScopeRingDrag);
                _dragSteps -= delta;
            }
            _dragOrigin = point;
            _dragging = mouse.leftButton.isPressed;
        }

        /// <summary>프리즘 입사와 양옆 표적의 점등 상태를 읽어 현재 필요한 조작을 안내한다.</summary>
        private void GuideRefraction()
        {
            LocalizedString next = _reader.Day.Instructions[_index];
            if (_dial.Rays[0].Split)
                next = _dial.Lit[0] && _dial.Lit[2] ? _textRefractTurn : _textRefractSides;
            if (next == _guide) return;
            _guide = next;
            _status.text = next.GetLocalizedString();
        }

        /// <summary>첫 판에서 빛의 도달 거리와 표적 상태를 읽고 고리 전환과 가림막 안내를 갱신한다.</summary>
        private void GuideFirstPlate()
        {
            LocalizedString next = _reader.Day.Instructions[0];
            for (int i = 0; i < _dial.RayCount; i++)
            {
                IrisBeamPath ray = _dial.Rays[i];
                if (ray.Target >= 0)
                {
                    next = _dial.Selected == i ? _textBriefSecond : _textBriefAim;
                    break;
                }
                if (ray.End.sqrMagnitude < (IrisDial.GOAL - .01f) * (IrisDial.GOAL - .01f))
                    next = _textBriefWall;
            }
            if (next == _guide) return;
            _guide = next;
            _status.text = _guide.GetLocalizedString();
        }

        /// <summary>선택 키를 누르면 현재 판의 다음 고리로 이동한다.</summary>
        internal void NextRing()
        {
            if (!_solved && !_dragging && !_scope.IsZooming)
            {
                EnterScope();
                Select((_dial.Selected + 1) % _dial.Stage.Layout.RingCount);
            }
        }

        /// <summary>다이얼 회전 방향 direction으로 현재 고리를 한 칸 움직인다.</summary>
        internal void Turn(int direction)
        {
            if (_solved || _dragging || _scope.IsZooming || direction == 0) return;
            EnterScope();
            Rotate(direction, SoundCue.ScopeRingStep);
        }

        /// <summary>현재 판을 초기화하거나 분석이 끝났을 때 첫 판으로 돌아간다. 되돌렸을 때만 되돌리는 소리를 낸다.</summary>
        internal void ResetPlate()
        {
            if (Finished) Restart();
            else if (!_solved) Begin();
            else return;
            GameSound.Play(SoundCue.ScopeReset);
        }

        /// <summary>선택한 고리의 목표 위치에 steps를 더하고 조작 방식에 맞는 고리 회전음 cue를 재생한다.</summary>
        private void Rotate(int steps, SoundCue cue)
        {
            _dial.Turn(steps);
            GameSound.Play(cue);
        }

        /// <summary>ring을 판 범위로 제한하고 선택이 바뀌면 고리 표시와 반복 입력을 초기화한다.</summary>
        private void Select(int ring)
        {
            int previous = _dial.Selected;
            _dial.Select(ring);
            if (_dial.Selected == previous) return;
            _held = 0;
            GameSound.Play(SoundCue.ScopeRingPick);
            _overlay.Show(_dial);
        }
    }
}
