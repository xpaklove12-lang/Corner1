using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 본 게임 씬을 복사한 테스트 씬에서 바로 눈 안 전투로 들어가 진행한다.
    /// 플레이어는 홍채 안을 상하좌우로 움직이며 상처 주는 말을 피하고, 진심의 말을 받고 진심 조각을 주워 동공 게이지를 채운다.
    /// 상처 주는 말에 맞으면 본 게임 부담감이 차고, 가득 차면 실패다. 게이지가 다 차면 동공이 열리고 들어가면 성공이다. R로 언제든 다시 한다.
    /// </summary>
    public class MindBattleTest : MonoBehaviour
    {
        private const int PATTERN_COUNT = 4;

        private enum Phase { Starting, Battle, Open, Failed, Reached }

        [Header("연결")]
        [SerializeField] private GameFlow _flow;
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("무대 크기(바깥, 안쪽 반지름)를 읽는다. 벽, 문, 파편이 든 층은 숨긴다")]
        [SerializeField] private IrisMaze _maze;
        [Tooltip("플레이어 점. 디렉터가 쓰는 시선을 그대로 쓴다")]
        [SerializeField] private GazeCursor _player;
        [Tooltip("동공 크기를 정하는 사람. Dilation을 올리면 동공이 열린다")]
        [SerializeField] private Person _person;
        [Tooltip("날아오는 말. 무대와 같은 오브젝트에 둔다")]
        [SerializeField] private WordVolley _words;
        [Tooltip("진심 조각. 무대와 같은 오브젝트에 둔다")]
        [SerializeField] private ShardField _shards;
        [Tooltip("동공 테두리 고리 게이지. 다 차면 동공이 열린다")]
        [SerializeField] private PupilGauge _gauge;

        [Header("이동")]
        [Tooltip("초당 움직이는 거리")]
        [SerializeField] private float _moveSpeed = 2f;
        [Tooltip("홍채 가장자리와 닫힌 동공에서 떨어져 있는 거리")]
        [SerializeField] private float _edgeMargin = 0.12f;
        [SerializeField] private int _startSector = 4;

        [Header("동공 게이지")]
        [Tooltip("진심의 말 하나를 받을 때 차는 양(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _catchGain = 0.1f;
        [Tooltip("진심 조각 하나를 주울 때 차는 양(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _shardGain = 0.07f;

        [Header("말 공격")]
        [Tooltip("처음 공격까지 기다리는 시간(초)")]
        [SerializeField] private float _firstAttackDelay = 1.5f;
        [Tooltip("말이 날아오기 전 경고 시간(초)")]
        [SerializeField] private float _warnTime = 0.7f;
        [Tooltip("공격 간격(초). 게이지가 찰수록 처음 값에서 끝 값으로 줄어든다")]
        [SerializeField] private float _startInterval = 2.4f;
        [SerializeField] private float _endInterval = 1.1f;
        [Tooltip("말 속도(초당 거리). 게이지가 찰수록 빨라진다")]
        [SerializeField] private float _startSpeed = 2.4f;
        [SerializeField] private float _endSpeed = 4.2f;
        [Tooltip("말이 출발하는 자리가 홍채 가장자리에서 바깥으로 떨어진 거리")]
        [SerializeField] private float _launchMargin = 0.8f;
        [Tooltip("한 무늬에서 진심의 말이 섞이는 비율(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _sincereRatio = 0.3f;
        [Tooltip("겨냥하는 말 수(처음, 끝)")]
        [SerializeField, Min(1)] private int _aimedStart = 1;
        [SerializeField, Min(1)] private int _aimedEnd = 3;
        [Tooltip("겨냥하는 말이 연달아 나오는 간격(초)")]
        [SerializeField] private float _aimedStep = 0.35f;
        [Tooltip("나란히 오는 말 사이 거리와 비워 두는 줄 수")]
        [SerializeField] private float _laneGap = 0.9f;
        [SerializeField, Min(1)] private int _laneHoles = 1;
        [Tooltip("둘레에서 동공 쪽으로 오는 말 수(처음, 끝)")]
        [SerializeField, Min(3)] private int _ringStart = 5;
        [SerializeField, Min(3)] private int _ringEnd = 8;
        [Tooltip("둘레 공격에서 비워 두는 빈틈의 각도(도)")]
        [SerializeField] private float _ringGapDeg = 70f;
        [Tooltip("흩뿌림 말 수(처음, 끝)")]
        [SerializeField, Min(1)] private int _scatterStart = 3;
        [SerializeField, Min(1)] private int _scatterEnd = 6;

        [Header("진심 조각")]
        [Tooltip("조각이 나타나는 간격(초)")]
        [SerializeField] private float _shardInterval = 2.5f;
        [Tooltip("한 번에 무대에 있을 수 있는 조각 수")]
        [SerializeField, Min(1)] private int _maxShards = 3;
        [Tooltip("조각이 동공 가까이 몰리는 정도. 클수록 동공 쪽에 자주 나온다")]
        [SerializeField, Min(1f)] private float _shardInnerBias = 2f;

        [Header("부담감")]
        [Tooltip("상처 주는 말에 한 번 맞을 때 차는 부담감(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _hitBurden = 0.2f;
        [Tooltip("맞았을 때 바깥쪽으로 밀려나는 거리")]
        [SerializeField] private float _knockback = 0.5f;
        [Tooltip("맞은 뒤 다시 맞지 않는 시간(초)")]
        [SerializeField] private float _invincibleTime = 1f;
        [Tooltip("무적 동안 플레이어 점이 깜빡이는 빠르기")]
        [SerializeField] private float _invincibleBlinkRate = 12f;

        [Header("동공")]
        [SerializeField, Range(0f, 1f)] private float _closedDilation = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _openDilation = 1f;

        [Header("안내 문구")]
        [SerializeField, TextArea(1, 3)] private string _startMessage = "상처 주는 말은 피하고, 진심의 말과 조각을 모아라.";
        [SerializeField, TextArea(1, 3)] private string _openMessage = "동공이 열렸다. 안으로 들어가자.";
        [SerializeField, TextArea(1, 3)] private string _failMessage = "눈을 감아 버렸다. R = 다시 하기";
        [Tooltip("{seconds} = 걸린 시간")]
        [SerializeField, TextArea(1, 3)] private string _reachMessage = "마음에 닿았다. (걸린 시간 {seconds}초) R = 다시 하기";

        private Phase _phase = Phase.Starting;
        private float _elapsed;
        private float _fill;
        private float _nextAttackT;
        private float _nextShardT;
        private int _attackCount;
        private float _invincibleT;

        IEnumerator Start()
        {
            // 게임 흐름과 디렉터의 Start가 끝난 다음 프레임에 만남 화면으로 들어간다.
            yield return null;
            _flow.EnterEncounterNow();
            if (_director.CurrentMode != EyeMazeDirector.Mode.Gaze) _director.ToggleGaze();
            _director.AcceptInput = false;
            _director.BattleMode = true;
            foreach (MazeLayer layer in _maze.Layers) layer.gameObject.SetActive(false);
            ResetBattle();
        }

        void Update()
        {
            if (_phase == Phase.Starting) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) ResetBattle();
            if (_phase == Phase.Failed || _phase == Phase.Reached) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            Move(ReadInput(kb), dt);
            if (_phase == Phase.Battle)
            {
                TickAttacks(dt);
                TickShards(dt);
            }
            TickTouch(dt);
            if (_phase == Phase.Open && _player.Radius < _maze.InnerRadius) Reach();
        }

        /// <summary>
        /// 부담감, 게이지, 시간, 말, 조각, 동공, 플레이어 자리를 처음으로 되돌리고 전투를 다시 시작한다.
        /// 시작 설정을 사용하며, 진행 상태와 디렉터 부담감, 화면 표시를 바꾼다.
        /// </summary>
        private void ResetBattle()
        {
            _phase = Phase.Battle;
            _elapsed = 0f;
            _fill = 0f;
            _nextAttackT = _firstAttackDelay;
            _nextShardT = _shardInterval * 0.5f;
            _attackCount = 0;
            _invincibleT = 0f;
            _words.ClearAll();
            _shards.ClearAll();
            _gauge.SetFill(0f);
            _director.AddBurden(-1f);
            _person.Dilation = _closedDilation;
            _player.SnapTo(0, _startSector);
            _player.Visible = true;
            _director.Message = _startMessage;
        }

        /// <summary>
        /// 키보드의 WASD와 방향키를 화면 기준 이동 방향으로 읽는다.
        /// kb를 사용하며, 길이 1 이하의 방향을 반환한다.
        /// </summary>
        private static Vector2 ReadInput(Keyboard kb)
        {
            if (kb == null) return Vector2.zero;
            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            return move.sqrMagnitude > 1f ? move.normalized : move;
        }

        /// <summary>
        /// 플레이어를 화면 방향으로 움직인다. 홍채 안, 닫힌 동공 밖으로 맞추고, 동공이 열리면 동공 안으로도 들어간다.
        /// input(화면 방향), dt, _moveSpeed를 사용하며, 플레이어의 반지름과 각도를 바꾼다.
        /// </summary>
        private void Move(Vector2 input, float dt)
        {
            if (input == Vector2.zero) return;
            Vector3 local = Quaternion.Inverse(_maze.transform.rotation) * (Vector3)(input * (_moveSpeed * dt));
            SetPlayerPosition((Vector2)_player.LocalPos + (Vector2)local);
        }

        /// <summary>
        /// 미로 기준 위치에 플레이어를 놓되, 홍채 가장자리 안과 닫힌 동공 밖으로 반지름을 맞춘다.
        /// position(무대 로컬)과 지금 단계를 사용하며, 플레이어의 반지름과 각도를 바꾼다.
        /// </summary>
        private void SetPlayerPosition(Vector2 position)
        {
            float min = _phase == Phase.Open ? 0f : _maze.InnerRadius + _edgeMargin;
            float max = _maze.OuterRadius - _edgeMargin;
            _player.Radius = Mathf.Clamp(position.magnitude, min, max);
            _player.Angle = Mathf.Repeat(Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>
        /// 공격 시간을 세어 다음 말 무늬를 건다. 게이지가 찰수록 간격이 짧아진다.
        /// dt, _fill, 공격 간격 설정을 사용하며, _nextAttackT, _attackCount를 바꾼다.
        /// </summary>
        private void TickAttacks(float dt)
        {
            _nextAttackT -= dt;
            if (_nextAttackT > 0f) return;
            LaunchAttack(_attackCount % PATTERN_COUNT);
            _attackCount++;
            _nextAttackT += Mathf.Lerp(_startInterval, _endInterval, _fill);
        }

        /// <summary>
        /// 말 무늬 하나를 건다. 0 = 플레이어 겨냥, 1 = 같은 방향으로 나란히(빈틈), 2 = 둘레에서 동공 쪽으로(빈틈), 3 = 무작위 흩뿌림.
        /// 무늬마다 진심의 말이 일정 비율 섞이고, 게이지가 찰수록 말이 빨라지고 많아진다.
        /// pattern, 공격 설정, 플레이어 자리를 사용하며, 말을 건다.
        /// </summary>
        private void LaunchAttack(int pattern)
        {
            float speed = Mathf.Lerp(_startSpeed, _endSpeed, _fill);
            float edge = _maze.OuterRadius + _launchMargin;
            switch (pattern)
            {
                case 0:
                    int aimed = Mathf.RoundToInt(Mathf.Lerp(_aimedStart, _aimedEnd, _fill));
                    for (int n = 0; n < aimed; n++)
                    {
                        Vector2 start = Shapes.Polar(edge, Random.Range(0f, 360f));
                        Throw(start, (Vector2)_player.LocalPos - start, speed, n * _aimedStep);
                    }
                    break;
                case 1:
                    // 같은 방향으로 나란히 날아오고, 몇 줄을 비워 그 사이로 피한다.
                    Vector2 dir = Shapes.Polar(1f, Random.Range(0f, 360f));
                    Vector2 across = new Vector2(-dir.y, dir.x);
                    int lanes = Mathf.FloorToInt(2f * _maze.OuterRadius / _laneGap);
                    int hole = Random.Range(0, Mathf.Max(1, lanes - _laneHoles + 1));
                    for (int lane = 0; lane <= lanes; lane++)
                    {
                        if (lane >= hole && lane < hole + _laneHoles) continue;
                        float offset = -_maze.OuterRadius + lane * _laneGap;
                        float back = Mathf.Sqrt(Mathf.Max(0f, edge * edge - offset * offset));
                        Throw(across * offset - dir * back, dir, speed, 0f);
                    }
                    break;
                case 2:
                    int ring = Mathf.RoundToInt(Mathf.Lerp(_ringStart, _ringEnd, _fill));
                    float gapCenter = Random.Range(0f, 360f);
                    for (int k = 0; k < ring; k++)
                    {
                        float deg = k * 360f / ring;
                        if (Mathf.Abs(Mathf.DeltaAngle(deg, gapCenter)) < _ringGapDeg * 0.5f) continue;
                        Vector2 start = Shapes.Polar(edge, deg);
                        Throw(start, -start, speed, 0f);
                    }
                    break;
                default:
                    int scatter = Mathf.RoundToInt(Mathf.Lerp(_scatterStart, _scatterEnd, _fill));
                    for (int n = 0; n < scatter; n++)
                    {
                        Vector2 start = Shapes.Polar(edge, Random.Range(0f, 360f));
                        Vector2 target = Shapes.Polar(Random.Range(0f, _maze.OuterRadius * 0.8f), Random.Range(0f, 360f));
                        Throw(start, target - start, speed, Random.Range(0f, 0.5f));
                    }
                    break;
            }
        }

        /// <summary>
        /// 말 하나를 홍채 반대편 밖까지 날아가도록 건다. 진심의 말인지는 비율에 따라 무작위로 정한다.
        /// start(무대 로컬), direction, speed, delay와 경고 시간, _sincereRatio를 사용하며, 말을 건다.
        /// </summary>
        private void Throw(Vector2 start, Vector2 direction, float speed, float delay)
        {
            float travel = 2f * (_maze.OuterRadius + _launchMargin);
            _words.Launch(start, direction, speed, travel, _warnTime, delay, Random.value < _sincereRatio);
        }

        /// <summary>
        /// 정해진 간격마다 진심 조각을 놓는다. 무대에 정한 수 이상 있으면 놓지 않고, 동공 가까운 자리에 더 자주 놓는다.
        /// dt와 조각 설정을 사용하며, _nextShardT와 무대의 조각을 바꾼다.
        /// </summary>
        private void TickShards(float dt)
        {
            _nextShardT -= dt;
            if (_nextShardT > 0f) return;
            _nextShardT += _shardInterval;
            if (_shards.ActiveCount >= _maxShards) return;
            float inner = _maze.InnerRadius + _edgeMargin + 0.15f;
            float outer = _maze.OuterRadius - _edgeMargin - 0.15f;
            float r = Mathf.Lerp(inner, outer, Mathf.Pow(Random.value, _shardInnerBias));
            _shards.Spawn(Shapes.Polar(r, Random.Range(0f, 360f)));
        }

        /// <summary>
        /// 플레이어가 닿은 말과 조각을 처리한다. 진심의 말과 조각은 게이지를 채우고, 상처 주는 말은 부담감을 올리고 밀어낸다.
        /// 게이지가 다 차면 동공을 열고, 부담감이 가득 차면 실패로 끝낸다. 무적 동안 플레이어 점을 깜빡인다.
        /// dt, 플레이어 자리, 게이지와 부담감 설정을 사용하며, _fill, _invincibleT, 디렉터 부담감, 플레이어 위치와 표시를 바꾼다.
        /// </summary>
        private void TickTouch(float dt)
        {
            if (_invincibleT > 0f) _invincibleT -= dt;
            Vector2 position = _player.LocalPos;
            float playerRadius = _maze.RingWidth * 0.25f;
            _words.Touch(position, playerRadius, out bool hurt, out int caught);
            int picked = _shards.Collect(position, playerRadius);
            if (_phase == Phase.Battle && (caught > 0 || picked > 0))
            {
                _fill = Mathf.Clamp01(_fill + caught * _catchGain + picked * _shardGain);
                _gauge.SetFill(_fill);
                if (_fill >= 1f) Open();
            }
            if (hurt && _invincibleT <= 0f)
            {
                _director.AddBurden(_hitBurden);
                _invincibleT = _invincibleTime;
                SetPlayerPosition(Shapes.Polar(_player.Radius + _knockback, _player.Angle));
                if (_director.Burden >= 1f) Fail();
            }
            _player.Visible = _invincibleT <= 0f || Mathf.FloorToInt(_invincibleT * _invincibleBlinkRate) % 2 == 0;
        }

        /// <summary>
        /// 게이지가 다 차 말과 조각을 멈추고 동공을 연다.
        /// _openDilation과 _openMessage를 사용하며, _phase, 말과 조각, 동공 크기, 안내 문구를 바꾼다.
        /// </summary>
        private void Open()
        {
            _phase = Phase.Open;
            _words.ClearAll();
            _shards.ClearAll();
            _person.Dilation = _openDilation;
            _director.Message = _openMessage;
        }

        /// <summary>
        /// 부담감이 가득 차 실패로 끝낸다.
        /// _failMessage를 사용하며, _phase, 말과 조각, 안내 문구를 바꾼다.
        /// </summary>
        private void Fail()
        {
            _phase = Phase.Failed;
            _words.ClearAll();
            _shards.ClearAll();
            _player.Visible = true;
            _director.Message = _failMessage;
        }

        /// <summary>
        /// 열린 동공에 들어가 성공으로 끝낸다.
        /// _reachMessage와 _elapsed를 사용하며, _phase와 안내 문구를 바꾼다.
        /// </summary>
        private void Reach()
        {
            _phase = Phase.Reached;
            _player.Visible = true;
            _director.Message = _reachMessage.Replace("{seconds}", _elapsed.ToString("0.0"));
        }
    }
}
