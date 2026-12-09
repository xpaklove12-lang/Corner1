using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로의 플레이어. W, S로 층을 고르고 A, D로 그 층을 돌리며, 스페이스로 붙어 있는 노드의 방향으로 날아간다.
    /// 날아가다 노드에 닿으면 붙고, 벽에 막히면 원래 노드로 돌아오며, 동공에 닿으면 스테이지가 끝난다.
    /// 끝나면 잠시 뒤 저절로 다음 스테이지로 가고, R로 지금 스테이지를 처음부터 다시 한다. 워프홀을 지날 때는 짝 구멍으로 건너뛴다.
    /// </summary>
    public class RingMazePlayer : MonoBehaviour
    {
        private enum State { OnNode, Flying, Returning, Arrived }

        [Header("연결")]
        [SerializeField] private RingMaze _maze;

        [Header("비행")]
        [Tooltip("날아갈 때 1초에 지나는 칸 수")]
        [SerializeField, Min(0.1f)] private float _cellsPerSecond = 10f;
        [Tooltip("막혀서 원래 노드로 돌아올 때 1초에 지나는 칸 수")]
        [SerializeField, Min(0.1f)] private float _returnCellsPerSecond = 20f;

        [Header("스테이지")]
        [Tooltip("동공에 닿은 뒤 다음 스테이지로 넘어가기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _nextStageDelay = 1f;

        [Header("그리기")]
        [SerializeField] private Material _lineMaterial;
        [SerializeField, Min(0.01f)] private float _orbSize = 0.2f;
        [SerializeField] private Color _orbColor = new Color(1f, 0.85f, 0.45f, 1f);
        [Tooltip("동공에 닿은 뒤 빛이 커졌다 작아지는 폭 (빛 크기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _arrivedPulse = 0.4f;
        [Tooltip("플레이어 빛의 Sorting Order. 미로 선과 동공 위에 둔다. 궤적은 이보다 하나 아래에 그린다")]
        [SerializeField] private int _sortingOrder = 13;

        [Header("발사 방향 표시")]
        [Tooltip("노드에 붙어 있을 때 공 바깥에 띄우는 발사 방향 화살표의 공 중심부터의 거리")]
        [SerializeField, Min(0f)] private float _aimDistance = 0.2f;
        [Tooltip("발사 방향 화살표의 크기")]
        [SerializeField, Min(0.01f)] private float _aimSize = 0.12f;
        [SerializeField, Min(0.005f)] private float _aimWidth = 0.04f;
        [SerializeField] private Color _aimColor = new Color(1f, 0.85f, 0.45f, 1f);

        [Header("궤적")]
        [Tooltip("날아간 자리에 남은 궤적이 사라지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _trailSeconds = 0.4f;
        [Tooltip("궤적 머리 쪽 두께. 꼬리로 갈수록 가늘어진다")]
        [SerializeField, Min(0.005f)] private float _trailWidth = 0.12f;
        [Tooltip("궤적 머리 쪽 색. 꼬리로 갈수록 투명해진다")]
        [SerializeField] private Color _trailColor = new Color(1f, 0.85f, 0.45f, 0.8f);

        private State _state;
        private int _node;
        private int _selectedRing;
        private float _progress;
        // 동공에 닿은 뒤 지난 시간
        private float _arrivedTime;
        private List<RingFlightStep> _path = new List<RingFlightStep>();
        private RingFlight _flight;
        private LineRenderer _orb;
        private TrailRenderer _trail;
        private LineRenderer _aim;
        // 지금 경로에서 공이 이미 지난 칸 번호. 워프로 건너뛴 칸을 지났는지 알아내는 데 쓴다.
        private int _reachedStep;

        void Start()
        {
            CreateOrb();
            Restart();
        }

        void Update()
        {
            ReadInput();
            Advance(Time.deltaTime);
            PlaceOrb();
        }

        /// <summary>
        /// 미로 회전과 플레이어를 처음 상태로 되돌린다.
        /// 배치의 시작 노드를 사용하며, _maze의 회전, _node, _state, 고른 층을 바꾸고 남은 궤적을 지운다.
        /// </summary>
        private void Restart()
        {
            _maze.ResetTurns();
            _node = _maze.Layout.StartNode;
            _state = State.OnNode;
            _selectedRing = _maze.Layout.Node(_node).Ring;
            _maze.SelectedRing = _selectedRing;
            _trail.Clear();
        }

        /// <summary>
        /// 키 입력을 읽어 층 선택, 회전, 발사, 다시 시작을 처리한다.
        /// Keyboard.current를 사용하며, 고른 층과 미로 회전, 비행 상태를 바꾼다.
        /// </summary>
        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame)
            {
                Restart();
                return;
            }
            if (kb.wKey.wasPressedThisFrame) SelectRing(_selectedRing - 1);
            if (kb.sKey.wasPressedThisFrame) SelectRing(_selectedRing + 1);

            if (_state != State.OnNode) return;
            if (kb.aKey.wasPressedThisFrame) _maze.Turn(_selectedRing, -1);
            if (kb.dKey.wasPressedThisFrame) _maze.Turn(_selectedRing, 1);
            if (kb.spaceKey.wasPressedThisFrame && !_maze.IsTurning) Launch();
        }

        /// <summary>
        /// 층을 고른다. 층 범위를 넘으면 끝 층에 머문다. 0이 가장 바깥(위층)이고 큰 번호일수록 안쪽(아래층)이다.
        /// ring을 사용하며, _selectedRing과 미로의 고른 층을 바꾼다.
        /// </summary>
        private void SelectRing(int ring)
        {
            _selectedRing = Mathf.Clamp(ring, 0, _maze.Layout.RingCount - 1);
            _maze.SelectedRing = _selectedRing;
        }

        /// <summary>
        /// 붙어 있는 노드에서 지금 회전으로 날아간다.
        /// _node와 미로 회전을 사용하며, _flight, _path, _progress, _state를 바꾼다.
        /// </summary>
        private void Launch()
        {
            _flight = RingMazeRules.Fly(_maze.Layout, _maze.Turns, _node);
            _path = _flight.Path;
            _progress = 0f;
            _reachedStep = 0;
            _state = State.Flying;
        }

        /// <summary>
        /// 날아가는 중이면 경로를 따라 나아가고, 끝에 닿으면 결과에 따라 상태를 바꾼다.
        /// 동공에 닿은 뒤에는 _nextStageDelay가 지나면 다음 스테이지를 불러온다.
        /// dt와 _flight를 사용하며, _progress, _path, _node, _state, _arrivedTime과 미로 스테이지를 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            if (_state == State.Flying)
            {
                _progress += dt * _cellsPerSecond;
                if (_progress < _path.Count - 1) return;

                ClearTrailIfWarpAhead();
                switch (_flight.End)
                {
                    case RingFlightEnd.Node:
                        _node = _flight.Node;
                        _state = State.OnNode;
                        break;
                    case RingFlightEnd.Pupil:
                        _state = State.Arrived;
                        _arrivedTime = 0f;
                        break;
                    default:
                        // 막히면 지나온 길을 거꾸로 되짚어 원래 노드로 돌아온다.
                        _path = ReversePath(_flight.Path);
                        _progress = 0f;
                        _reachedStep = 0;
                        _state = State.Returning;
                        break;
                }
            }
            else if (_state == State.Arrived)
            {
                // 도착 연출을 잠시 보여 준 뒤 다음 스테이지로 넘어간다. 마지막 스테이지 다음은 첫 스테이지다.
                _arrivedTime += dt;
                if (_arrivedTime < _nextStageDelay) return;
                _maze.LoadStage((_maze.Stage + 1) % _maze.StageCount);
                Restart();
            }
            else if (_state == State.Returning)
            {
                _progress += dt * _returnCellsPerSecond;
                if (_progress < _path.Count - 1) return;

                ClearTrailIfWarpAhead();
                _state = State.OnNode;
            }
        }

        /// <summary>
        /// 경로가 끝나는 프레임에 아직 지나지 않은 칸 중 워프로 건너뛴 칸이 있으면 궤적을 지운다.
        /// _path와 _reachedStep을 사용하며, 건너뛴 칸이 있으면 _trail을 비운다.
        /// </summary>
        private void ClearTrailIfWarpAhead()
        {
            for (int k = _reachedStep + 1; k < _path.Count; k++)
            {
                if (!_path[k].Warped) continue;
                _trail.Clear();
                return;
            }
        }

        /// <summary>
        /// 경로를 거꾸로 뒤집는다. 워프로 건너뛴 표시는 건너뛴 구간의 뒤쪽 칸에 오도록 옮긴다.
        /// path를 사용하며, 뒤집은 새 목록을 반환한다.
        /// </summary>
        private static List<RingFlightStep> ReversePath(List<RingFlightStep> path)
        {
            List<RingFlightStep> reversed = new List<RingFlightStep>(path.Count);
            for (int k = path.Count - 1; k >= 0; k--)
            {
                bool warped = k + 1 < path.Count && path[k + 1].Warped;
                reversed.Add(new RingFlightStep(path[k].Ring, path[k].Sector, warped));
            }
            return reversed;
        }

        /// <summary>
        /// 플레이어 빛, 날아갈 때 남는 궤적, 발사 방향 화살표를 만든다.
        /// 그리기, 궤적, 발사 방향 표시 설정을 사용하며, _orb, _trail, _aim을 이 오브젝트 아래에 만든다.
        /// </summary>
        private void CreateOrb()
        {
            GameObject go = new GameObject("플레이어 빛");
            go.transform.SetParent(transform, false);
            _orb = Shapes.Ensure(go, _lineMaterial, 8);
            Shapes.SetBlob(_orb, _orbSize);
            Shapes.SetColor(_orb, _orbColor);
            _orb.sortingOrder = _sortingOrder;

            GameObject trailObject = new GameObject("궤적");
            trailObject.transform.SetParent(go.transform, false);
            _trail = trailObject.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = _lineMaterial;
            _trail.time = _trailSeconds;
            _trail.widthMultiplier = _trailWidth;
            _trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            _trail.minVertexDistance = 0.02f;
            _trail.numCapVertices = 4;
            _trail.alignment = LineAlignment.View;
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.sortingOrder = _sortingOrder - 1;
            _trail.emitting = false;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(_trailColor, 0f), new GradientColorKey(_trailColor, 1f) },
                new[] { new GradientAlphaKey(_trailColor.a, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = gradient;

            GameObject aimObject = new GameObject("발사 방향");
            aimObject.transform.SetParent(transform, false);
            _aim = Shapes.Ensure(aimObject, _lineMaterial, 4);
            _aim.useWorldSpace = true;
            _aim.widthMultiplier = _aimWidth;
            _aim.sortingOrder = _sortingOrder;
            Shapes.SetColor(_aim, _aimColor);
        }

        /// <summary>
        /// 상태에 맞는 자리에 플레이어 빛을 둔다. 노드에 붙어 있으면 노드를 따라 함께 돈다.
        /// _state, _node, _path, _progress를 사용하며, _orb의 위치와 크기, 궤적을 남길지를 바꾸고, 워프로 건너뛴 프레임에는 궤적을 지운다.
        /// </summary>
        private void PlaceOrb()
        {
            Vector3 position;
            float size = _orbSize;
            bool warpedNow = false;
            switch (_state)
            {
                case State.Flying:
                case State.Returning:
                    int i = Mathf.Min(Mathf.FloorToInt(_progress), _path.Count - 1);
                    int j = Mathf.Min(i + 1, _path.Count - 1);
                    float t = Mathf.Clamp01(_progress - i);
                    int reached = i;
                    if (_path[j].Warped)
                    {
                        // 워프홀 사이는 미끄러지지 않고 반쯤 지났을 때 짝 구멍으로 건너뛴다.
                        bool jumped = t >= 0.5f;
                        if (jumped) reached = j;
                        position = _maze.FlightPoint(_path[reached], _path[reached], 0f);
                    }
                    else position = _maze.FlightPoint(_path[i], _path[j], t);

                    // 한 프레임에 여러 칸을 지나도 그 사이의 건너뜀을 놓치지 않는다.
                    for (int k = _reachedStep + 1; k <= reached; k++)
                    {
                        if (_path[k].Warped) warpedNow = true;
                    }
                    _reachedStep = Mathf.Max(_reachedStep, reached);
                    break;
                case State.Arrived:
                    position = _maze.transform.position;
                    size *= 1f + _arrivedPulse * Mathf.Sin(Time.time * 4f);
                    break;
                default:
                    position = _maze.NodePosition(_node);
                    break;
            }
            _orb.transform.position = position;
            _orb.widthMultiplier = size;
            // 노드를 따라 층과 함께 돌 때는 궤적을 남기지 않고, 날아갈 때만 남긴다.
            _trail.emitting = (_state == State.Flying || _state == State.Returning) && !warpedNow;
            // 건너뛴 프레임에는 공을 옮긴 뒤 궤적을 지워, 두 구멍 사이에 선이 이어지지 않게 한다.
            if (warpedNow) _trail.Clear();
            PlaceAim(position);
        }

        /// <summary>
        /// 노드에 붙어 있을 때만 공 바깥에 그 노드의 발사 방향 화살표를 그린다. 층이 도는 동안에도 따라간다.
        /// 공 위치 orbPosition과 _node를 사용하며, _aim의 점과 보이는지를 바꾼다.
        /// </summary>
        private void PlaceAim(Vector3 orbPosition)
        {
            _aim.enabled = _state == State.OnNode;
            if (!_aim.enabled) return;

            Vector3 dir = _maze.NodeAim(_node);
            Vector3 side = new Vector3(-dir.y, dir.x, 0f);
            Vector3 root = orbPosition + dir * _aimDistance;
            Shapes.SetPoints(_aim, new[]
            {
                root + side * _aimSize * 0.7f,
                root + dir * _aimSize,
                root - side * _aimSize * 0.7f,
            }, false);
        }
    }
}
