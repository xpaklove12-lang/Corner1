using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>진입 연출이 끝난 뒤 선택한 고리만 돌리고 모든 빛이 연결되면 봉인을 연다.</summary>
    public sealed class IrisBeams : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private IrisView _view;
        [SerializeField] private IrisLabels _labels;

        [Header("광선 문제")]
        [SerializeField] private IrisBeamStage[] _stages;
        [SerializeField, Min(1)] private int _firstStage = 1;
        [SerializeField, Range(0.1f, 0.49f)] private float _blockHalfWidth = 0.28f;
        [SerializeField, Min(0.05f)] private float _holdInterval = 0.24f;
        [SerializeField, Min(0.05f)] private float _tearFillSeconds = 0.42f;
        [SerializeField, Min(0.05f)] private float _tearDrainSeconds = 0.26f;

        [Header("동공 안으로 넘어가는 시간 (초)")]
        [Tooltip("표적을 남기고 선이 풀려 동공으로 흡수될 때까지")]
        [SerializeField, Min(0.1f)] private float _finishDelay = 1.4f;
        [SerializeField, Min(0.1f)] private float _gemSeconds = 0.92f;
        [SerializeField, Min(0.1f)] private float _openSeconds = 0.85f;

        private RingMazePlayer _player;
        private IrisConsultation _consultation;
        private int _stage;
        private bool _solved;
        private bool _inPassage;
        private int _held;
        private float _repeat;
        private bool _dragging;
        private Vector2 _origin;
        private float _dragSteps;
        private bool[] _lit;
        private bool[] _previousLit;
        private int _bentRing;
        private int _previousBentRing;
        private bool _firstFrame;
        private float _tearLevel;

        private IrisBeamStage Current => _stages[_stage];
        private RingMaze Maze => _view.Maze;
        private string Prompt => Current.HasTear
            ? (_tearLevel < 1f ? "iris.tearFill" : _bentRing < 0 ? "iris.tearBend" : "iris.tearAim")
            : Current.HasDeflector ? "iris.beamBend" : "iris.beamAim";
        private bool Last => _stage + 1 == _stages.Length;
        private bool HasGimmick => Current.HasDeflector || Current.HasTear;
        private int First => Mathf.Clamp(_firstStage - 1, 0, _stages.Length - 1);

        /// <summary>player와 선택적인 consultation을 연결하고 상담은 stage부터, 단독 실행은 지정한 판부터 조작을 시작한다.</summary>
        internal void Prepare(RingMazePlayer player, IrisConsultation consultation, int stage = 0)
        {
            _player = player;
            _consultation = consultation;
            Begin(_consultation != null ? stage : First, true);
            enabled = true;
        }

#if UNITY_EDITOR
        /// <summary>편집 중인 첫 판의 고리와 빛을 실제 경로로 그리며 성공 판정과 입력은 시작하지 않는다.</summary>
        internal void DrawPreview()
        {
            if (_stages.Length == 0) return;
            IrisBeamStage stage = _stages[First];
            if (stage.Layout.RingCount < 2 || stage.Layout.NodeCount != stage.Layout.RingCount ||
                stage.Goals.Length == 0 || ((stage.HasDeflector || stage.HasTear) && stage.DeflectorRing >= stage.Layout.RingCount)) return;
            Begin(First);
            DrawPaths();
            _labels.Preview(_stage, _stages.Length, Prompt);
        }
