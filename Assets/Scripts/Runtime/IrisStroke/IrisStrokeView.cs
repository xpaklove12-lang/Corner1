using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 한붓그리기의 그림과 화면 자리. 길, 점, 동공 입구, 그은 선과 반대편 선을 LineRenderer로 그리고, 길 위의 자리를 계산한다.
    /// 이 오브젝트의 원점이 홍채 중심이다.
    /// </summary>
    public class IrisStrokeView : MonoBehaviour
    {
        private const int ARC_SEGMENTS = 20;
        private const int CIRCLE_SEGMENTS = 96;
        private const int ROUND_VERTICES = 12;

        [Header("연결")]
        [Tooltip("선을 그리는 재질")]
        [SerializeField] private Material _material;

        [Header("크기")]
        [Tooltip("선이 들어오는 홍채 가장자리의 반지름")]
        [SerializeField, Min(0.1f)] private float _rimRadius = 3.7f;
        [Tooltip("가장 바깥 동그란 길의 반지름")]
        [SerializeField, Min(0.1f)] private float _outerRadius = 3.25f;
        [Tooltip("가장 안쪽 동그란 길의 반지름")]
        [SerializeField, Min(0.1f)] private float _innerRadius = 1.75f;
        [Tooltip("동공의 반지름")]
        [SerializeField, Min(0.1f)] private float _pupilRadius = 1.05f;

        [Header("길")]
        [SerializeField] private Color _trackColor = new Color(0.36f, 0.42f, 0.5f, 1f);
        [SerializeField, Min(0.01f)] private float _trackWidth = 0.1f;

        [SerializeField] private IrisStrokePoints _points = new IrisStrokePoints();

        [Header("동공")]
        [Tooltip("동공 테두리의 색")]
        [SerializeField] private Color _closedColor = new Color(0.78f, 0.84f, 0.92f, 1f);
        [SerializeField, Min(0.01f)] private float _pupilLineWidth = 0.07f;

        [SerializeField] private IrisStrokeEntrance _entrance = new IrisStrokeEntrance();

        [Header("선")]
        [SerializeField] private Color _strokeColor = new Color(0.75f, 0.93f, 1f, 1f);
        [Tooltip("반대편에 따라 생기는 선의 색")]
        [SerializeField] private Color _oppositeColor = new Color(1f, 0.45f, 0.5f, 1f);
        [SerializeField, Min(0.01f)] private float _strokeWidth = 0.16f;
        [Tooltip("시작점의 크기")]
        [SerializeField, Min(0.01f)] private float _startSize = 0.42f;
        [Tooltip("막혔을 때 선 끝이 끊긴 자리 너머로 더 나갔다 튕겨 오는 거리 (입구 길의 길이에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _bounceReach = 0.2f;
        [Tooltip("막혔을 때 선 끝이 튕기고 남은 점의 고리가 조여드는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _bounceSeconds = 0.5f;
        [Tooltip("선 끝의 크기")]
        [SerializeField, Min(0.01f)] private float _tipSize = 0.24f;

        [Header("완성")]
        [SerializeField] private IrisStrokeRun _run = new IrisStrokeRun();

        [SerializeField] private IrisStrokeGlow _glow = new IrisStrokeGlow();

        [SerializeField] private IrisStrokeLight _light = new IrisStrokeLight();

        [Header("선이 쫓아가는 빠르기")]
        [SerializeField] private IrisStrokeTrace _trace = new IrisStrokeTrace();

        [Header("반짝임")]
        [SerializeField] private IrisStrokeSparkle _sparkle = new IrisStrokeSparkle();

        [Header("나타나는 장면")]
        [SerializeField] private IrisStrokeAppear _appear = new IrisStrokeAppear();

        [Header("그리는 순서")]
        [Tooltip("길의 Sorting Order. 동공 테두리, 점, 선, 선 끝, 반짝임은 이 위에 차례로 쌓인다")]
        [SerializeField] private int _sortingOrder;

        private IrisStrokeBoard _board;
        // 지금 스테이지의 그림을 모두 담는 오브젝트
        private GameObject _drawing;
        // 길마다 잇는 두 갈림길과 그 선, 마지막으로 그린 정도
        private readonly List<(LineRenderer Line, int A, int B)> _tracks = new List<(LineRenderer Line, int A, int B)>();
        private readonly List<float> _drawnAmounts = new List<float>();
        private LineRenderer _pupilRing;
        private Stroke _own;
        // 반대편 선. 반대편 선이 없는 스테이지에서는 비어 있다.
        private Stroke _opposite;
        // 완성된 선을 달리는 빛이 지나온 점의 수
        private int _runPoints;
        // 달리는 빛이 잠깐 멈출 갈림길의 순서. 작은 것부터 담는다.
        private readonly List<int> _runStops = new List<int>();
        // 막힌 뒤 선 끝이 튕기는 동안 남은 정도 (1~0)
        private float _bounce;
        // 이번 프레임에 막혔는지. 막힌 프레임에는 시간을 줄이지 않아 동공이 한 번 움찔한다.
        private bool _isBounceNew;

        /// <summary>선이 동공에 닿고 동공에 금이 다 퍼져 동공을 깨뜨릴 때가 됐는지</summary>
        public bool IsFinished => _light.IsCracked;
        /// <summary>보이는 선까지 동공에 닿았는지</summary>
        public bool HasArrived => _board.IsSolved && _trace.IsCaughtUp;
        /// <summary>선을 따라 달려간 빛까지 동공에 닿아 동공에 금이 갈 때가 됐는지</summary>
        public bool HasLightArrived => _run.HasArrived;
        /// <summary>선이 동공에 들어가기 바로 앞 갈림길의 자리. 선이 동공에 닿은 뒤에 쓴다</summary>
        public Vector2 GatePosition => SpotPosition(_board.Path[_board.Path.Count - 2]);
        /// <summary>새 스테이지가 나타나는 중이라 아직 그을 수 없는지</summary>
        public bool IsAppearing => _appear.IsPlaying;
        /// <summary>선이 들어오는 홍채 가장자리의 반지름</summary>
        public float RimRadius => _rimRadius;
        /// <summary>동공의 반지름</summary>
        public float PupilRadius => _pupilRadius;
        /// <summary>이번 프레임에 빛이 박히거나 선이 막혀 동공이 움찔해야 하는지</summary>
        public bool PupilWasHit => _light.WasHit || _bounce >= 1f;

        void OnDestroy()
        {
            if (_board == null) return;
            _light.Release();
            _points.Release();
            _glow.Release();
        }

        /// <summary>
        /// 스테이지의 길, 점, 동공과 빈 선을 만들고 나타나는 장면을 시작한다. 앞 스테이지의 그림은 TakeDrawing으로 이미 떼어 간 것으로 본다.
        /// board와 크기, 색 설정을 사용하며, 자식 오브젝트와 그 LineRenderer를 새로 만든다.
        /// </summary>
        public void Build(IrisStrokeBoard board)
        {
            _drawing = new GameObject("그림");
            _drawing.transform.SetParent(transform, false);
            _drawing.layer = gameObject.layer;
            _tracks.Clear();
            _drawnAmounts.Clear();
            _entrance.Clear(_trackColor);
            _run.Reset();
            _runPoints = 0;
            _bounce = 0f;
            _board = board;
            _trace.Reset(board.Start);
            for (int index = 0; index <= board.Pupil; index++)
            {
                foreach (int other in board.Links(index))
                {
                    if (other < index) continue;
                    bool entrance = other == board.Pupil;
                    LineRenderer track = NewLine(entrance ? "동공 입구" : "길", 0, _trackWidth, _trackColor);
                    if (entrance)
                    {
                        LineRenderer outer = NewLine("동공 입구", 0, _trackWidth, _trackColor);
                        LineRenderer flow = NewLine("흘러 들어가는 빛", 1, _trackWidth, Color.white);
                        _entrance.Add(index, LinkPosition(other, index, 0f), SpotPosition(index), track, outer, flow);
                        continue;
                    }
                    _tracks.Add((track, index, other));
                    _drawnAmounts.Add(0f);
                }
            }

            _pupilRing = NewLine("동공 테두리", 1, _pupilLineWidth, _closedColor);
            Shapes.SetCircle(_pupilRing, _pupilRadius, CIRCLE_SEGMENTS);
            _own = NewStroke(false, _strokeColor);
            _opposite = board.IsMirrored ? NewStroke(true, _oppositeColor) : null;
            _sparkle.Prepare(transform, _sortingOrder + 15);
            _points.Prepare(transform, _material, _sortingOrder + 1, _sparkle);
            _points.Build(_drawing.transform, board, this);
            _glow.Prepare(transform, _sortingOrder + 2);
            _light.Prepare(transform, _material, _sortingOrder, _sparkle);
            _light.Build(_drawing.transform, board, this);
            _appear.Begin(board, this);
            // 만든 프레임에 다 자란 그림이 한 번 비치지 않게 바로 그린다.
            Paint(board.Head, 0f);
        }

        /// <summary>
        /// 점과 선, 동공의 빛, 금을 비우고 지금 그림을 통째로 떼어 준다. 다시 Build를 부를 때까지 Paint를 부르지 않는다.
        /// 입력값은 없으며, 그림 묶음을 반환하고 _drawing을 비운다.
        /// </summary>
        public GameObject TakeDrawing()
        {
            GameObject drawing = _drawing;
            _drawing = null;
            _light.Clear();
            _points.Clear();
            _glow.Clear();
            return drawing;
        }

        /// <summary>
        /// 점을 덜 모은 채 동공에 들어가려는 선을 막는다. 선 끝이 튕기고 남은 점의 고리가 조여든다. 이미 튕기는 중이면 그대로 둔다.
        /// 입력값은 없으며, _bounce를 바꾸고 막히는 소리를 낸다.
        /// </summary>
        public void Block()
        {
            if (_bounce > 0f) return;
            _bounce = 1f;
            _isBounceNew = true;
            GameSound.Play(SoundCue.SoulBlocked);
        }

        /// <summary>
        /// 갈림길을 보이는 선이나 그 반대편 선이 지났는지 확인한다.
        /// index와 _trace를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        public bool IsTraced(int index) => IsOnTrace(index) || (_board.IsMirrored && IsOnTrace(_board.Opposite(index)));

        /// <summary>
        /// 점을 선이 몇 번째로 지났는지 찾는다. 반대편 선이 지난 점은 그 짝을 플레이어의 선이 지난 순서로 본다.
        /// point와 _board의 선을 사용하며, 선의 시작에서부터의 순서를 반환한다.
        /// </summary>
        private int StrokeOrder(int point)
        {
            int passed = _board.IsOwn(point) ? point : _board.Opposite(point);
            int order = 0;
            while (_board.Path[order] != passed) order++;
            return order;
        }

        /// <summary>
        /// 지금 길과 선, 점, 동공을 그린다. 나타나는 장면이면 그 시간을 흘린다. 매 프레임 부른다.
        /// 선 끝이 향하는 갈림길 target, 그 길을 간 정도 progress를 사용하며, 모든 그림의 모양과 색을 바꾼다.
        /// </summary>
        public void Paint(int target, float progress)
        {
            if (_appear.IsPlaying)
            {
                _appear.Tick(Time.deltaTime);
                PaintTracks();
            }
            _bounce = _isBounceNew ? _bounce : Mathf.MoveTowards(_bounce, 0f, Time.deltaTime / _bounceSeconds);
            _isBounceNew = false;
            if (_bounce > 0f && progress <= 0f && _board.CanReachPupil)
            {
                target = _board.Pupil;
                // 앞의 절반 동안 나갔다 돌아오고, 나머지는 점만 움직인다.
                progress = Mathf.Min(0.95f, 1f - _light.GapTo + _bounceReach) * Mathf.Sin(Mathf.PI * Mathf.Clamp01((1f - _bounce) * 2f));
            }
            _trace.Follow(_board.Path, target, progress, LinkLength, Time.deltaTime);
            if (HasArrived) RunLight();
            _glow.Begin();
            PaintStroke(_own);
            if (_opposite != null) PaintStroke(_opposite);
            _glow.End();
            _points.Paint(Time.deltaTime, _bounce, PassedColor, _appear.SpotAmount);
            _light.Tick(Time.deltaTime, _appear.CoreAmount);
            PaintPupil();
        }

        /// <summary>
        /// 갈림길의 자리를 구한다. 동공은 가운데를 자리로 쓴다.
        /// index와 크기 설정을 사용하며, 홍채 중심 기준 자리를 반환한다.
        /// </summary>
        public Vector2 SpotPosition(int index)
        {
            return index == _board.Pupil ? Vector2.zero : (Vector2)Shapes.Polar(RadiusOf(index), AngleOf(index));
        }

        /// <summary>
        /// 두 갈림길을 잇는 길 위의 자리를 구한다. 같은 층이면 원을 따라, 다른 층이면 곧게 간다. 동공으로 가는 길은 동공 가장자리에서 끝난다.
        /// from, to와 간 정도 t(0~1)를 사용하며, 홍채 중심 기준 자리를 반환한다.
        /// </summary>
        public Vector2 LinkPosition(int from, int to, float t)
        {
            if (from == to) return SpotPosition(from);
            if (_board.RingOf(from) == _board.RingOf(to)) return Shapes.Polar(RadiusOf(from), AngleOf(from) + ArcDegrees(from, to) * t);
            return Shapes.Polar(Mathf.Lerp(RadiusOf(from), RadiusOf(to), t), AngleOf(Mathf.Min(from, to)));
        }

        /// <summary>
        /// 두 갈림길을 잇는 길의 길이를 구한다.
        /// from, to와 크기 설정을 사용하며, 길이를 반환한다.
        /// </summary>
        public float LinkLength(int from, int to)
        {
            if (_board.RingOf(from) != _board.RingOf(to)) return Mathf.Abs(RadiusOf(from) - RadiusOf(to));
            return RadiusOf(from) * Mathf.Abs(ArcDegrees(from, to)) * Mathf.Deg2Rad;
        }

        /// <summary>
        /// 두 갈림길을 잇는 길에서 마우스에 가장 가까운 자리를 찾는다.
        /// from, to와 홍채 중심 기준 자리 position을 사용하며, 그 자리까지 간 정도(0~1)를 반환하고 거리를 distance에 담는다.
        /// </summary>
        public float NearestOnLink(int from, int to, Vector2 position, out float distance)
        {
            float t;
            if (_board.RingOf(from) == _board.RingOf(to))
            {
                float angle = Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg;
                t = Mathf.Clamp01(Mathf.DeltaAngle(AngleOf(from), angle) / ArcDegrees(from, to));
            }
            else
            {
                float along = Vector2.Dot(position, Shapes.Polar(1f, AngleOf(Mathf.Min(from, to))));
                t = Mathf.InverseLerp(RadiusOf(from), RadiusOf(to), along);
            }
            distance = Vector2.Distance(position, LinkPosition(from, to, t));
            return t;
        }

        /// <summary>
        /// 동공 안의 자리를 동공 가장자리로 옮긴다. 선은 동공 가장자리에서 끝나므로 마우스가 동공 안에 있어도 가장자리를 가리킨 것으로 본다.
        /// 홍채 중심 기준 자리 position과 동공 반지름을 사용하며, 옮긴 자리를 반환한다. 동공 밖이면 그대로 반환한다.
        /// </summary>
        public Vector2 OutsidePupil(Vector2 position)
        {
            return position.magnitude < _pupilRadius && position != Vector2.zero ? position.normalized * _pupilRadius : position;
        }

        /// <summary>
        /// 자리 하나가 가리키는 갈림길을 찾는다. 동공 안은 모두 동공으로 본다.
        /// 홍채 중심 기준 자리 position과 갈림길을 가리킨 것으로 볼 거리 radius를 사용하며, 가장 가까운 번호를 반환한다. 없으면 -1을 반환한다.
        /// </summary>
        public int SpotAt(Vector2 position, float radius)
        {
            if (position.magnitude < _pupilRadius) return _board.Pupil;
            int nearest = -1;
            for (int index = 0; index < _board.Pupil; index++)
            {
                float distance = Vector2.Distance(position, SpotPosition(index));
                if (distance > radius) continue;
                radius = distance;
                nearest = index;
            }
            return nearest;
        }

        /// <summary>
        /// 길을 나타나는 장면에서 그어진 만큼만 그리고, 그어지는 끝에서 반짝임을 날린다. 장면이 끝나면 모두 다 그려진다.
        /// _appear와 _tracks를 사용하며, 길의 모양과 보이는지, _drawnAmounts, 반짝임을 바꾼다.
        /// </summary>
        private void PaintTracks()
        {
            for (int i = 0; i < _tracks.Count; i++)
            {
                (LineRenderer line, int a, int b) = _tracks[i];
                float amount = _appear.LinkAmount(a, b, out int from, out int to);
                line.enabled = amount > 0f;
                if (amount <= _drawnAmounts[i]) continue;
                SetLink(line, from, to, amount);
                _sparkle.Emit(transform.TransformPoint(LinkPosition(from, to, _drawnAmounts[i])), transform.TransformPoint(LinkPosition(from, to, amount)));
                _drawnAmounts[i] = amount;
            }
        }

        /// <summary>
        /// 홍채 가장자리에서 선 끝까지 선 하나를 그린다. 반대편 선은 모든 자리를 정반대로 옮겨 그린다. 선이 끝나면 달리는 빛이 지나간 곳부터 가늘고 뜨거운 빛줄기로 바뀐다.
        /// stroke와 _trace의 선, _run을 사용하며, stroke의 조각, 시작점, 선 끝, 달리는 빛과 번지는 빛을 바꾼다.
        /// </summary>
        private void PaintStroke(Stroke stroke)
        {
            IReadOnlyList<int> path = _trace.Path;
            float progress = _trace.Progress;
            int used = 0;
            int start = Side(stroke, _board.Start);
            int head = Side(stroke, path[path.Count - 1]);
            int target = Side(stroke, _trace.Target);
            // 나타나는 장면에서는 눈 가장자리에서 시작점까지 들어온다.
            float entered = _appear.StrokeAmount;
            Vector3 rim = Shapes.Polar(_rimRadius, AngleOf(start));
            SetStraight(StrokePart(stroke, used++), rim, Vector3.Lerp(rim, SpotPosition(start), entered));
            for (int i = 1; i < path.Count; i++) SetLink(StrokePart(stroke, used++), Side(stroke, path[i - 1]), Side(stroke, path[i]), 1f);
            if (progress > 0f) SetLink(StrokePart(stroke, used++), head, target, progress);

            Vector3 tip = LinkPosition(head, target, progress);
            for (int i = 0; i < stroke.Parts.Count; i++)
            {
                stroke.Parts[i].enabled = i < used && entered > 0f;
                PaintPart(stroke, i);
            }
            Shapes.SetColor(stroke.StartMark, ColorAt(stroke, 0));
            Shapes.SetColor(stroke.Tip, ColorAt(stroke, path.Count - 1));
            stroke.Tip.transform.localPosition = tip;
            stroke.StartMark.widthMultiplier = Mathf.Lerp(_startSize, _points.EarnedSize, RimAmount) * entered;
            stroke.Tip.widthMultiplier = _tipSize * entered;
            PaintRun(stroke);
        }

        /// <summary>
        /// 선의 조각 하나를 칠한다. 달리는 빛이 다 지난 조각은 가늘고 뜨거운 빛줄기로, 지나는 중인 조각은 아직 지나지 않은 쪽만 원래 색으로 그린다.
        /// stroke와 조각 번호 index, _run을 사용하며, 조각의 색과 두께, 모양, 번지는 빛을 바꾼다.
        /// </summary>
        private void PaintPart(Stroke stroke, int index)
        {
            LineRenderer part = stroke.Parts[index];
            // 조각 0은 가장자리에서 시작점까지이고, 조각 i는 i번째 갈림길에서 끝난다.
            if (index == 0)
            {
                part.widthMultiplier = Mathf.Lerp(_strokeWidth, _run.Width, RimAmount);
                if (_run.Passed < 0)
                {
                    Shapes.SetColor(part, stroke.Color);
                    return;
                }
                Shapes.SetColor(part, Color.Lerp(stroke.Color, ColorAt(stroke, 0), RimAmount));
                _glow.Add(part, _run.HeatAt(0) * RimAmount, _run.HeatAt(0));
                return;
            }
            if (index <= _run.Passed)
            {
                float from = _run.HeatAt(index - 1);
                float to = _run.HeatAt(index);
                part.widthMultiplier = _run.Width;
                part.startColor = _run.ColorOf(from);
                part.endColor = _run.ColorOf(to);
                _glow.Add(part, from, to);
                return;
            }
            part.widthMultiplier = _strokeWidth;
            Shapes.SetColor(part, stroke.Color);
            if (!_run.IsRunning || index != _run.Passed + 1) return;
            IReadOnlyList<int> path = _trace.Path;
            SetLink(part, Side(stroke, path[index]), Side(stroke, path[index - 1]), 1f - _run.Along);
        }

        /// <summary>
        /// 완성된 선을 따라 빛을 나아가게 하고, 빛이 이번 프레임에 지난 점을 번쩍이게 하고 동공으로 빛줄기를 쏜다.
        /// _run과 _trace의 선, 판의 점을 사용하며, _run의 진행과 _runPoints, 점의 번쩍임, _light의 빛줄기, 반짝임을 바꾼다.
        /// </summary>
        private void RunLight()
        {
            int before = _run.Passed;
            float along = _run.Along;
            if (before < 0) FindRunStops();
            _run.Tick(_trace.Path, LinkLength, _runStops, Time.deltaTime);
            foreach (int point in _board.Points)
            {
                int order = StrokeOrder(point);
                if (order <= before || order > _run.Passed) continue;
                _points.Flash(point);
                _light.Shoot(point);
                _runPoints++;
            }
            if (before < 0 || before >= _trace.Path.Count - 1) return;
            EmitRun(_own, before, along);
            if (_opposite != null) EmitRun(_opposite, before, along);
        }

        /// <summary>
        /// 달리는 빛이 멈출 곳을 모은다. 두 선이 같은 때에 지나는 점들은 한 번만 멈춘다.
        /// 판의 점과 그은 선을 사용하며, _runStops를 새로 채운다.
        /// </summary>
        private void FindRunStops()
        {
            _runStops.Clear();
            foreach (int point in _board.Points)
            {
                int order = StrokeOrder(point);
                if (!_runStops.Contains(order)) _runStops.Add(order);
            }
            _runStops.Sort();
        }

        /// <summary>
        /// 빛이 이번 프레임에 지나간 자리에 반짝임을 흩날린다.
        /// stroke, 앞 프레임에 마지막으로 지난 갈림길의 순서 before와 거기서 간 정도 along, _run을 사용하며, 반짝임을 더한다.
        /// </summary>
        private void EmitRun(Stroke stroke, int before, float along)
        {
            Vector2 from = RunPosition(stroke, before, along);
            Vector2 to = RunPosition(stroke, _run.Passed, _run.Along);
            _sparkle.Emit(transform.TransformPoint(from), transform.TransformPoint(to), _run.Color);
        }

        /// <summary>
        /// 달리는 빛과, 빛이 지나고 있는 길에서 이미 빛줄기로 바뀐 부분을 그린다. 달리는 중이 아니면 숨긴다.
        /// stroke와 _run, _runPoints, _trace의 선을 사용하며, stroke의 RunTrail과 RunHead, 번지는 빛을 바꾼다.
        /// </summary>
        private void PaintRun(Stroke stroke)
        {
            stroke.RunTrail.enabled = _run.IsRunning && _run.Along > 0f;
            stroke.RunHead.enabled = _run.IsRunning;
            if (!_run.IsRunning) return;
            IReadOnlyList<int> path = _trace.Path;
            if (stroke.RunTrail.enabled)
            {
                float heat = _run.HeatAt(_run.Passed);
                SetLink(stroke.RunTrail, Side(stroke, path[_run.Passed]), Side(stroke, path[_run.Passed + 1]), _run.Along);
                stroke.RunTrail.startColor = _run.ColorOf(heat);
                stroke.RunTrail.endColor = _run.ColorOf(1f);
                _glow.Add(stroke.RunTrail, heat, 1f);
            }
            stroke.RunHead.transform.localPosition = RunPosition(stroke, _run.Passed, _run.Along);
            stroke.RunHead.widthMultiplier = _run.HeadSize(_runPoints);
            Shapes.SetColor(stroke.RunHead, Color.Lerp(_run.HeadColor, Color.white, _run.RestAmount));
        }

        /// <summary>
        /// 완성된 선 위의 자리를 구한다.
        /// stroke, 지난 갈림길의 순서 passed, 거기서 다음 갈림길까지 간 정도 along(0~1)을 사용하며, 홍채 중심 기준 자리를 반환한다.
        /// </summary>
        private Vector2 RunPosition(Stroke stroke, int passed, float along)
        {
            IReadOnlyList<int> path = _trace.Path;
            int last = path.Count - 1;
            // 동공의 자리는 가운데라, 동공에 닿은 빛은 들어가는 길의 끝으로 본다.
            if (passed >= last) return LinkPosition(Side(stroke, path[last - 1]), Side(stroke, path[last]), 1f);
            return LinkPosition(Side(stroke, path[passed]), Side(stroke, path[passed + 1]), along);
        }

        /// <summary>
        /// 갈림길을 플레이어의 보이는 선이 지났는지 확인한다.
        /// index와 _trace를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        private bool IsOnTrace(int index)
        {
            foreach (int passed in _trace.Path)
            {
                if (passed == index) return true;
            }
            return false;
        }

        /// <summary>
        /// 플레이어 선의 갈림길을 그 선이 그릴 자리로 바꾼다.
        /// stroke와 index를 사용하며, 반대편 선이면 정반대 번호를, 아니면 그대로 반환한다.
        /// </summary>
        private int Side(Stroke stroke, int index) => stroke.IsOpposite ? _board.Opposite(index) : index;

        /// <summary>
        /// 선에서 그 순서의 갈림길까지 오는 곳의 지금 색을 구한다. 달리는 빛이 지났으면 식어 가는 완성 색이다.
        /// stroke와 갈림길의 순서 order, _run을 사용하며, 색을 반환한다.
        /// </summary>
        private Color ColorAt(Stroke stroke, int order) => order <= _run.Passed ? _run.ColorOf(_run.HeatAt(order)) : stroke.Color;

        /// <summary>홍채 가장자리에서 시작점까지가 빛줄기로 바뀐 정도 (0~1). 빛이 첫 길을 가는 동안 바뀐다</summary>
        private float RimAmount => _run.Passed < 0 ? 0f : _run.Passed == 0 ? _run.Along : 1f;

        /// <summary>
        /// 선의 조각을 번호로 찾고, 없으면 새로 만든다.
        /// stroke와 index를 사용하며, 그 조각을 반환하고 stroke의 조각 목록에 더한다.
        /// </summary>
        private LineRenderer StrokePart(Stroke stroke, int index)
        {
            if (index == stroke.Parts.Count) stroke.Parts.Add(NewLine("그은 선", 3, _strokeWidth, stroke.Color));
            return stroke.Parts[index];
        }

        /// <summary>
        /// 시작점과 선 끝만 있는 빈 선을 만든다.
        /// 반대편 선인지 isOpposite, 색 color를 사용하며, 만든 Stroke를 반환한다.
        /// </summary>
        private Stroke NewStroke(bool isOpposite, Color color)
        {
            Stroke stroke = new Stroke(isOpposite, color);
            Vector2 start = SpotPosition(Side(stroke, _board.Start));
            stroke.StartMark = NewBlob("시작점", 3, start, _startSize, color);
            stroke.Tip = NewBlob("선 끝", 4, start, _tipSize, color);
            stroke.RunTrail = NewLine("빛이 지난 선", 4, _run.Width, _run.Color);
            stroke.RunHead = NewBlob("달리는 빛", 5, start, _run.HeadSize(0), _run.HeadColor);
            return stroke;
        }

        /// <summary>
        /// 점을 지난 보이는 선의 지금 색을 구한다.
        /// point와 보이는 선, _run을 사용하며, 색을 반환한다. 아직 지나지 않았으면 null을 반환한다.
        /// </summary>
        private Color? PassedColor(int point)
        {
            if (!IsTraced(point)) return null;
            Stroke stroke = IsOnTrace(point) ? _own : _opposite;
            return _run.Passed < 0 ? stroke.Color : ColorAt(stroke, StrokeOrder(point));
        }

        /// <summary>
        /// 동공 테두리와 입구 길을 그린다. 점을 모두 얻어 길이 이어지면 선이 동공에 닿을 때까지 입구에서 빛이 흘러 들어간다.
        /// 나타나는 장면과 _light를 사용하며, _pupilRing의 색과 굵기, _entrance의 그림을 바꾼다.
        /// </summary>
        private void PaintPupil()
        {
            Color ring = _closedColor;
            ring.a *= _appear.CoreAmount;
            Shapes.SetColor(_pupilRing, ring);
            _pupilRing.widthMultiplier = _pupilLineWidth * _appear.CoreWidth;
            _entrance.Paint(Time.deltaTime, _light.GapFrom, _light.GapTo, _light.IsCharged && !HasArrived, EntranceAmount);
        }

        /// <summary>
        /// 입구 길이 나타나는 장면에서 동공부터 그어진 정도를 구한다.
        /// 길이 닿는 갈림길 spot과 _appear를 사용하며, 그어진 정도(0~1)를 반환한다.
        /// </summary>
        private float EntranceAmount(int spot) => _appear.LinkAmount(spot, _board.Pupil, out int _, out int _);

        /// <summary>
        /// 길 하나를 간 만큼의 모양을 선에 넣는다.
        /// line, from, to, 간 정도 until(0~1)을 사용하며, line의 점을 바꾼다.
        /// </summary>
        private void SetLink(LineRenderer line, int from, int to, float until)
        {
            if (_board.RingOf(from) != _board.RingOf(to))
            {
                SetStraight(line, LinkPosition(from, to, 0f), LinkPosition(from, to, until));
                return;
            }
            line.positionCount = ARC_SEGMENTS + 1;
            for (int i = 0; i <= ARC_SEGMENTS; i++) line.SetPosition(i, LinkPosition(from, to, until * i / ARC_SEGMENTS));
        }

        /// <summary>
        /// 곧은 선의 모양을 넣는다.
        /// line, 시작 자리 from, 끝 자리 to를 사용하며, line의 점을 바꾼다.
        /// </summary>
        private static void SetStraight(LineRenderer line, Vector3 from, Vector3 to)
        {
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        /// <summary>
        /// 갈림길이 놓인 원의 반지름을 구한다. 동공은 동공 반지름이다.
        /// index와 크기 설정을 사용하며, 반지름을 반환한다.
        /// </summary>
        private float RadiusOf(int index)
        {
            if (index == _board.Pupil) return _pupilRadius;
            int last = _board.RingOf(_board.Pupil) - 1;
            return last == 0 ? _outerRadius : Mathf.Lerp(_outerRadius, _innerRadius, _board.RingOf(index) / (float)last);
        }

        /// <summary>
        /// 갈림길의 각도를 구한다. 칸 0이 맨 위이고 시계 방향으로 간다.
        /// index를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        private float AngleOf(int index) => 90f - 360f * _board.SectorOf(index) / _board.Sectors;

        /// <summary>
        /// 같은 층의 이웃한 두 갈림길 사이 각도를 가까운 쪽으로 잰다.
        /// from, to를 사용하며, 부호가 있는 각도(도)를 반환한다.
        /// </summary>
        private float ArcDegrees(int from, int to) => Mathf.DeltaAngle(AngleOf(from), AngleOf(to));

        /// <summary>
        /// 선 하나를 자식으로 만든다.
        /// 이름 label, 길보다 얼마나 위인지 order, 두께 width, 색 color를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer NewLine(string label, int order, float width, Color color)
        {
            GameObject go = new GameObject(label);
            go.transform.SetParent(_drawing.transform, false);
            go.layer = _drawing.layer;
            LineRenderer line = Shapes.Ensure(go, _material, ROUND_VERTICES);
            line.sortingOrder = _sortingOrder + order;
            line.widthMultiplier = width;
            Shapes.SetColor(line, color);
            return line;
        }

        /// <summary>
        /// 꽉 찬 동그라미 하나를 자식으로 만든다.
        /// 이름 label, 순서 order, 자리 position, 지름 size, 색 color를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer NewBlob(string label, int order, Vector2 position, float size, Color color)
        {
            LineRenderer blob = NewLine(label, order, size, color);
            blob.transform.localPosition = position;
            Shapes.SetBlob(blob, size);
            return blob;
        }

        /// <summary>
        /// 선 하나의 그림. 길마다 따로 그린 조각을 둥근 끝으로 잇는다. 선 하나로 꺾어 그리면 꺾이는 곳이 비뚤어진다.
        /// </summary>
        private class Stroke
        {
            public bool IsOpposite { get; }
            public Color Color { get; }
            public List<LineRenderer> Parts { get; } = new List<LineRenderer>();
            public LineRenderer StartMark { get; set; }
            public LineRenderer Tip { get; set; }
            /// <summary>달리는 빛이 지나고 있는 길에서 이미 지나온 부분</summary>
            public LineRenderer RunTrail { get; set; }
            /// <summary>맨 앞에서 달리는 빛</summary>
            public LineRenderer RunHead { get; set; }

            /// <summary>
            /// 조각이 없는 선을 만든다.
            /// isOpposite, color를 사용하며, 같은 이름의 값을 정한다.
            /// </summary>
            public Stroke(bool isOpposite, Color color)
            {
                IsOpposite = isOpposite;
                Color = color;
            }
        }
    }
}
