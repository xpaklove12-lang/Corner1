using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 시선이 스스로 흘러 들어가는 미로의 흐름을 맡는다. 플레이어는 시선을 움직이지 않고, 깊이마다 주어진 규칙 묶음대로 눈의 층을 돌리고 벽과 틈을 손본다.
    /// 스페이스를 누르면 시선이 지금 맞춰 둔 길을 따라 구르듯 흘러 기억을 읽고, 기억을 스칠 때마다 눈을 깜빡여 뒤바뀌는 자리가 열리고 닫힌다.
    /// 모든 기억을 읽고 문에 닿으면 문 앞 대화로 넘어가고, 그러지 못하면 시선이 출발한 자리로 돌아온다.
    /// </summary>
    // 벽을 세워 최단 길을 바꾸던 흐름을 깊이별 규칙 묶음과 층 돌리기 중심으로 바꿈
    public class WallGuideWalker : MonoBehaviour
    {
        private enum Phase { Plan, Run, React, Return, Gate }

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private EyeMazeMovement _movement;
        [SerializeField] private WallGuidePlacer _placer;

        [Header("규칙")]
        [Tooltip("깊이마다 쓰는 규칙 묶음. 깊이가 이 목록보다 깊으면 마지막 묶음을 쓴다")]
        [SerializeField] private WallGuideRule[] _rules =
        {
            new WallGuideRule(new[] { true, true, true }, 0, 0, 0, 3, WallGuidePreview.Full, 4, 0, false,
                "시선은 고리를 따라 돌다가 틈을 만나면 안쪽으로 떨어진다. 눈의 층을 잡아 돌려, 시선이 기억을 모두 스치고 문에 닿게 길을 맞춘다.\n층에서 손을 뗄 때마다 동공 아래의 빛이 하나 꺼진다. 다 꺼지기 전에 길을 금빛으로 만들고 스페이스로 시선을 놓는다.", 700),
            new WallGuideRule(new[] { true, false, true }, 1, 1, 0, 3, WallGuidePreview.None, 3, 2, true,
                "여기서부터 시선은 가로막는 벽에 닿으면 돌아선다. 층을 돌리는 동안에는 길이 흐려지고, 손을 떼야 새 길이 드러난다.\n가운데 층은 굳어 돌아가지 않는다. 길 위의 틈 하나를 눌러 막고, 길을 막는 벽 하나를 눌러 틈을 낼 수 있다."),
            new WallGuideRule(new[] { true, true, false }, 0, 0, 2, 2, WallGuidePreview.HeldLayer, 3, 2, true,
                "가장 안쪽 층이 굳어 있다. 기억을 처음 스칠 때마다 그녀는 눈을 깜빡이고, 겹선이 그어진 자리는 그때마다 열리고 닫힌다.\n여기서는 층을 돌리는 동안 그 층을 지나는 길까지 보인다. 굳은 층 안에서 시선이 어떻게 흐를지 먼저 읽고, 바깥 두 층을 돌려 알맞은 틈으로 시선을 들여보낸다.", 24),
        };

        [Header("가는 길")]
        [Tooltip("아직 스치지 못하는 기억이 남은 길의 색")]
        [SerializeField] private Color _pathColor = new Color(1f, 0.92f, 0.7f, 0.3f);
        [Tooltip("모든 기억을 스치고 문에 닿는 길의 색")]
        [SerializeField] private Color _readyPathColor = new Color(1f, 0.86f, 0.45f, 0.8f);
        [Tooltip("문에 닿지 못하고 갇히는 길의 색")]
        [SerializeField] private Color _trappedPathColor = new Color(1f, 0.35f, 0.3f, 0.34f);
        [SerializeField, Min(0.001f)] private float _pathWidth = 0.09f;
        [Tooltip("마우스를 올린 자리에 손을 댔을 때의 길 색")]
        [SerializeField] private Color _hoverPathColor = new Color(0.55f, 0.8f, 1f, 0.2f);
        [Tooltip("도는 쪽에 따라 길을 고리 가운데에서 비켜 그리는 거리(고리 너비의 배수)")]
        [SerializeField, Range(0f, 0.4f)] private float _lane = 0.14f;
        [Tooltip("길이 지나가는 기억에 두르는 고리의 색")]
        [SerializeField] private Color _glowColor = new Color(1f, 0.95f, 0.75f, 0.8f);
        [SerializeField, Min(0.001f)] private float _glowWidth = 0.03f;
        [Tooltip("층에서 손을 뗀 뒤 새 길이 출발 칸부터 뻗어 나가는 빠르기(초당 칸)")]
        [SerializeField, Min(1f)] private float _revealSpeed = 60f;

        [Header("걷기")]
        [Tooltip("고리를 따라 구르는 속도가 다 붙었을 때 한 칸을 가는 시간")]
        [SerializeField, Min(0.01f)] private float _stepSeconds = 0.06f;
        [Tooltip("떨어지거나 돌아선 바로 뒤 첫 칸을 가는 시간")]
        [SerializeField, Min(0.01f)] private float _slowStepSeconds = 0.15f;
        [Tooltip("틈으로 떨어져 안쪽 고리에 닿는 시간")]
        [SerializeField, Min(0.01f)] private float _dropSeconds = 0.14f;
        [Tooltip("걷는 동안 스페이스를 누르고 있을 때의 빠르기 배수")]
        [SerializeField, Min(1f)] private float _hurryScale = 3f;
        [Tooltip("켜면 뒤바뀌는 자리가 없는 깊이에서도 기억을 스칠 때마다 눈을 깜빡인다")]
        [SerializeField] private bool _blinkOnEveryRead = true;
        [Tooltip("기억을 다 읽지 못하고 문에 닿은 뒤 눈을 꾹 감기까지의 시간")]
        [SerializeField, Min(0f)] private float _returnSeconds = 1.2f;
        [Tooltip("대화 칸이 닫힌 뒤 이 시간이 지나야 스페이스로 시선을 놓을 수 있다")]
        [SerializeField, Min(0f)] private float _releaseGuardSeconds = 0.35f;
        [Tooltip("손보는 동안 길을 따라 흐르는 빛 점의 빠르기(초당 칸)")]
        [SerializeField, Min(1f)] private float _beadSpeed = 16f;
        [Tooltip("길을 따라 흐르는 빛 점의 지름")]
        [SerializeField, Min(0.01f)] private float _beadDiameter = 0.14f;
        [Tooltip("벽에 닿아 돌아설 때 시선이 번쩍이는 정도")]
        [SerializeField, Range(0f, 1f)] private float _bounceFlash = 0.45f;

        [Header("안내 글")]
        [Tooltip("기억을 다 읽지 못하고 문 앞에 닿았을 때 띄우는 한마디")]
        [SerializeField] private string _missedText = "스치지 못한 기억이 남아 있다. 그녀가 눈을 꾹 감았다 뜨자, 층이 다시 흐트러진다.";
        [Tooltip("문에 닿지 못하는 길에서 시선을 놓으려 할 때 띄우는 한마디")]
        [SerializeField] private string _trappedText = "이대로는 시선이 벽 사이에 갇힌다.";
        [Tooltip("남은 손길이 없는데 손을 대려 할 때 띄우는 한마디")]
        [SerializeField] private string _spentText = "더는 손을 댈 수 없다.";
        [Tooltip("길이 처음으로 금빛이 되었을 때 한 번만 띄우는 한마디")]
        [SerializeField] private string _readyText = "길이 금빛으로 이어졌다. 스페이스를 누르면 시선을 놓는다.";
        [Tooltip("굳은 층을 돌리려 할 때 띄우는 한마디")]
        [SerializeField] private string _frozenText = "이 층은 굳어 돌아가지 않는다.";
        [Tooltip("손길을 다 쓰고도 길을 맞추지 못해 눈을 꾹 감게 되었을 때 띄우는 한마디")]
        [SerializeField] private string _squeezeText = "그녀가 눈을 꾹 감았다 뜬다. 층은 다시 흐트러졌지만, 그녀의 눈은 이 시선에 조금 익숙해졌다.";
        [Tooltip("스치지 못하는 기억이 남은 길에서 시선을 놓으려 할 때 띄우는 한마디")]
        [SerializeField] private string _unreadyText = "이 길로는 스치지 못하는 기억이 남는다. 길이 금빛이 되어야 시선을 놓을 수 있다.";
        [Tooltip("손길을 다 쓴 뒤 눈을 꾹 감기까지 기다리는 시간")]
        [SerializeField, Min(0f)] private float _spentSeconds = 1.1f;

        private WallGuideRoute _route;
        private WallGuidePathView _pathView;
        private WallGuidePathView _hoverView;
        // 길을 그렸을 때의 번호. 판이나 미리보기가 바뀔 때만 다시 그린다.
        private int _shownVersion = -1;
        private int _shownHover = -1;
        private bool _shownReady;
        private Phase _phase;
        private float _unblockedFor;
        private bool _returnBlinking;
        private bool _settled;
        private System.Random _random;
        private int _hintedDepth = -1;
        // 화면에 그려 둔 길과 그 길이 읽는 기억의 걸음 번호. 길이 뻗어 나가는 동안 지나간 기억부터 고리를 두른다.
        private readonly List<Vector2Int> _shownPath = new List<Vector2Int>();
        private readonly List<int> _shownReads = new List<int>();
        private readonly List<int> _litReads = new List<int>();
        private bool _revealing;
        private bool _revealReady;
        private int _refusals;
        private int _frozenTries;
        private int _resetCount;
        private int _liveReads;
        private bool _readyHinted;
        private float _spentFor;
        private int _heldVersion = -1;
        private bool _dimmed;
        private string _lastBark;
        private float _lastBarkAt = -100f;
        // 출발할 때 굳힌 길. 걷는 동안에는 이 길만 따라간다.
        private readonly List<Vector2Int> _path = new List<Vector2Int>();
        private readonly List<int> _reads = new List<int>();
        private readonly List<float> _stepTimes = new List<float>();
        private int[] _directions;
        private bool _reaches;
        private int _index;
        private int _readNext;
        private float _elapsed;
        private bool _pendingBlink;
        private bool _blinkStarted;
        private bool _reacted;
        private Vector2Int _start;
        private float _returnElapsed;

        private IGazeContext Context => _director;

        void OnDisable()
        {
            _movement.ExternalDrive = false;
            _director.RouteHoldsSpace = false;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            _movement.ExternalDrive = true;
            // 눈은 시선이 기억을 스칠 때만 깜빡인다. 맞추는 동안 저절로 깜빡여 손길이 끊기지 않게 한다. 심연에서는 멈추지 않는다.
            _director.SetBlinkPaused(!Context.InAbyss);
            // 문 앞에 닿기 전까지 스페이스는 시선을 놓는 데 쓴다.
            _director.RouteHoldsSpace = _phase != Phase.Gate;
            // 눈이 감긴 순간은 입력이 막힌 동안에 오므로 막힘 판정보다 먼저 본다.
            if (_phase == Phase.React) React(false);
            else if (_phase == Phase.Return && _returnBlinking) Settle(false);

            // 대화 칸을 넘긴 누름으로 바로 출발하지 않게 입력이 풀린 뒤로 흐른 시간을 잰다.
            bool blocked = Context.SteerBlocked || Context.InAbyss || ModalInput.Blocks(Modal.Encounter);
            _unblockedFor = blocked ? 0f : _unblockedFor + Time.deltaTime;
            // 기억을 읽느라 걸음이 멈춘 동안에도 시선이 선 칸까지는 지나온 길을 지운다.
            if (blocked && _phase == Phase.Run && _index < _path.Count - 1
                && Context.Cursor.Ring == _path[_index + 1].x && Context.Cursor.Sector == _path[_index + 1].y)
            {
                _pathView?.HideBefore(_index, 1f);
            }
            if (blocked) return;

            // 만남을 처음부터 다시 시작했으면 같은 깊이여도 판을 새로 짓는다.
            if (_route == null || _route.IsStale || _resetCount != _director.ResetCount) Rebuild();
            if (_phase == Phase.Plan) Plan(keyboard);
            else if (_phase == Phase.Run) Walk(keyboard);
            else if (_phase == Phase.React) React(true);
            else if (_phase == Phase.Return) Return();
        }

        /// <summary>
        /// 지금 깊이의 규칙 묶음으로 판을 새로 짓고 손보는 단계로 돌아간다.
        /// 미로의 깊이, 시선의 칸, 이 만남의 파편, _rules를 사용하며, _route, _start, _phase를 바꾸고 시선을 깊이의 바깥 고리에 둔다.
        /// </summary>
        private void Rebuild()
        {
            IrisMaze maze = Context.Maze;
            GazeCursor cursor = Context.Cursor;
            // 시선은 깊이의 가장 바깥 고리에서 출발한다. 다른 고리에 있었다면 같은 칸의 바깥 고리로 옮긴다.
            _start = new Vector2Int(maze.DepthFirstRing, cursor.Sector);
            if (cursor.Ring != _start.x) cursor.SnapTo(_start.x, _start.y);
            _placer.HideMarks();
            _route = new WallGuideRoute(maze, _start, _director.Fragments.All, _rules[Mathf.Clamp(maze.Depth, 0, _rules.Length - 1)]);
            _random = new System.Random(maze.Seed * 17 + maze.Depth);
            _resetCount = _director.ResetCount;
            _returnBlinking = false;
            _revealing = false;
            _dimmed = false;
            _spentFor = 0f;
            _phase = Phase.Plan;
            _shownVersion = -1;
        }

        /// <summary>
        /// 손보는 단계를 진행한다. 깊이에 처음 들어오면 그 깊이의 안내 글을 띄우고, 손길을 받아 길을 다시 그리며, 스페이스를 누르면 시선을 놓는다.
        /// keyboard와 입력이 풀린 뒤로 흐른 시간을 사용하며, 판, 길 표시, _phase를 바꾼다.
        /// </summary>
        private void Plan(Keyboard keyboard)
        {
            if (_hintedDepth != _route.Depth)
            {
                _hintedDepth = _route.Depth;
                if (!string.IsNullOrEmpty(_route.Rule.Hint)) Bark(_route.Rule.Hint);
            }
            _placer.TickPlacing(_route);
            if (_refusals != _placer.Refusals)
            {
                _refusals = _placer.Refusals;
                Bark(_spentText);
                GameSound.Play(SoundCue.OrbWrong, 0.35f);
            }
            // 굳은 층을 돌리려 하면 돌아가지 않는다는 것을 알린다.
            if (_frozenTries != _placer.FrozenTries)
            {
                _frozenTries = _placer.FrozenTries;
                if (Bark(_frozenText)) GameSound.Play(SoundCue.OrbWrong, 0.25f);
            }
            // 층을 돌리는 동안 보이는 길은 규칙에 따라 다르다. 돌리고 있는 층을 빠져나갈 때까지만 보이거나, 돌리기 전의 길이 옅게 남는다.
            bool held = _placer.Pending && !_route.Rule.PreviewWhileTurning;
            if (held && _route.Rule.Preview == WallGuidePreview.HeldLayer && _pathView != null)
            {
                if (_heldVersion != _route.Board.Version) ShowHeldPath(_placer.PendingBand);
            }
            else if (held && !_dimmed && _pathView != null)
            {
                _dimmed = true;
                _revealing = false;
                _pathView.TickReveal(_shownPath.Count);
                Color stale = _pathColor;
                stale.a *= 0.55f;
                _pathView.Tint(stale, _pathWidth);
            }
            if (!held && _shownVersion != _route.Board.Version) ShowPath();
            if (TickSpent()) return;
            if (_shownHover != _placer.HoverVersion) ShowHoverPath();
            TickReveal();
            if (_revealing) _pathView.HideBead();
            else _pathView.TickBead(Time.deltaTime * _beadSpeed, _glowColor, _beadDiameter);
            if (_unblockedFor < _releaseGuardSeconds || !keyboard.spaceKey.wasPressedThisFrame) return;
            // 안내 한마디가 떠 있으면 스페이스는 그 글부터 닫는다. 길이 이미 금빛이면 글을 닫고 바로 시선을 놓는다.
            bool gold = _route.ReachesGate && _route.Missed == 0 && !_placer.Pending && !_revealing;
            if (_director.DismissBark() && !gold) return;
            // 마우스로 층을 잡고 있는 동안에는 스페이스를 받지 않는다. 손을 떼는 것은 마우스를 놓을 때 한 번뿐이다.
            if (_placer.Dragging) return;
            // 층을 돌리던 중이면 스페이스는 손을 뗀 것으로 치고, 새 길을 보인 뒤에 다시 눌러야 시선을 놓는다.
            if (_placer.Pending)
            {
                _placer.Commit(_route);
                return;
            }
            // 길이 뻗어 나오는 중이면 스페이스는 남은 길을 바로 다 드러내기만 한다.
            if (_revealing)
            {
                _pathView.TickReveal(_shownPath.Count + 1);
                return;
            }
            // 모든 기억을 스치고 문에 닿는 길이어야 시선을 놓는다.
            if (!_route.ReachesGate || _route.Missed > 0)
            {
                Bark(_route.ReachesGate ? _unreadyText : _trappedText);
                GameSound.Play(SoundCue.OrbWrong, 0.35f);
                return;
            }
            Depart();
        }

        /// <summary>
        /// 손길을 다 쓰고도 길을 맞추지 못했는지 살핀다. 그 상태가 잠깐 이어지면 눈을 꾹 감게 한다.
        /// 남은 손길, 길의 상태, _spentSeconds를 사용하며, _spentFor와 _phase를 바꾸고 눈을 꾹 감기 시작했으면 true를 반환한다.
        /// </summary>
        private bool TickSpent()
        {
            bool spent = _route.TouchesLeft == 0 && !_placer.Pending && !_revealing
                && !(_route.ReachesGate && _route.Missed == 0);
            if (!spent)
            {
                _spentFor = 0f;
                return false;
            }
            _spentFor += Time.deltaTime;
            if (_spentFor < _spentSeconds) return false;
            _spentFor = 0f;
            Bark(_squeezeText);
            BeginSqueeze();
            return true;
        }

        /// <summary>
        /// 돌리고 있는 층을 빠져나갈 때까지의 길만 그린다. 그 안쪽의 길은 손을 뗄 때까지 보이지 않는다.
        /// band(돌리고 있는 층)와 _route의 길을 사용하며, 길 표시와 _shownPath, _shownReads, _heldVersion, _dimmed, _revealing을 바꾼다.
        /// </summary>
        private void ShowHeldPath(int band)
        {
            _heldVersion = _route.Board.Version;
            _dimmed = true;
            _revealing = false;
            _shownPath.Clear();
            _shownPath.AddRange(_route.Path);
            _route.CutAfterBand(_shownPath, band);
            _shownReads.Clear();
            foreach (int step in _route.Reads)
            {
                if (step < _shownPath.Count) _shownReads.Add(step);
            }
            _pathView.Show(_shownPath, _route.Board.StartDirection, _pathColor, _pathWidth);
            _pathView.ShowReads(_shownPath, _shownReads, _glowColor, _glowWidth);
        }

        /// <summary>
        /// 길이 처음으로 금빛이 되었을 때 시선을 놓는 법을 한 번만 알린다.
        /// _readyText를 사용하며, 대화 칸 글과 _readyHinted를 바꾼다.
        /// </summary>
        private void AnnounceReady()
        {
            if (_readyHinted || string.IsNullOrEmpty(_readyText)) return;
            _readyHinted = true;
            Bark(_readyText);
        }

        /// <summary>
        /// 한마디를 대화 칸에 띄운다. 같은 글을 잇달아 띄우지 않게 방금 띄운 글은 잠깐 동안 다시 띄우지 않는다.
        /// text를 사용하며, 대화 칸 글과 _lastBark, _lastBarkAt을 바꾸고 글을 띄웠으면 true를 반환한다.
        /// </summary>
        private bool Bark(string text)
        {
            if (text == _lastBark && Time.time - _lastBarkAt < 4f) return false;
            _lastBark = text;
            _lastBarkAt = Time.time;
            _director.ShowBark(text);
            return true;
        }

        /// <summary>
        /// 손보던 것을 그만두고 눈을 꾹 감게 한다. 깜빡임이 끝나면 새로 흐트러진 판에서 다시 손본다.
        /// 입력값은 없으며, 길 표시와 _returnElapsed, _returnBlinking, _phase를 바꾼다.
        /// </summary>
        private void BeginSqueeze()
        {
            _hoverView?.Hide();
            _pathView?.HideBead();
            _revealing = false;
            _returnElapsed = _returnSeconds;
            _returnBlinking = false;
            _phase = Phase.Return;
        }

        /// <summary>
        /// 뻗어 나가는 길을 조금 더 드러내고, 길이 지나간 기억에 고리를 두른다. 다 드러나면 길의 색을 결과에 맞게 바꾼다.
        /// _shownPath, _shownReads, _revealSpeed를 사용하며, 길 표시와 _litReads, _revealing, _shownReady를 바꾼다.
        /// </summary>
        private void TickReveal()
        {
            if (!_revealing) return;
            _pathView.TickReveal(Time.deltaTime * _revealSpeed);
            int lit = 0;
            while (lit < _shownReads.Count && (_shownReads[lit] <= _pathView.RevealedSteps || !_pathView.Revealing)) lit++;
            if (lit != _litReads.Count)
            {
                _litReads.Clear();
                for (int i = 0; i < lit; i++) _litReads.Add(_shownReads[i]);
                _pathView.ShowReads(_shownPath, _litReads, _glowColor, _glowWidth);
                GameSound.Play(SoundCue.OrbRiseShort, 0.3f);
            }
            if (_pathView.Revealing) return;
            _revealing = false;
            if (_revealReady)
            {
                _pathView.Tint(_readyPathColor, _pathWidth * 1.3f);
                if (!_shownReady)
                {
                    _movement.Flash(0.5f);
                    GameSound.Play(SoundCue.OrbSeat, 0.5f);
                    AnnounceReady();
                }
            }
            _shownReady = _revealReady;
        }

        /// <summary>
        /// 지금 맞춰 둔 길을 굳히고 시선을 놓는다. 걸음마다 걸리는 시간을 정해, 고리를 따라 갈수록 빨라지고 떨어지거나 돌아선 뒤에는 다시 느려지게 한다.
        /// _route의 길과 기억을 읽는 걸음을 사용하며, _path, _reads, _stepTimes, _directions, 걷기 상태, _phase를 바꾼다.
        /// </summary>
        private void Depart()
        {
            _path.Clear();
            _path.AddRange(_route.Path);
            _reads.Clear();
            _reads.AddRange(_route.Reads);
            _reaches = _route.ReachesGate;
            _directions = WallGuidePathView.Directions(_path, Context.Maze.Sectors, _route.Board.StartDirection);
            _stepTimes.Clear();
            int rolled = 0;
            for (int i = 0; i < _directions.Length; i++)
            {
                if (_path[i].x != _path[i + 1].x)
                {
                    _stepTimes.Add(_dropSeconds);
                    rolled = 0;
                    continue;
                }
                if (i > 0 && _path[i - 1].x == _path[i].x && _directions[i] != _directions[i - 1]) rolled = 0;
                _stepTimes.Add(Mathf.Lerp(_slowStepSeconds, _stepSeconds, Mathf.Clamp01(rolled / 3f)));
                rolled++;
            }
            _index = 0;
            _elapsed = 0f;
            _readNext = 0;
            _pendingBlink = false;
            _phase = Phase.Run;
            _hoverView?.Hide();
            _pathView.HideBead();
            // 돌리던 층이 화면에서 아직 따라오는 중이면 바로 제자리에 맞추고, 덜 드러난 길은 끝까지 드러낸다.
            _route.TickVisual(360f);
            // 시선을 놓는 순간 빛이 뻗는 소리를 낸다.
            GameSound.Play(SoundCue.LightBeam, 0.45f);
            if (_revealing)
            {
                _pathView.TickReveal(_path.Count);
                TickReveal();
            }
            if (_path.Count < 2) return;
            // 출발 칸에 기억이 있으면 떠나기 전에 읽는다.
            PutGaze(0, 0f);
            if (_reads.Count > 0 && _reads[0] == 0)
            {
                _readNext = 1;
                _pendingBlink = true;
            }
        }

        /// <summary>
        /// 길과 길이 지나가는 기억을 그린다. 갇히는 길, 기억이 남은 길, 모든 기억을 스치고 문에 닿는 길을 색으로 가른다.
        /// _route의 길을 사용하며, 길 표시와 _shownVersion, _shownReady를 바꾸고 길이 막 완성됐으면 시선을 반짝인다.
        /// </summary>
        private void ShowPath()
        {
            _pathView ??= new WallGuidePathView(Context.Maze, _lane);
            _shownVersion = _route.Board.Version;
            _dimmed = false;
            bool ready = _route.ReachesGate && _route.Missed == 0;
            _shownPath.Clear();
            _shownPath.AddRange(_route.Path);
            _shownReads.Clear();
            _shownReads.AddRange(_route.Reads);
            if (_route.Rule.PreviewWhileTurning)
            {
                // 돌리는 동안에도 길을 보이는 규칙에서는 길을 한 번에 그린다.
                Color color = !_route.ReachesGate ? _trappedPathColor : ready ? _readyPathColor : _pathColor;
                _pathView.Show(_shownPath, _route.Board.StartDirection, color, ready ? _pathWidth * 1.3f : _pathWidth);
                _pathView.ShowReads(_shownPath, _shownReads, _glowColor, _glowWidth);
                // 돌리는 동안 길이 기억을 새로 스치게 되면 작은 소리로 알리고, 길이 완성되면 자리 잡는 소리를 낸다.
                if (_shownReads.Count > _liveReads) GameSound.Play(SoundCue.OrbRiseShort, 0.3f);
                _liveReads = _shownReads.Count;
                if (ready && !_shownReady)
                {
                    _movement.Flash(0.5f);
                    GameSound.Play(SoundCue.OrbSeat, 0.5f);
                    AnnounceReady();
                }
                _shownReady = ready;
                _revealing = false;
                return;
            }
            // 손을 뗀 뒤에야 길을 보이는 규칙에서는 새 길이 출발 칸부터 뻗어 나가며 결과를 드러낸다.
            _pathView.Show(_shownPath, _route.Board.StartDirection, _route.ReachesGate ? _pathColor : _trappedPathColor, _pathWidth, true);
            _litReads.Clear();
            _pathView.ShowReads(_shownPath, _litReads, _glowColor, _glowWidth);
            _revealing = true;
            _revealReady = ready;
        }

        /// <summary>
        /// 마우스를 올린 자리에 손을 댔을 때의 길을 옅게 그린다.
        /// _placer의 미리보기 길을 사용하며, 미리보기 길 표시와 _shownHover를 바꾼다.
        /// </summary>
        private void ShowHoverPath()
        {
            _hoverView ??= new WallGuidePathView(Context.Maze, _lane);
            _shownHover = _placer.HoverVersion;
            if (_placer.HoverPath != null) _hoverView.Show(_placer.HoverPath, _route.Board.StartDirection, _hoverPathColor, _pathWidth * 0.6f);
            else _hoverView.Hide();
        }

        /// <summary>
        /// 굳힌 길을 따라 시선을 옮긴다. 기억의 칸에 닿으면 멈춰 읽고 눈을 깜빡인 뒤 이어 가고, 길 끝에 닿으면 도착을 처리한다.
        /// keyboard(스페이스를 누르고 있으면 빨리 간다), _path, _stepTimes, 흐른 시간을 사용하며, 시선의 자리, _index, _elapsed, _phase를 바꾼다.
        /// </summary>
        private void Walk(Keyboard keyboard)
        {
            if (_pendingBlink)
            {
                _pendingBlink = false;
                if (_blinkOnEveryRead || _route.Flips.Count > 0)
                {
                    _blinkStarted = _director.PlayBlink();
                    _reacted = false;
                    _phase = Phase.React;
                    return;
                }
            }
            if (_index >= _path.Count - 1)
            {
                Arrive();
                return;
            }
            _elapsed += Time.deltaTime * (keyboard.spaceKey.isPressed ? _hurryScale : 1f);
            while (_elapsed >= _stepTimes[_index])
            {
                _elapsed -= _stepTimes[_index];
                PutGaze(_index, 1f);
                _pathView?.HideBefore(_index, 1f);
                _index++;
                // 기억의 칸에 닿았으면 글을 닫을 때까지 그 칸에 머문 뒤 눈을 깜빡인다.
                if (_readNext < _reads.Count && _reads[_readNext] == _index)
                {
                    _readNext++;
                    _pendingBlink = true;
                    _elapsed = 0f;
                    return;
                }
                if (_index >= _path.Count - 1)
                {
                    Arrive();
                    return;
                }
                // 벽에 닿아 돌아서는 칸에서는 시선이 번쩍이고 두드리는 소리가 난다.
                if (_path[_index - 1].x == _path[_index].x && _path[_index].x == _path[_index + 1].x
                    && _directions[_index] != _directions[_index - 1])
                {
                    _movement.Flash(_bounceFlash);
                    GameSound.Play(SoundCue.OrbBounce, 0.4f);
                }
            }
            PutGaze(_index, _elapsed / _stepTimes[_index]);
            // 시선이 지나온 길은 지워, 남은 길만 금빛으로 남긴다.
            _pathView?.HideBefore(_index, _elapsed / _stepTimes[_index]);
        }

        /// <summary>
        /// 기억을 스친 뒤의 깜빡임을 진행한다. 눈이 다 감긴 순간에 뒤바뀌는 자리를 뒤집고, 깜빡임이 끝나면 다시 걷는다.
        /// finished(깜빡임이 끝나 입력이 풀렸는지)와 눈꺼풀이 감긴 정도를 사용하며, 판의 깜빡인 횟수, _reacted, _phase를 바꾼다.
        /// </summary>
        private void React(bool finished)
        {
            if (!_reacted && (finished || !_blinkStarted || _director.BlinkAmount >= 0.9f))
            {
                _reacted = true;
                _route.SetBlinks(_route.Board.Blinks + 1);
                if (_route.Flips.Count > 0) _placer.FlashFlips();
            }
            if (finished) _phase = Phase.Run;
        }

        /// <summary>
        /// 길의 한 걸음 안에서 시선을 놓을 자리를 정한다.
        /// step(걸음 번호)과 progress(그 걸음의 진행도)를 사용하며, 시선의 자리를 바꾼다.
        /// </summary>
        private void PutGaze(int step, float progress)
        {
            _pathView.Sample(_path, _directions, step, progress, out float radius, out float angle);
            _movement.Place(radius, angle);
        }

        /// <summary>
        /// 길 끝에 닿았을 때를 처리한다. 갇혔거나 읽지 못한 기억이 남았으면 출발 칸으로 돌려보내고, 모두 읽고 문에 닿았으면 문 앞 대화를 연다.
        /// _reaches와 이 깊이의 파편을 사용하며, _phase와 길 표시를 바꾼다.
        /// </summary>
        private void Arrive()
        {
            if (!_reaches || UnreadCount() > 0)
            {
                _phase = Phase.Return;
                _returnElapsed = 0f;
                _director.ShowBark(_reaches ? _missedText : _trappedText);
                return;
            }
            _phase = Phase.Gate;
            _pathView.Hide();
            _pathView.HideReads();
            _placer.HideMarks();
            if (_route.Gate != null) _director.TouchGate(_route.Gate);
        }

        /// <summary>
        /// 기억을 남긴 채 문에 닿은 뒤를 진행한다. 잠깐 머문 뒤 눈을 꾹 감게 하고, 깜빡임이 끝나면 다시 손보는 단계로 돌아간다.
        /// 흐른 시간과 _returnSeconds를 사용하며, _returnElapsed, _returnBlinking, _phase를 바꾼다.
        /// </summary>
        private void Return()
        {
            if (_returnBlinking)
            {
                Settle(true);
                return;
            }
            _returnElapsed += Time.deltaTime;
            if (_returnElapsed < _returnSeconds) return;
            _returnBlinking = true;
            _settled = false;
            _blinkStarted = _director.PlayBlink();
            if (!_blinkStarted) Settle(true);
        }

        /// <summary>
        /// 눈이 다 감긴 순간에 시선을 출발 칸으로 돌려보내고 돌릴 수 있는 층을 다시 흐트러뜨린다. 읽은 기억은 읽은 채로 남는다.
        /// finished(깜빡임이 끝나 입력이 풀렸는지)와 눈꺼풀이 감긴 정도를 사용하며, 시선의 자리, 판의 층 회전과 기억 목록, _settled, _phase를 바꾼다.
        /// </summary>
        private void Settle(bool finished)
        {
            if (!_settled && (finished || !_blinkStarted || _director.BlinkAmount >= 0.9f))
            {
                _settled = true;
                Context.Cursor.SnapTo(_start.x, _start.y);
                _route.Shuffle(_random);
                _route.Retarget(_director.Fragments.All);
            }
            if (!finished) return;
            _returnBlinking = false;
            _movement.Flash(0.6f);
            _phase = Phase.Plan;
        }

        /// <summary>
        /// 지금 깊이에서 아직 읽지 않은 파편의 수를 센다.
        /// 이 만남의 파편과 미로의 깊이 범위를 사용하며, 읽지 않은 파편의 수를 반환한다.
        /// </summary>
        private int UnreadCount()
        {
            int count = 0;
            foreach (MemoryFragment fragment in _director.Fragments.All)
            {
                if (!fragment.Collected && Context.Maze.InDepth(fragment.Ring)) count++;
            }
            return count;
        }
    }
}