#endif

        /// <summary>stage의 배치와 판정을 초기화한다. 새 판으로 진입할 때만 deferBend로 굴절 벽을 뒤에 그린다.</summary>
        private void Begin(int stage, bool deferBend = false)
        {
            _stage = stage;
            _solved = false;
            _dragging = false;
            _held = 0;
            _lit = new bool[Current.Goals.Length];
            _previousLit = new bool[_lit.Length];
            _firstFrame = true;
            _tearLevel = 0f;
            _view.Prepare(Current, _blockHalfWidth);
            if (HasGimmick && !deferBend) _view.CreateDeflector(Current);
        }

        void Update()
        {
            if (!_player.IsOnNode || _inPassage || (HasGimmick && !_view.DeflectorVisible)) return;
            Keyboard kb = Keyboard.current;
            if (_solved)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    _view.ClearGems();
                    Begin(0);
                }
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                Begin(_stage);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || _dragging))
            {
                Drag(mouse);
                return;
            }
            if (kb == null) return;
            int step = (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ? 1 : 0)
                - (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step != 0)
            {
                int count = Current.Layout.RingCount;
                SelectRing((Maze.SelectedRing + step + count) % count);
            }

            bool left = kb.aKey.isPressed || kb.leftArrowKey.isPressed || kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
            bool right = kb.dKey.isPressed || kb.rightArrowKey.isPressed || kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
            int direction = left == right ? 0 : right ? 1 : -1;
            _repeat -= Time.deltaTime;
            if (direction != 0 && (_held != direction || _repeat <= 0f))
            {
                Turn(direction);
                _repeat = _holdInterval;
            }
            _held = direction;
        }

        /// <summary>조작할 고리 ring이 바뀌면 선택 표시를 옮기고 연속 회전을 풀며 선택음을 낸다.</summary>
        private void SelectRing(int ring)
        {
            if (Maze.SelectedRing == ring) return;
            Maze.SelectedRing = ring;
            _held = 0;
            GameSound.Play(SoundCue.RingSelect);
        }

        /// <summary>현재 고리를 입력한 steps만큼 돌리고 회전음을 한 번 낸다.</summary>
        private void Turn(int steps)
        {
            Maze.Turn(Maze.SelectedRing, steps);
            GameSound.Play(SoundCue.RingLayerTurn);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            _dragging = false;
            _held = 0;
        }

        /// <summary>mouse가 누른 고리를 선택하고 누적한 드래그 각도를 회전 칸으로 변환한다.</summary>
        private void Drag(Mouse mouse)
        {
            Vector2 point = _view.BoardPoint(mouse.position.ReadValue());
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!_view.TryRing(point.magnitude, out int ring)) return;
                SelectRing(ring);
                _dragSteps = 0f;
            }
            else if (point.sqrMagnitude > 0.001f && _origin.sqrMagnitude > 0.001f)
            {
                _dragSteps -= Vector2.SignedAngle(_origin, point) * Current.Layout.Sectors / 360f;
                int delta = Mathf.RoundToInt(_dragSteps);
                if (delta != 0) Turn(delta);
                _dragSteps -= delta;
            }
            _origin = point;
            _dragging = mouse.leftButton.isPressed;
        }

        void LateUpdate()
        {
            if (!_player.IsOnNode || _inPassage) return;
            if (HasGimmick && !_view.DeflectorVisible)
            {
                DrawPaths();
                StartCoroutine(RevealBend());
                return;
            }
            if (!_solved) Connect();
            if (!_inPassage) _labels.Show(_stage, _stages.Length, _solved, Prompt);
        }

        /// <summary>현재 발사점에서 표적까지 경로를 다시 그린다. 회전과 드래그가 끝났을 때 모든 표적이 켜졌으면 봉인을 연다.</summary>
        private void Connect()
        {
            DrawPaths();
            if (Maze.IsTurning || _dragging) return;
            bool complete = System.Array.IndexOf(_lit, false) < 0 && (!Current.HasTear || _bentRing >= 0);
            if (!_firstFrame && !complete)
            {
                if (_bentRing >= 0 && _bentRing != _previousBentRing)
                    GameSound.Play(SoundCue.SoulWarp, 0.45f);
                else
                    for (int i = 0; i < _lit.Length; i++)
                    {
                        if (!_lit[i] || _previousLit[i]) continue;
                        GameSound.Play(SoundCue.SoulLand, 0.6f);
                        break;
                    }
            }
            _firstFrame = false;
            _previousBentRing = _bentRing;
            (_previousLit, _lit) = (_lit, _previousLit);
            if (!complete) return;
            _solved = true;
            StartCoroutine(PassStage());
        }

        /// <summary>현재 판의 기억 조각이 맺히면 연결된 상담을 마친 뒤 다음 판을 열거나 상담실로 돌아간다.</summary>
        private IEnumerator PassStage()
        {
            _inPassage = true;
            bool final = Last;
            _view.StartPassage();
            for (float elapsed = 0f; elapsed < _finishDelay; elapsed += Time.deltaTime)
            {
                float t = elapsed / _finishDelay;
                _view.Pull(t);
                _labels.SetVisibility(1f - Mathf.SmoothStep(0f, 1f, t * 5f));
                yield return null;
            }
            _labels.SetVisibility(0f);
            _view.Pull(1f);
            _view.Collect(_stage, final);
            yield return AnimateGem(0f, 0.5f);
            if (_consultation != null)
            {
                yield return _consultation.Read(_stage, _stages.Length, _view);
                if (!final && _stages[_stage + 1].HasTear) GameSound.EnterDaltonMemory();
            }
            yield return AnimateGem(0.5f, 1f);
            if (!final)
            {
                Begin(_stage + 1, true);
                DrawPaths();
            }
            _view.StartOpening(final);
            bool returning = final && _consultation != null;
            bool noticeBend = !final && HasGimmick;
            if (!returning) _labels.Show(_stage, _stages.Length, final, Prompt);
            for (float elapsed = 0f; elapsed < _openSeconds; elapsed += Time.deltaTime)
            {
                float t = elapsed / _openSeconds;
                _view.Expand(t, final);
                if (!returning && !noticeBend)
                    _labels.SetVisibility(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.96f, t)));
                yield return null;
            }
            _view.Expand(1f, final);
            if (returning)
            {
                _consultation.Finish();
                yield break;
            }
            if (noticeBend)
            {
                yield return RevealBend();
                yield break;
            }
            _labels.SetVisibility(1f);
            _inPassage = false;
        }

        /// <summary>기본 배치가 드러난 뒤 파동이 모인 곳에 굴절 벽을 만들고 빛을 다시 그린다. 독백이 끝나야 조작을 허용한다.</summary>
        private IEnumerator RevealBend()
        {
            _inPassage = true;
            _labels.SetVisibility(0f);
            if (Current.HasTear)
            {
                yield return new WaitForSeconds(_view.TearDelay);
                Coroutine notice = _consultation != null ? StartCoroutine(_consultation.NoticeTear()) : null;
                yield return _view.FormTear(Current);
                DrawPaths();
                if (notice != null) yield return notice;
            }
            else
            {
                yield return _view.FocusSurge(Current);
                _view.CreateDeflector(Current);
                DrawPaths();
                GameSound.Play(SoundCue.SoulWarp, 0.45f);
                yield return _view.Dissipate();
                if (_consultation != null) yield return _consultation.NoticeBend();
            }
            _labels.Show(_stage, _stages.Length, false, Prompt);
            _labels.SetVisibility(1f);
            _inPassage = false;
        }

        /// <summary>기억 조각의 진행률을 from에서 to까지 지정된 연출 속도로 바꾸고 마지막 모습으로 유지한다.</summary>
        private IEnumerator AnimateGem(float from, float to)
        {
            for (float t = from; t < to; t += Time.deltaTime / _gemSeconds)
            {
                _view.ShowGem(t, _consultation != null);
                yield return null;
            }
            _view.ShowGem(to, _consultation != null);
        }

        /// <summary>빛이 닿는 동안 눈물을 채우고 끊기면 비운다. 공급이 있고 가득 찼을 때만 굴절을 허용한다.</summary>
        private bool FillTear(bool fed)
        {
            float seconds = fed ? _tearFillSeconds : _tearDrainSeconds;
            _tearLevel = Mathf.MoveTowards(_tearLevel, fed ? 1f : 0f, Time.deltaTime / seconds);
            _view.DrawTear(_tearLevel);
            return fed && _tearLevel >= 1f;
        }

        /// <summary>눈물에 닿는 빛을 먼저 정하고 각 고리의 실제 경로와 켜진 표적 목록을 갱신한다.</summary>
        private void DrawPaths()
        {
            System.Array.Clear(_lit, 0, _lit.Length);
            _bentRing = -1;
            bool visible = _view.DeflectorVisible;
            int source = visible ? Current.TearSource(Maze, _blockHalfWidth) : -1;
            bool bend = visible && (!Current.HasTear || FillTear(source >= 0));
            for (int ring = 0; ring < Current.Layout.RingCount; ring++)
            {
                IrisBeamPath path = Current.Trace(Maze, ring, _blockHalfWidth, _view.GoalRadius, visible, bend);
                if (path.Bend.HasValue) _bentRing = ring;
                if (path.Target >= 0) _lit[path.Target] = true;
                _view.DrawRay(ring, path, ring == source);
            }
            _view.LightTargets(_lit);
        }
    }
}
