using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 눈 깜빡임과, 깜빡이는 사이 미로가 돌거나 벽이 바뀌는 연출을 맡는다.
    /// 파편을 읽은 뒤 벽이 바뀌는 연출도 같은 벽 변화 설정으로 여기서 진행한다.
    /// </summary>
    public class EyeMazeBlink : MonoBehaviour
    {
        // 기본 후보를 F6 자물쇠 맞춤으로 지정
        private const int DEFAULT_PRESET_INDEX = 1;

        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;

        [Header("눈 깜빡임")]
        [Tooltip("들여다보는 동안 몇 초마다 눈을 깜빡이는지 (0이면 깜빡이지 않음)")]
        [SerializeField] private float _blinkInterval = 8f;
        [Tooltip("깜빡임 연출 후보 목록. 쓸 후보는 아래 번호로 고른다")]
        [SerializeField] private BlinkTurnPreset[] _blinkPresets = CreateDefaultPresets();
        [Tooltip("시간 경과 깜빡임에 쓸 후보 번호 (0부터). 0은 F5 벽 바뀜, 1은 F6 회전")]
        [SerializeField] private int _blinkPresetIndex = DEFAULT_PRESET_INDEX;
        [SerializeField] private MazeWallChangeEffect _wallChange = new MazeWallChangeEffect();
        [SerializeField, Range(0f, 1f)] private float _blinkAmount;
        [Tooltip("깜빡임 한 번에 미로가 도는 최소 칸 수")]
        [SerializeField] private int _blinkTurnMinSectors = 1;
        [Tooltip("깜빡임 한 번에 미로가 도는 최대 칸 수")]
        [SerializeField] private int _blinkTurnMaxSectors = 2;
        [Tooltip("처음 방향에서 벗어날 수 있는 최대 각도(도). 넘게 되면 반대로 돈다")]
        [SerializeField] private float _blinkTurnLimitDeg = 45f;
        [Tooltip("눈을 뜬 직후 이동 입력을 받지 않는 시간(초)")]
        [SerializeField] private float _blinkRecoverSeconds = 0.2f;
        // 평소 깜빡임 소리 시점 값 추가. 경련 끝 꾹 감기와 같은 소리라 가장 큰 순간도 같다
        [Tooltip("평소 깜빡임 소리가 시작해서 가장 커질 때까지의 초. 가장 큰 순간이 눈이 다 감기는 순간에 오도록 그만큼 먼저 낸다")]
        [SerializeField, Min(0f)] private float _blinkSoundPeakSeconds = 0.052f;

        private float _blinkPhase = -1f;
        // 이번 깜빡임에서 감기는 소리를 아직 내지 않았는지 기억하도록 추가
        private bool _blinkSoundPending;
        // 이번 깜빡임에서 맵 바뀌는 소리를 아직 내지 않았는지 기억하도록 추가
        private bool _rippleSoundPending;
        private float _blinkElapsed;
        // 미로 누적 회전각과 이번 깜빡임의 회전량
        private float _mazeTurnDeg;
        private float _blinkTurnFrom;
        private float _blinkTurnDelta;
        // 화면 회전 진행 상태와 재생 중인 후보, 층 목록
        private bool _blinkTurning;
        private MazeLayer[] _blinkLayers = Array.Empty<MazeLayer>();
        private BlinkTurnPreset _activePreset;
        private float _blinkOpenFrom;
        // 경련으로 반쯤 내려온 눈꺼풀에서 이어 감을 때의 시작 높이
        private float _blinkCloseFrom;
        // 눈을 뜬 직후 입력 유예 시간
        private float _blinkRecoverT;
        // 파편을 읽은 뒤의 벽 변화 연출 경과 시간(음수면 재생 중 아님)
        private float _respawnEffectT = -1f;

        [Header("깊이 미로 회전")]
        [Tooltip("깊이 미로가 깜빡임 뒤 한 덩어리로 돌 때 목표를 지나치는 정도. 이번 회전량에 대한 비율 (0이면 지나치지 않음). 가속했다가 감속하며 이만큼 지나친 자리에서 멈춘 뒤 제자리에 맞물린다")]
        [SerializeField, Range(0f, 0.5f)] private float _lockOvershoot = 0.2f;
        [Tooltip("목표를 지나친 뒤 제자리로 돌아오는 데 쓰는 회전 시간의 몫 (0.05~0.5)")]
        [SerializeField, Range(0.05f, 0.5f)] private float _lockSettleShare = 0.22f;
        [Tooltip("목표를 지나칠 때까지 가속했다가 감속하는 정도. 1이면 고른 속도로 돌고, 클수록 출발과 멈춤은 느리고 가운데는 빠르다")]
        [SerializeField, Range(1f, 4f)] private float _turnEasePower = 2f;

        /// <summary>눈꺼풀이 닫힌 정도 (0~1). 문을 연 뒤의 경련도 이 값을 바꾼다.</summary>
        public float Amount { get => _blinkAmount; set => _blinkAmount = value; }
        /// <summary>눈을 감았다 뜨는 중인지</summary>
        public bool IsPlaying => _blinkPhase >= 0f;
        /// <summary>눈을 뜬 직후라 아직 움직일 수 없는지</summary>
        public bool IsRecovering => _blinkRecoverT > 0f;
        /// <summary>파편을 읽은 뒤의 벽 변화 연출 중인지</summary>
        public bool IsRespawnPlaying => _respawnEffectT >= 0f;
        /// <summary>벽 변화 연출(깜빡임이나 파편을 읽은 뒤)이 재생 중인지</summary>
        public bool IsWallChangePlaying => _wallChange.IsPlaying;

        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;
        // 깊이 미로는 층을 넘나드는 미로 하나라 보이는 깊이 전체가 한 덩어리로 돈다
        private bool TurnsAsOne => Maze != null && Maze.DepthMode;

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 눈 깜빡임을 시작한다. 이미 깜빡이는 중이거나 후보가 없으면 시작하지 않는다. 이번 연출 후보와 미로가 돌 칸 수, 방향을 정한다.
        /// 후보 목록, 칸 수 범위, _blinkTurnLimitDeg를 사용하며, 깜빡임 단계와 재생 후보, 이번 회전량을 바꾸고 시작했으면 true를 반환한다.
        /// </summary>
        public bool Begin()
        {
            // 칸 단위로 돌고 처음 방향에서 제한 각도를 넘으면 반대로 돈다.
            if (_blinkPhase >= 0f || _blinkPresets.Length == 0) return false;
            // 깜빡임이 시작되면 파편을 읽은 뒤의 벽 변화 연출을 정리한다.
            StopRespawnEffect();
            // 깜빡임이 끝날 때까지 시작할 때 고른 후보를 유지한다.
            _activePreset = _blinkPresets[Mathf.Clamp(_blinkPresetIndex, 0, _blinkPresets.Length - 1)];
            _blinkOpenFrom = Mathf.Max(0.01f, _activePreset.CloseSeconds) + Mathf.Max(0.01f, _activePreset.HoldSeconds);
            _blinkPhase = 0f;
            // 평소 깜빡임은 다 뜬 눈에서 감기 시작함
            _blinkCloseFrom = 0f;
            // 평소 깜빡임에서만 감기는 소리를 내도록 추가
            _blinkSoundPending = true;
            // 벽이 바뀌는 후보면 눈을 뜨기 시작할 때 맵 바뀌는 소리를 낸다.
            _rippleSoundPending = _activePreset.ChangeKind != BlinkChangeKind.Rotate;
            _blinkTurnFrom = _mazeTurnDeg;
            float sectorDeg = Maze != null ? Maze.SectorDeg : 0f;
            int sectors = UnityEngine.Random.Range(_blinkTurnMinSectors, _blinkTurnMaxSectors + 1);
            float direction = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _blinkTurnDelta = direction * sectors * sectorDeg;
            if (Mathf.Abs(_mazeTurnDeg + _blinkTurnDelta) > _blinkTurnLimitDeg + 0.01f) _blinkTurnDelta = -_blinkTurnDelta;
            return true;
        }

        /// <summary>
        /// 경련이 끝난 눈을 지금 눈꺼풀 높이에서 꾹 감기 시작한다. 감긴 순간 시선의 층을 뺀 벽을 새로 만들고, 뜰 때 preset의 연출로 바뀌는 모습을 보인다. 미로는 돌지 않는다.
        /// preset과 지금 눈꺼풀 값을 사용하며, 재생 후보, 깜빡임 단계, 감기 시작 높이, 이번 회전량을 바꾼다.
        /// </summary>
        public void BeginFromCurrentLid(BlinkTurnPreset preset)
        {
            StopRespawnEffect();
            _activePreset = preset;
            _blinkOpenFrom = Mathf.Max(0.01f, _activePreset.CloseSeconds) + Mathf.Max(0.01f, _activePreset.HoldSeconds);
            _blinkPhase = 0f;
            _blinkCloseFrom = _blinkAmount;
            _blinkTurnFrom = _mazeTurnDeg;
            _blinkTurnDelta = 0f;
            // 경련 끝 감기는 꾹 감는 소리를 따로 내므로 깜빡임 소리는 내지 않도록 추가
            _blinkSoundPending = false;
            // 경련 끝에 벽이 바뀌는 깜빡임이면 눈을 뜨기 시작할 때 맵 바뀌는 소리를 내도록 추가
            _rippleSoundPending = preset.ChangeKind != BlinkChangeKind.Rotate;
        }

        /// <summary>
        /// 들여다본 시간을 쌓아 깜빡임 간격마다 눈을 깜빡인다. 깊이 옵션을 켠 미로는 지금 깊이에 정한 간격이 있으면 그 간격을 쓴다.
        /// dt, _blinkInterval, 지금 깊이의 모양을 사용하며, _blinkElapsed와 깜빡임 단계를 바꾸고 깜빡임을 시작했으면 true를 반환한다.
        /// </summary>
        public bool TickInterval(float dt)
        {
            MazeDepthLook look = Maze != null ? Maze.CurrentLook : null;
            float interval = look != null && look.BlinkSeconds > 0f ? look.BlinkSeconds : _blinkInterval;
            // 깜빡임이 끝난 뒤부터 다음 깜빡임 시간을 셈
            if (interval <= 0f || _blinkPhase >= 0f) return false;
            _blinkElapsed += dt;
            if (_blinkElapsed < interval) return false;
            _blinkElapsed -= interval;
            return Begin();
        }

        /// <summary>
        /// 다음 깜빡임까지의 시간을 처음부터 센다.
        /// 입력값은 없으며, _blinkElapsed를 바꾼다.
        /// </summary>
        public void RestartInterval()
        {
            _blinkElapsed = 0f;
        }

        /// <summary>
        /// 눈을 뜬 직후의 입력 유예 시간을 dt만큼 줄인다.
        /// dt를 사용하며, _blinkRecoverT를 바꾼다.
        /// </summary>
        public void TickRecover(float dt)
        {
            if (_blinkRecoverT > 0f) _blinkRecoverT -= dt;
        }

        /// <summary>
        /// 눈을 뜬 직후의 입력 유예를 바로 끝낸다.
        /// 입력값은 없으며, _blinkRecoverT를 바꾼다.
        /// </summary>
        public void EndRecover()
        {
            _blinkRecoverT = 0f;
        }

        /// <summary>
        /// 경련에서 이어 감던 눈꺼풀 시작 높이를 지워 다음 깜빡임이 다 뜬 눈에서 감기게 한다.
        /// 입력값은 없으며, _blinkCloseFrom을 바꾼다.
        /// </summary>
        public void ClearCloseFrom()
        {
            _blinkCloseFrom = 0f;
        }

        /// <summary>
        /// 깜빡임과 화면 회전, 벽 변화 연출, 미로 회전각을 처음 상태로 되돌린다.
        /// 입력값은 없으며, 깜빡임 상태, 층과 시선의 표시 각도, 미로 회전, _wallChange의 연출 상태를 바꾼다.
        /// </summary>
        public void ResetState()
        {
            _blinkAmount = 0f;
            _blinkPhase = -1f;
            _blinkElapsed = 0f;
            // 처음부터 다시 할 때 아직 내지 않은 깜빡임 소리를 내지 않고, 이미 난 깜빡임 소리도 끄도록 추가
            _blinkSoundPending = false;
            GameSound.Stop(SoundCue.EyeBlink);
            // 처음부터 다시 할 때 맵 바뀌는 소리도 내지 않고 끄도록 추가
            _rippleSoundPending = false;
            GameSound.Stop(SoundCue.MazeRipple);
            // 진행 중인 화면 회전 각도를 바로 지움
            ClearVisual();
            // 진행 중인 벽 변화 연출을 바로 정리
            _wallChange.Finish();
            _respawnEffectT = -1f;
            // 깜빡임으로 돌아간 미로를 원래 각도로 복원
            SetMazeTurn(0f);
            _blinkRecoverT = 0f;
        }

        /// <summary>
        /// 파편을 읽은 뒤 벽을 새로 만들기 전에, 깜빡임이나 다른 벽 변화 연출과 겹치지 않으면 옛 벽을 잔상으로 남긴다.
        /// keepLayer(벽을 그대로 둘 층)를 사용하며, _wallChange의 잔상을 바꾸고 연출을 보일지 반환한다.
        /// </summary>
        public bool CaptureRespawn(int keepLayer)
        {
            bool animate = Application.isPlaying && _blinkPhase < 0f && !_wallChange.IsPlaying;
            if (animate) _wallChange.Capture(Maze, keepLayer);
            return animate;
        }

        /// <summary>
        /// 벽을 새로 만든 뒤 파편을 읽은 뒤의 벽 변화 연출을 시작하고, 동공 파문이 퍼지기 시작하는 이 순간 맵 바뀌는 소리를 낸다.
        /// 입력값은 없으며, _wallChange의 연출 상태와 _respawnEffectT를 바꾼다.
        /// </summary>
        public void StartRespawnEffect()
        {
            _wallChange.Begin();
            _wallChange.Tick(0f);
            _respawnEffectT = 0f;
            // 파편을 읽은 뒤의 벽 변화도 문을 연 뒤와 같은 파문이라 맵 바뀌는 소리를 내도록 추가
            GameSound.Play(SoundCue.MazeRipple);
        }

        /// <summary>
        /// 파편을 읽은 뒤의 벽 변화 연출을 한 프레임 진행하고, 연출 시간이 지나면 정리한다.
        /// dt와 _wallChange.Duration을 사용하며, _respawnEffectT와 파문, 잔상, 새 벽의 표시값을 바꾼다.
        /// </summary>
        public void TickRespawnEffect(float dt)
        {
            if (_respawnEffectT < 0f) return;
            _respawnEffectT += dt;
            if (_respawnEffectT < _wallChange.Duration) { _wallChange.Tick(_respawnEffectT); return; }
            StopRespawnEffect();
        }

        /// <summary>
        /// 파편을 읽은 뒤의 벽 변화 연출을 바로 정리한다. 재생 중이 아니면 아무것도 하지 않는다.
        /// _respawnEffectT를 사용하며, _respawnEffectT와 _wallChange의 연출 상태를 바꾼다.
        /// </summary>
        public void StopRespawnEffect()
        {
            if (_respawnEffectT < 0f) return;
            _respawnEffectT = -1f;
            _wallChange.Finish();
        }

        /// <summary>
        /// 깜빡임을 한 프레임 진행한다. 구간 경계에서 시간을 멈춰 눈을 뜨기 전에 화면 회전이나 벽 변화 연출이 시작되지 않게 한다.
        /// dt와 깜빡임 시간 설정을 사용하며, _blinkPhase(경과 초), _blinkAmount, 미로 회전각, 화면 회전 각도, 벽과 벽 변화 연출을 바꾼다.
        /// 평소 깜빡임이면 소리의 가장 큰 순간이 눈이 다 감기는 순간에 오도록 깜빡임 소리를 내고 _blinkSoundPending을 끈다.
        /// 경련 끝 벽 변화면 눈을 뜨기 시작해 동공 파문이 퍼지는 순간 맵 바뀌는 소리를 내고 _rippleSoundPending을 끈다.
        /// 깜빡이는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void Advance(float dt)
        {
            if (_blinkPhase < 0f) return;
            // 감긴 채 머문 뒤 눈을 뜨면서 재생 중인 후보대로 화면 회전을 진행한다.
            BlinkTurnPreset preset = _activePreset;
            float close = Mathf.Max(0.01f, preset.CloseSeconds);
            float open = Mathf.Max(0.01f, preset.OpenSeconds);
            float turn = Mathf.Max(0.01f, preset.TurnSeconds);
            // 깊이 미로는 층 사이 시간차 없이 한 덩어리로 돈다
            float delay = preset.LayerOrder == BlinkLayerOrder.Together || TurnsAsOne ? 0f : Mathf.Max(0f, preset.LayerDelaySeconds);
            float openFrom = _blinkOpenFrom;
            // 회전이 아닌 후보는 벽 변화 연출을 재생한다.
            bool changesWalls = preset.ChangeKind != BlinkChangeKind.Rotate;

            float prev = _blinkPhase;
            float next = prev + dt;
            if (prev < close) next = Mathf.Min(next, close);
            else if (prev < openFrom) next = Mathf.Min(next, openFrom);
            _blinkPhase = next;

            // 소리의 가장 큰 순간이 눈이 다 감기는 순간에 오도록 감기 끝보다 조금 먼저 깜빡임 소리를 내도록 추가
            if (_blinkSoundPending && next >= close - _blinkSoundPeakSeconds)
            {
                _blinkSoundPending = false;
                GameSound.Play(SoundCue.EyeBlink);
            }

            if (prev < close && next >= close)
            {
                // 후보 종류에 따라 벽 교체 또는 회전을 확정
                if (changesWalls) CommitWallChange();
                else CommitRotation();
            }
            // 경련 끝 벽 변화에서 눈을 뜨기 시작해 동공 파문이 퍼지는 순간 맵 바뀌는 소리를 내도록 추가
            if (_rippleSoundPending && next >= openFrom + _wallChange.StartDelay)
            {
                _rippleSoundPending = false;
                if (_wallChange.IsPlaying) GameSound.Play(SoundCue.MazeRipple);
            }
            // 눈을 뜨기 시작한 뒤 후보의 출발 지연만큼 늦게 회전을 시작
            float startDelay = Mathf.Max(0f, preset.TurnStartDelaySeconds);
            if (_blinkTurning) ApplyVisual(next - openFrom - startDelay, turn, delay);
            // 이번 프레임에 첫 층이 회전을 출발하면 고리 도는 소리를 낸다.
            if (_blinkTurning) PlayLayerTurns(prev - openFrom - startDelay, next - openFrom - startDelay);
            if (_wallChange.IsPlaying) _wallChange.Tick(next - openFrom);

            // 경련으로 반쯤 내려온 눈꺼풀에서도 이어서 감기도록 시작 높이를 둠
            if (next < close) _blinkAmount = Mathf.Lerp(_blinkCloseFrom, 1f, Mathf.SmoothStep(0f, 1f, next / close));
            else if (next <= openFrom) _blinkAmount = 1f;
            else _blinkAmount = 1f - Mathf.SmoothStep(0f, 1f, (next - openFrom) / open);

            // 벽 변화 후보는 연출 길이가 끝날 때까지 깜빡임을 이어 간다.
            // 회전 후보의 전체 길이에 출발 지연을 포함
            float effectTotal = changesWalls ? _wallChange.Duration : startDelay + turn + delay * Mathf.Max(0, _blinkLayers.Length - 1);
            if (next < openFrom + Mathf.Max(open, effectTotal)) return;
            _blinkRecoverT = _blinkRecoverSeconds;
            _blinkPhase = -1f;
            _blinkAmount = 0f;
            ClearVisual();
            _wallChange.Finish();
            // 문을 연 뒤의 미로 변화가 끝나면 문이 열렸다고 알리고 깜빡임 시간을 처음부터 셈
            if (_context.DoorFx.ChangePending) _context.DoorFx.FinishChange();
        }

        /// <summary>
        /// 눈이 완전히 감긴 순간 길을 새로 만들고 벽 변화 연출을 준비한다. 깊이 미로는 지금 깊이 전체가, 그 밖에는 시선의 층을 뺀 층이 바뀐다.
        /// 시선의 층과, 문을 연 뒤라면 방금 연 문의 고리와 칸을 사용하며, 미로의 벽과 _wallChange의 연출 상태를 바꾼다.
        /// </summary>
        private void CommitWallChange()
        {
            EyeMazeDoorFx door = _context.DoorFx;
            // 문을 연 뒤 다가간 채 감긴 화면은 어두운 이 순간 원래 크기와 자리로 돌림
            if (door.ChangePending) door.EndZoom();
            // 깊이 미로는 시선의 층까지 바뀌므로 시선을 지금 칸 가운데에 세운다.
            if (Maze.DepthMode) _context.SettleGaze();
            int keepLayer = Maze.DepthMode ? -1 : Maze.LayerOfRing(Cursor.Ring);
            _wallChange.Capture(Maze, keepLayer);
            // 문을 연 뒤의 미로 변화에서는 방금 연 문을 같은 자리에 둠
            int gateRing = door.ChangePending ? door.GateRing : -1;
            Maze.ChangeWalls(UnityEngine.Random.Range(1, 999999), keepLayer, gateRing, door.GateSector);
            _wallChange.Begin();
        }

        /// <summary>
        /// 눈이 완전히 감긴 순간 미로를 시선과 함께 최종 각도로 확정하고 화면 회전을 준비한다.
        /// 이번 회전량과 미로의 층 목록을 사용하며, 미로의 회전각, _blinkLayers, _blinkTurning을 바꾼다.
        /// </summary>
        private void CommitRotation()
        {
            // 판정 각도는 눈이 감긴 순간 한 번에 확정한다.
            SetMazeTurn(_blinkTurnFrom + _blinkTurnDelta);
            // 깊이 옵션을 켠 미로에서는 보이는 깊이의 층만 돌아 보인다. 한 덩어리로 돌 때는 시간차 없이 함께 돈다.
            _blinkLayers = Maze != null ? Maze.LayersInDepth : Array.Empty<MazeLayer>();
            // 동공 둘레 벽과 문도 한 덩어리로 같이 돌도록 그 벽을 가진 층을 더함
            if (TurnsAsOne) _blinkLayers = WithPupilBoundary(_blinkLayers);
            _blinkTurning = true;
        }

        /// <summary>
        /// 지금 깊이의 층 목록에 동공 둘레 벽과 문을 가진 바로 안쪽 층을 더한다. 그 벽은 다음 깊이의 첫 층에 들어 있어, 빠지면 눈이 감긴 순간 혼자 최종 각도로 튄다.
        /// layers(지금 깊이의 층)와 미로의 층 목록을 사용하며, 안쪽 층을 더한 배열을 반환한다. 안쪽 층이 없으면 layers를 그대로 반환한다.
        /// </summary>
        private MazeLayer[] WithPupilBoundary(MazeLayer[] layers)
        {
            int last = -1;
            foreach (MazeLayer layer in layers) last = Mathf.Max(last, layer.Index);
            foreach (MazeLayer layer in Maze.Layers)
            {
                if (layer.Index != last + 1) continue;
                var result = new MazeLayer[layers.Length + 1];
                layers.CopyTo(result, 0);
                result[layers.Length] = layer;
                return result;
            }
            return layers;
        }

        /// <summary>
        /// 층과 시선의 화면 표시 각도를 후보의 곡선에 맞춰 줄이고, 층이 도는 동안 벽과 문을 옅게 한다. 후보의 층 순서대로 시간차를 둔다.
        /// 깊이 미로가 한 덩어리로 돌 때는 시간차(delay 0)와 번갈아 돌기 없이, 후보 곡선 대신 목표를 지나쳤다 맞물리는 곡선(DepthTurnProgress)을 쓴다.
        /// elapsed(회전이 출발한 뒤 지난 초), turn(층 하나의 회전 시간), delay(층 사이 시간차)를 사용하며, 층과 시선의 BlinkVisualDeg, 벽과 문의 표시 투명도를 바꾼다.
        /// </summary>
        private void ApplyVisual(float elapsed, float turn, float delay)
        {
            int cursorLayer = Maze != null && Cursor != null ? Maze.LayerOfRing(Cursor.Ring) : -1;
            for (int i = 0; i < _blinkLayers.Length; i++)
            {
                MazeLayer layer = _blinkLayers[i];
                float timeRatio = Mathf.Clamp01((elapsed - delay * i) / turn);
                float progress = TurnsAsOne ? DepthTurnProgress(timeRatio) : _activePreset.Curve.Evaluate(timeRatio);
                // 깊이 미로는 번갈아 반대쪽에서 돌지 않는다
                float side = _activePreset.AlternateLayers && !TurnsAsOne && layer.Index % 2 == 1 ? -1f : 1f;
                float degrees = -_blinkTurnDelta * side * (1f - progress);
                layer.BlinkVisualDeg = degrees;
                // 층이 도는 동안 벽과 문이 옅어졌다가 멈추면서 선명해짐
                layer.SetWallVisualAlpha(1f - _activePreset.WallFadeAmount * Mathf.Sin(timeRatio * Mathf.PI));
                if (layer.Index == cursorLayer) Cursor.BlinkVisualDeg = degrees;
            }
        }

        /// <summary>
        /// 깊이 미로가 한 덩어리로 돌 때 지난 시간 비율 t에 따른 회전 진행도를 계산한다. 가속했다가 감속하며 목표를 지나친 자리에서 멈춘 뒤, 제자리로 돌아와 맞물린다.
        /// t(0~1), _lockOvershoot, _lockSettleShare, _turnEasePower를 사용하며, 진행도(1이 목표)를 반환한다.
        /// </summary>
        private float DepthTurnProgress(float t)
        {
            float main = 1f - _lockSettleShare;
            if (t < main) return (1f + _lockOvershoot) * EaseInOut(t / main, _turnEasePower);
            float settle = Mathf.SmoothStep(0f, 1f, (t - main) / _lockSettleShare);
            return 1f + _lockOvershoot * (1f - settle);
        }

        /// <summary>
        /// 0~1 구간을 앞 절반은 가속, 뒤 절반은 감속하며 진행한다.
        /// x(0~1)와 power(1이면 고른 속도, 클수록 가운데가 빠름)를 사용하며, 진행도(0~1)를 반환한다.
        /// </summary>
        private static float EaseInOut(float x, float power)
        {
            x = Mathf.Clamp01(x);
            return x < 0.5f ? 0.5f * Mathf.Pow(2f * x, power) : 1f - 0.5f * Mathf.Pow(2f - 2f * x, power);
        }

        /// <summary>
        /// 회전이 출발한 뒤 지난 시간이 이번 프레임에 첫 층의 출발 시각을 지났으면 고리 도는 소리를 한 번 낸다. 미로가 돌지 않는 깜빡임에서는 내지 않는다.
        /// from과 to(회전이 출발한 뒤 지난 초의 지난 프레임 값과 이번 값), _blinkLayers, _blinkTurnDelta를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private void PlayLayerTurns(float from, float to)
        {
            if (Mathf.Approximately(_blinkTurnDelta, 0f) || _blinkLayers.Length == 0) return;
            // 고리 소리는 첫 층이 출발할 때 한 번만 낸다(소리 하나가 세 층의 회전을 덮음).
            if (from < 0f && to >= 0f) GameSound.Play(SoundCue.RingTurn);
        }

        /// <summary>
        /// 층과 시선의 화면 표시 각도와 벽과 문의 표시 투명도를 지우고 화면 회전을 끝낸다.
        /// _blinkLayers를 사용하며, 층과 시선의 BlinkVisualDeg, 벽과 문의 표시 투명도, _blinkTurning을 바꾼다.
        /// </summary>
        private void ClearVisual()
        {
            _blinkTurning = false;
            // 깜빡임이 끝나거나 초기화될 때 벽과 문의 표시 투명도를 복원
            foreach (MazeLayer layer in _blinkLayers)
            {
                layer.BlinkVisualDeg = 0f;
                layer.SetWallVisualAlpha(1f);
            }
            if (Cursor != null) Cursor.BlinkVisualDeg = 0f;
        }

        /// <summary>
        /// 미로의 깜빡임 회전각을 지정한 값으로 맞춘다. 씬에 저장된 기본 각도는 그대로 두고 차이만큼만 돌린다.
        /// degrees를 사용하며, 미로 Transform의 회전과 _mazeTurnDeg를 바꾼다.
        /// </summary>
        private void SetMazeTurn(float degrees)
        {
            if (Maze == null || Mathf.Approximately(degrees, _mazeTurnDeg)) return;
            Maze.transform.Rotate(0f, 0f, degrees - _mazeTurnDeg, Space.Self);
            _mazeTurnDeg = degrees;
        }

        /// <summary>
        /// 기본 연출 후보 2종을 만든다.
        /// 입력값은 없으며, F5와 F6 순서의 후보 배열을 반환한다.
        /// </summary>
        private static BlinkTurnPreset[] CreateDefaultPresets()
        {
            // 남긴 후보를 F5 동공 파문, F6 자물쇠 맞춤으로 구성
            return new[]
            {
                new BlinkTurnPreset("F5 동공 파문", 0.4f, 0.08f, 0.55f, 1f, 0f, BlinkLayerOrder.Together, false, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), BlinkChangeKind.PupilRipple),
                // F6 후보에 회전 출발 지연과 벽 옅어짐 값 추가
                new BlinkTurnPreset("F6 자물쇠 맞춤", 0.4f, 0.08f, 0.55f, 1f, 0.12f, BlinkLayerOrder.OuterFirst, true, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), turnStartDelaySeconds: 0.2f, wallFadeAmount: 0.9f),
            };
        }
    }
}
