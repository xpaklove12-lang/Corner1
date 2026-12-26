using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>도시 그림의 창문마다 밝기를 정해 그리고, 불이 깜빡이며 켜지거나 같은 층을 따라 차례로 꺼지게 한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [DisallowMultipleComponent]
    public sealed class CityWindows : MaskableGraphic
    {
        [Header("그림")]
        [Tooltip("도시 데이터 그림. 도시를 그리는 Image의 그림과 같아야 한다")]
        [SerializeField] private Texture2D _picture;
        [Tooltip("창문 자리를 재는 눈금의 가로와 세로 칸 수")]
        [SerializeField] private Vector2Int _grid = new Vector2Int(298, 210);
        [Tooltip("창문 한 칸의 크기(눈금)")]
        [SerializeField, Min(1)] private int _paneSize = 2;
        [Tooltip("창문 둘레에 번지는 빛까지 함께 그릴 너비(눈금)")]
        [SerializeField, Min(0)] private int _spill = 1;

        [Header("창문")]
        [Tooltip("왼쪽 아래에서 잰 창문 자리(눈금)")]
        [SerializeField] private Vector2Int[] _panes = new Vector2Int[0];
        [Tooltip("목록의 앞에서부터 이 수만큼은 불이 켜진 채 시작한다")]
        [SerializeField, Min(0)] private int _litAtStart;
        [Tooltip("텔레비전을 켜 둔 방의 창문 순번. 빛이 계속 일렁인다")]
        [SerializeField] private int[] _screens = new int[0];

        [Header("켜지고 꺼지기")]
        [Tooltip("창문에 일이 하나 벌어진 뒤 다음 일이 벌어지기까지의 시간(초)의 최솟값과 최댓값")]
        [SerializeField] private Vector2 _pause = new Vector2(.5f, 2f);
        [Tooltip("창문 하나가 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(.01f)] private float _fade = .3f;
        [Tooltip("고른 창문 하나만 바뀌지 않고 같은 층의 옆 창까지 차례로 바뀔 확률")]
        [SerializeField, Range(0f, 1f)] private float _rowChance = .35f;
        [Tooltip("같은 층의 불이 옆 창으로 옮겨 가는 간격(초)의 최솟값과 최댓값")]
        [SerializeField] private Vector2 _stride = new Vector2(.22f, .45f);
        [Tooltip("같은 층으로 보는 옆 창과의 거리(눈금)의 최댓값")]
        [SerializeField, Min(1)] private int _reach = 7;
        [Tooltip("텔레비전 빛이 바뀌는 간격(초)의 최솟값과 최댓값")]
        [SerializeField] private Vector2 _waver = new Vector2(.08f, .45f);
        [Tooltip("텔레비전 빛이 가장 어두울 때의 밝기")]
        [SerializeField, Range(0f, 1f)] private float _dimmest = .45f;
        // 앞으로 벌어질 밝기 변화. 때가 되면 꺼내 창문에 적용한다.
        private readonly List<Step> _steps = new List<Step>();
        private readonly List<int> _row = new List<int>();
        // 창문마다의 지금 밝기, 향하는 밝기, 1초에 바뀌는 양. 밝기는 0이면 꺼짐, 1이면 켜짐이다.
        private float[] _lights;
        private float[] _goals;
        private float[] _rates;
        // 창문마다 예정된 변화가 끝나는 시각. 그때까지는 새 일을 벌이지 않는다.
        private float[] _busyUntil;
        private float[] _waverAt;
        private float _clock;
        private float _nextEvent;

        /// <summary>창문을 그릴 때 쓰는 도시 데이터 그림을 반환한다.</summary>
        public override Texture mainTexture => _picture;

        protected override void OnEnable()
        {
            base.OnEnable();
            // 창문의 밝기는 정점의 둘째 좌표로 보내므로 캔버스가 그 좌표를 넘기게 한다.
            if (Application.isPlaying && canvas != null) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        void Update()
        {
            if (!Application.isPlaying || _panes.Length == 0) return;
            if (_lights == null) Prepare();
            _clock += Time.deltaTime;
            if (_clock >= _nextEvent) StartEvent();
            bool changed = ApplySteps();
            changed |= WaverScreens();
            for (int i = 0; i < _lights.Length; i++)
            {
                if (Mathf.Approximately(_lights[i], _goals[i])) continue;
                _lights[i] = Mathf.MoveTowards(_lights[i], _goals[i], _rates[i] * Time.deltaTime);
                changed = true;
            }
            if (changed) SetVerticesDirty();
        }

        /// <summary>불이 켜진 창문마다 그 둘레까지의 네모를 밝기와 함께 정점 버퍼 vertices에 담는다. 꺼진 창문은 그리지 않는다.</summary>
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect area = rectTransform.rect;
            Vector2Int spill = new Vector2Int(_spill, _spill);
            Vector2Int size = new Vector2Int(_paneSize, _paneSize);
            for (int i = 0; i < _panes.Length; i++)
            {
                float light = _lights == null ? StartLight(i) : _lights[i];
                if (light <= 0f) continue;
                AddPane(vertices, area, SnapToDot(_panes[i] - spill), SnapToDot(_panes[i] + spill + size), light);
            }
        }

        /// <summary>창문의 처음 밝기를 채우고 텔레비전과 첫 일의 시각을 정한다. 입력값은 없으며 밝기 목록들을 새로 만든다.</summary>
        private void Prepare()
        {
            _lights = new float[_panes.Length];
            _goals = new float[_panes.Length];
            _rates = new float[_panes.Length];
            _busyUntil = new float[_panes.Length];
            _waverAt = new float[_screens.Length];
            for (int i = 0; i < _lights.Length; i++) _lights[i] = _goals[i] = StartLight(i);
            // 텔레비전이 켜진 방은 다른 일로 꺼지거나 켜지지 않는다.
            foreach (int pane in _screens) _busyUntil[pane] = float.PositiveInfinity;
            _nextEvent = Random.Range(_pause.x, _pause.y);
        }

        /// <summary>창문 하나를 무작위로 골라 켜거나 끄고, 가끔은 같은 층의 옆 창까지 차례로 바꾼다. 다음 일의 시각도 새로 정한다.</summary>
        private void StartEvent()
        {
            _nextEvent = _clock + Random.Range(_pause.x, _pause.y);
            int pane = Random.Range(0, _panes.Length);
            if (_busyUntil[pane] > _clock) return;
            bool turnOn = _goals[pane] < .5f;
            float at = _clock;
            Switch(pane, turnOn, at);
            if (Random.value >= _rowChance) return;
            FindRow(pane, Random.value < .5f ? -1 : 1);
            foreach (int next in _row)
            {
                if (_busyUntil[next] > _clock || _goals[next] < .5f == !turnOn) continue;
                at += Random.Range(_stride.x, _stride.y);
                Switch(next, turnOn, at);
            }
        }

        /// <summary>
        /// 시각 at부터 창문 pane을 켜거나(turnOn) 끄는 밝기 변화를 예약한다.
        /// 켤 때는 형광등처럼 두어 번 깜빡인 뒤 켜지고, 끌 때는 짧게 사그라든다.
        /// </summary>
        private void Switch(int pane, bool turnOn, float at)
        {
            if (!turnOn)
            {
                _steps.Add(new Step(at, pane, 0f, _fade));
                _busyUntil[pane] = at + _fade;
                return;
            }
            float second = at + Random.Range(.12f, .2f);
            float last = second + Random.Range(.14f, .3f);
            _steps.Add(new Step(at, pane, .75f, 0f));
            _steps.Add(new Step(at + .06f, pane, 0f, 0f));
            _steps.Add(new Step(second, pane, .9f, 0f));
            _steps.Add(new Step(second + .05f, pane, .1f, 0f));
            _steps.Add(new Step(last, pane, 1f, 0f));
            _busyUntil[pane] = last;
        }

        /// <summary>창문 pane과 같은 층에서 방향 side(-1은 왼쪽, 1은 오른쪽)로 이어진 창문을 가까운 순서로 _row에 담는다.</summary>
        private void FindRow(int pane, int side)
        {
            _row.Clear();
            int from = _panes[pane].x;
            while (true)
            {
                int nearest = -1;
                for (int i = 0; i < _panes.Length; i++)
                {
                    int gap = (_panes[i].x - from) * side;
                    if (_panes[i].y != _panes[pane].y || gap <= 0 || gap > _reach) continue;
                    if (nearest < 0 || gap < (_panes[nearest].x - from) * side) nearest = i;
                }
                if (nearest < 0) return;
                _row.Add(nearest);
                from = _panes[nearest].x;
            }
        }

        /// <summary>때가 된 밝기 변화를 꺼내 창문의 향하는 밝기와 빠르기에 적용한다. 바로 바뀐 창문이 있으면 참을 반환한다.</summary>
        private bool ApplySteps()
        {
            bool changed = false;
            for (int i = _steps.Count - 1; i >= 0; i--)
            {
                Step step = _steps[i];
                if (step.At > _clock) continue;
                _steps.RemoveAt(i);
                _goals[step.Pane] = step.Light;
                if (step.Seconds > 0f)
                {
                    _rates[step.Pane] = 1f / step.Seconds;
                    continue;
                }
                _lights[step.Pane] = step.Light;
                changed = true;
            }
            return changed;
        }

        /// <summary>텔레비전이 켜진 방의 밝기를 제각각의 간격으로 바꾼다. 바뀐 창문이 있으면 참을 반환한다.</summary>
        private bool WaverScreens()
        {
            bool changed = false;
            for (int i = 0; i < _screens.Length; i++)
            {
                if (_clock < _waverAt[i]) continue;
                _waverAt[i] = _clock + Random.Range(_waver.x, _waver.y);
                _lights[_screens[i]] = _goals[_screens[i]] = Random.Range(_dimmest, 1f);
                changed = true;
            }
            return changed;
        }

        /// <summary>목록의 순번 index로 창문의 처음 밝기를 반환한다.</summary>
        private float StartLight(int index) => index < _litAtStart ? 1f : 0f;

        /// <summary>눈금 자리 cell을 그림의 점 경계에 맞춘 0부터 1까지의 비율로 반환한다.</summary>
        private Vector2 SnapToDot(Vector2Int cell)
        {
            return new Vector2(
                Mathf.Round((float)cell.x / _grid.x * _picture.width) / _picture.width,
                Mathf.Round((float)cell.y / _grid.y * _picture.height) / _picture.height);
        }

        /// <summary>칸 area에서 비율 from부터 to까지의 네모를 그림의 같은 부분과 밝기 light로 vertices에 더한다.</summary>
        private void AddPane(VertexHelper vertices, Rect area, Vector2 from, Vector2 to, float light)
        {
            int first = vertices.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                Vector2 uv = new Vector2(i == 1 || i == 2 ? to.x : from.x, i > 1 ? to.y : from.y);
                vertices.AddVert(Rect.NormalizedToPoint(area, uv), color, uv, new Vector4(light, 0f), Vector3.back, new Vector4(1f, 0f, 0f, -1f));
            }
            vertices.AddTriangle(first, first + 2, first + 1);
            vertices.AddTriangle(first, first + 3, first + 2);
        }

        /// <summary>창문 하나에 예약된 밝기 변화 한 번이다.</summary>
        private readonly struct Step
        {
            public readonly float At;
            public readonly int Pane;
            public readonly float Light;
            public readonly float Seconds;

            /// <summary>시각 at에 창문 pane의 밝기를 light로, seconds초에 걸쳐(0이면 바로) 바꾸는 변화를 만든다.</summary>
            public Step(float at, int pane, float light, float seconds)
            {
                At = at;
                Pane = pane;
                Light = light;
                Seconds = seconds;
            }
        }
    }
}
