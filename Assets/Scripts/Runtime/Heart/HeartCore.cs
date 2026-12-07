using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 심장부 대면의 차례를 맡는다. 공격 버티기와 말 고르기를 번갈아 하고, 다 거치면 가장 반짝이는 파편을 내놓는다.
    /// 상대의 말과 선택지는 대사 파일에서 계기가 heart:1, heart:2처럼 적힌 장면을 쓰고, 선택지가 켜는 플래그로 다음 공격을 정한다.
    /// </summary>
    [RequireComponent(typeof(HeartAttacks), typeof(HeartWallBreak))]
    public class HeartCore : MonoBehaviour
    {
        private enum Phase { Off, Attack, Talk, Done }

        private const string TRIGGER_PREFIX = "heart:";
        private const int CIRCLE_SEGMENTS = 64;

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;

        [Header("선택에 따른 다음 공격")]
        [Tooltip("다가가는 말이 켜는 플래그")]
        [SerializeField] private string _waveFlag = "fac_heart_near";
        [Tooltip("캐묻는 말이 켜는 플래그")]
        [SerializeField] private string _aimedFlag = "fac_heart_press";
        [Tooltip("덮어 주는 말이 켜는 플래그")]
        [SerializeField] private string _closingFlag = "fac_heart_cover";

        [Header("판")]
        [Tooltip("판 반지름. 홍채(미로 바깥 원)를 덮는 크기")]
        [SerializeField] private float _radius = 3.1f;
        [Tooltip("판 가운데에서 본 시선의 출발 자리")]
        [SerializeField] private Vector2 _startPosition = new Vector2(0f, -1.9f);
        [Tooltip("한 차례의 공격을 버텨야 하는 시간(초)")]
        [SerializeField] private float _attackSeconds = 11f;
        [Tooltip("공격에 닿아 있는 동안 초마다 줄어드는 체력 (전체 체력 1)")]
        [SerializeField] private float _damagePerSecond = 1.5f;
        [SerializeField] private float _shakeSeconds = 0.25f;
        [SerializeField] private float _shakeDistance = 0.08f;
        [Tooltip("시선이 이보다 빠르게 움직이면 움직이는 중으로 본다 (파란·주황 고리 판정)")]
        [SerializeField] private float _movingSpeed = 0.3f;

        [Header("그림")]
        [Tooltip("판 위에 덧씌우는 색. 투명도를 올리면 뒤의 눈과 미로를 이 색으로 덮는다")]
        [SerializeField] private Color _backColor = new Color(0.05f, 0.02f, 0.04f, 0f);
        [SerializeField] private Color _rimColor = new Color(0.9f, 0.9f, 0.95f, 0.9f);
        [SerializeField] private Color _hitColor = new Color(1f, 0.3f, 0.3f, 1f);
        [Tooltip("판 바탕을 그리는 순서. 시선 점보다 아래여야 한다")]
        [SerializeField] private int _backSortingOrder = 11;

        private HeartAttacks _attacks;
        private HeartWallBreak _wallBreak;
        private Phase _phase;
        private HeartAttacks.Pattern _pattern;
        private int _round;
        private float _hp;
        private float _time;
        private Vector2 _lastGaze;
        private float _shakeT;
        private int _resetCount;
        private Transform _root;
        private LineRenderer _back;
        private LineRenderer _rim;
        private LineRenderer _hpBack;
        private LineRenderer _hpFill;

        void Awake()
        {
            _attacks = GetComponent<HeartAttacks>();
            _wallBreak = GetComponent<HeartWallBreak>();
        }

        void Update()
        {
            if (_phase == Phase.Off) return;
            // 처음부터 다시 했거나 엔딩이 시작되면 판을 걷는다.
            if (_director.ResetCount != _resetCount || _director.CurrentMode == EyeMazeDirector.Mode.Ending)
            {
                Close(Phase.Off);
                return;
            }
            if (_phase == Phase.Done || !_director.AcceptInput || ModalInput.Blocks(Modal.Encounter)) return;
            // 대화 칸에 글이 남아 있거나 말을 고르는 중이면 판을 멈춘다.
            if (_director.CurrentMode != EyeMazeDirector.Mode.Gaze || _director.Judge.TextHoldsMaze) return;
            // 벽이 다 부서진 뒤에 공격을 시작한다.
            if (_wallBreak.IsPlaying) return;
            if (_phase == Phase.Talk) AfterTalk();
            else TickAttack(Time.deltaTime);
        }

        /// <summary>
        /// 시선이 가장 반짝이는 파편에 닿으려 할 때 대면을 시작한다.
        /// 대사 파일의 첫 심장부 장면과 지금 차례를 사용하며, 대면이 이 닿음을 가져가면 true를 반환하고 판을 연다.
        /// 장면이 없거나 대면을 이미 마쳤으면 false를 반환한다.
        /// </summary>
        public bool TryBegin()
        {
            if (_phase != Phase.Off && _director.ResetCount != _resetCount) Close(Phase.Off);
            if (_phase == Phase.Done) return false;
            if (_phase != Phase.Off) return true;
            if (FindScene(0) == null) return false;

            _resetCount = _director.ResetCount;
            _director.Ending.EnterAbyss();
            _director.Judge.SetHeartFighting(true);
            _wallBreak.Break(_director.Maze);
            GameSound.Play(SoundCue.GateDust);
            _director.Movement.ArenaRadius = _radius;
            if (_director.Core != null) _director.Core.gameObject.SetActive(false);
            Open();
            _round = 0;
            StartRound(HeartAttacks.Pattern.Opening);
            return true;
        }

        /// <summary>
        /// 한 차례의 공격을 처음부터 시작한다.
        /// pattern을 사용하며, 단계, 시간, 체력, 시선 위치, 공격 목록을 바꾼다.
        /// </summary>
        private void StartRound(HeartAttacks.Pattern pattern)
        {
            _phase = Phase.Attack;
            _pattern = pattern;
            _time = 0f;
            _hp = 1f;
            _shakeT = 0f;
            _attacks.Clear();
            GazeCursor cursor = _director.Cursor;
            cursor.Visible = true;
            cursor.Radius = _startPosition.magnitude;
            cursor.Angle = Mathf.Repeat(Mathf.Atan2(_startPosition.y, _startPosition.x) * Mathf.Rad2Deg, 360f);
            _lastGaze = cursor.LocalPos;
            Draw();
        }

        /// <summary>
        /// 공격을 한 프레임 진행한다. 체력이 다 줄면 그 차례를 다시 하고, 끝까지 버티면 말 고르기로 넘어간다.
        /// dt와 시선 위치를 사용하며, 시간, 체력, 흔들림, 단계를 바꾼다.
        /// </summary>
        private void TickAttack(float dt)
        {
            if (dt <= 0f) return;
            _time += dt;
            _shakeT -= dt;
            Vector2 gaze = _director.Cursor.LocalPos;
            bool moving = (gaze - _lastGaze).magnitude / dt > _movingSpeed;
            _lastGaze = gaze;
            if (_attacks.Tick(_pattern, dt, gaze, moving, _radius, _root, _director.Maze.LineMaterial))
            {
                // 새로 닿기 시작할 때만 소리를 낸다.
                if (_shakeT <= 0f) GameSound.Play(SoundCue.OrbWrong);
                _shakeT = _shakeSeconds;
                _hp -= _damagePerSecond * dt;
                if (_hp <= 0f)
                {
                    StartRound(_pattern);
                    return;
                }
            }
            Draw();
            if (_time >= _attackSeconds) StartTalk();
        }

        /// <summary>
        /// 공격을 걷고 이번 차례의 장면으로 말 고르기를 시작한다.
        /// 차례 번호를 사용하며, 선택 플래그를 끄고 대화 장면과 단계를 바꾼다.
        /// </summary>
        private void StartTalk()
        {
            _phase = Phase.Talk;
            _attacks.Clear();
            _shakeT = 0f;
            Draw();
            Flags.Set(_waveFlag, false);
            Flags.Set(_aimedFlag, false);
            Flags.Set(_closingFlag, false);
            _director.Dialogue.StartMazeTalk(FindScene(_round));
        }

        /// <summary>
        /// 고른 말의 대답을 다 본 뒤 다음 차례로 간다. 남은 장면이 없으면 대면을 마친다.
        /// 선택지가 켠 플래그를 사용하며, 차례 번호와 단계를 바꾼다. 고르지 않고 돌아왔으면 같은 장면을 다시 연다.
        /// </summary>
        private void AfterTalk()
        {
            HeartAttacks.Pattern next;
            if (Flags.IsOn(_waveFlag)) next = HeartAttacks.Pattern.Wave;
            else if (Flags.IsOn(_aimedFlag)) next = HeartAttacks.Pattern.Aimed;
            else if (Flags.IsOn(_closingFlag)) next = HeartAttacks.Pattern.Closing;
            else
            {
                StartTalk();
                return;
            }
            _round++;
            if (FindScene(_round) == null) Close(Phase.Done);
            else StartRound(next);
        }

        /// <summary>
        /// 차례에 맞는 대화 장면을 찾는다.
        /// round(0부터)를 사용하며, 장면 또는 없으면 null을 반환한다.
        /// </summary>
        private DialogueScript.Node FindScene(int round) => _director.Client.Script?.FindTrigger(TRIGGER_PREFIX + (round + 1));

        /// <summary>
        /// 판을 걷고 시선 이동과 파편을 원래대로 돌린다.
        /// next(걷은 뒤의 단계)를 사용하며, 단계, 공격, 판 그림, 이동 범위, 파편 표시를 바꾼다.
        /// </summary>
        private void Close(Phase next)
        {
            _phase = next;
            _attacks.Clear();
            if (_root != null) Destroy(_root.gameObject);
            _director.Judge.SetHeartFighting(false);
            _director.Movement.ArenaRadius = 0f;
            _wallBreak.Restore();
            if (_director.Core != null) _director.Core.gameObject.SetActive(true);
            if (next != Phase.Done) return;
            // 파편 둘레의 좁은 동공 안으로 시선을 옮겨, 직접 다가가 닿게 한다.
            _director.Cursor.Radius = _director.Maze.InnerRadius * 0.8f;
            _director.Cursor.Angle = 270f;
        }

        /// <summary>
        /// 판 바탕, 테두리, 체력 막대를 만든다.
        /// 미로의 선 재질과 판 설정을 사용하며, 그림 오브젝트를 만든다.
        /// </summary>
        private void Open()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = new GameObject("심장부 판").transform;
            _root.SetParent(_director.Cursor.transform.parent, false);
            _back = MakeLine("바탕", _backSortingOrder);
            Shapes.SetBlob(_back, _radius * 2f);
            _back.numCapVertices = CIRCLE_SEGMENTS / 2;
            Shapes.SetColor(_back, _backColor);
            _rim = MakeLine("테두리", _backSortingOrder);
            _hpBack = MakeLine("체력 바탕", _backSortingOrder + 1);
            _hpFill = MakeLine("체력", _backSortingOrder + 1);
            _hpBack.numCapVertices = 0;
            _hpFill.numCapVertices = 0;
        }

        /// <summary>
        /// 판 바탕 아래에 선 하나를 만든다.
        /// lineName과 order를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer MakeLine(string lineName, int order)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(_root, false);
            LineRenderer line = Shapes.Ensure(go, _director.Maze.LineMaterial, 8);
            line.sortingOrder = order;
            return line;
        }

        /// <summary>
        /// 테두리를 남은 시간만큼의 원호로 그리고, 체력 막대와 맞았을 때의 색, 흔들림을 반영한다.
        /// 시간, 체력, 흔들림 시간을 사용하며, 판 그림을 바꾼다.
        /// </summary>
        private void Draw()
        {
            float left = _phase == Phase.Attack ? Mathf.Clamp01(1f - _time / _attackSeconds) : 1f;
            Shapes.SetArc(_rim, _radius, 90f, 90f + 360f * left, CIRCLE_SEGMENTS);
            _rim.widthMultiplier = 0.06f;
            bool shaking = _shakeT > 0f;
            Shapes.SetColor(_rim, shaking ? _hitColor : _rimColor);
            Vector3 left0 = new Vector3(-0.7f, -_radius + 0.35f, 0f);
            Shapes.SetPoints(_hpBack, new[] { left0, left0 + Vector3.right * 1.4f }, false);
            Shapes.SetPoints(_hpFill, new[] { left0, left0 + Vector3.right * (1.4f * Mathf.Clamp01(_hp)) }, false);
            _hpBack.widthMultiplier = 0.14f;
            _hpFill.widthMultiplier = 0.14f;
            Shapes.SetColor(_hpBack, new Color(0.45f, 0.1f, 0.1f, 1f));
            Shapes.SetColor(_hpFill, new Color(1f, 0.85f, 0.25f, 1f));
            // 공격 그림과 판정이 어긋나지 않게 테두리와 체력 막대만 흔든다.
            Vector3 shake = shaking ? (Vector3)(Random.insideUnitCircle * _shakeDistance) : Vector3.zero;
            _rim.transform.localPosition = shake;
            _hpBack.transform.localPosition = shake;
            _hpFill.transform.localPosition = shake;
        }
    }
}
