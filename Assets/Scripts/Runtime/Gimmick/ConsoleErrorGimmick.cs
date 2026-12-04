using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 고쳐 쓴 초안 게임이다. 제어반 단자마다 오류가 켜지고 둘레 고리가 차오르면 넘친다.
    /// 방향 키로 단자를 고르고 확인 키를 잠깐 누르고 있으면 그 오류를 막는다. 앞부분에서 오류가 정해진 수만큼 넘치면 처음부터 다시 한다.
    /// 정해진 시간을 버티면 여섯 단자 모두에서 오류가 연달아 몰아친다. 막아도 계속 나타나고, 이때 넘치면 다시 하지 않고 오류창이 화면을 덮으며 끝난다.
    /// </summary>
    public class ConsoleErrorGimmick : StoryGimmick
    {
        private enum Stage { Running, FailPause, Siege, Flood }

        [Header("단자")]
        [Tooltip("단자. 왼쪽 위부터 가로줄 순서")]
        [SerializeField] private List<RectTransform> _ports = new List<RectTransform>();
        [Tooltip("한 가로줄의 단자 수")]
        [SerializeField, Min(1)] private int _columns = 3;
        [Tooltip("단자마다의 오류등. 단자 순서와 같다")]
        [SerializeField] private List<Image> _lights = new List<Image>();
        [Tooltip("단자마다 오류가 넘치기까지 차오르는 고리(Filled 그림). 단자 순서와 같다")]
        [SerializeField] private List<Image> _rings = new List<Image>();
        [Tooltip("단자마다 복구 진행 막대(Filled 그림). 단자 순서와 같다")]
        [SerializeField] private List<Image> _fixBars = new List<Image>();
        [Tooltip("단자마다 오류 글. 단자 순서와 같다")]
        [SerializeField] private List<GameObject> _errorLabels = new List<GameObject>();
        [Tooltip("고른 단자를 두르는 표시")]
        [SerializeField] private RectTransform _cursor;
        [SerializeField] private Color _lightOff = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color _lightError = new Color(0.8f, 0.85f, 0.95f);
        [Tooltip("고리가 막 차오르기 시작할 때의 색")]
        [SerializeField] private Color _ringColor = new Color(0.8f, 0.85f, 0.95f, 0.55f);
        [Tooltip("고리가 꽉 찼을 때의 색. 차오를수록 이 색에 가까워진다")]
        [SerializeField] private Color _dangerColor = new Color(1f, 0.15f, 0.12f, 0.95f);
        [Tooltip("하나라도 넘치면 여섯 원이 모두 빨갛게 되는 시간(초)")]
        [SerializeField, Min(0f)] private float _redAlertSeconds = 0.6f;

        [Header("오류")]
        [Tooltip("버텨야 하는 시간(초)")]
        [SerializeField, Min(1f)] private float _duration = 10f;
        [Tooltip("처음 오류가 켜지는 간격(초)")]
        [SerializeField, Min(0.05f)] private float _spawnIntervalStart = 1.3f;
        [Tooltip("끝 무렵 오류가 켜지는 간격(초)")]
        [SerializeField, Min(0.05f)] private float _spawnIntervalEnd = 0.45f;
        [Tooltip("오류가 켜진 뒤 넘치기까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float _errorLife = 3.2f;
        [Tooltip("확인 키를 누르고 있어야 복구되는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _fixSeconds = 0.4f;
        [Tooltip("이만큼 넘치면 실패다. 앞부분에서는 처음부터 다시 하고, 몰아치는 동안이면 끝난다")]
        [SerializeField, Min(1)] private int _maxOverflow = 1;
        [Tooltip("이만큼 실패하면 오류를 느리게 한다")]
        [SerializeField, Min(1)] private int _assistFails = 2;
        [Tooltip("오류를 느리게 할 때 곱하는 값")]
        [SerializeField, Min(1f)] private float _assistSlow = 1.35f;
        [Tooltip("실패 뒤 다시 시작하기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _failPause = 0.8f;

        [Header("몰아침")]
        [Tooltip("몰아치기 시작할 때 여섯 단자에 오류가 하나씩 켜지는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _siegeOpeningGap = 0.12f;
        [Tooltip("몰아칠 때 처음 오류가 켜지는 간격(초)")]
        [SerializeField, Min(0.05f)] private float _siegeSpawnStart = 0.45f;
        [Tooltip("몰아칠 때 가장 빠른 오류 간격(초)")]
        [SerializeField, Min(0.05f)] private float _siegeSpawnEnd = 0.22f;
        [Tooltip("몰아칠 때 가장 빨라지기까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float _siegeRampSeconds = 10f;
        [Tooltip("몰아치기 시작할 때 오류가 켜진 뒤 넘치기까지의 시간(초). 부지런히 막으면 막을 수 있는 정도")]
        [SerializeField, Min(0.1f)] private float _siegeErrorLife = 3f;
        [Tooltip("가장 빨라졌을 때 오류가 넘치기까지의 시간(초). 아무리 빨리 막아도 결국 넘치는 정도")]
        [SerializeField, Min(0.1f)] private float _siegeErrorLifeEnd = 1.5f;

        [Header("끊김")]
        [Tooltip("다 버틴 뒤 화면을 덮는 오류창 묶음(CanvasGroup)")]
        [SerializeField] private CanvasGroup _floodCover;
        [Tooltip("오류창이 화면을 덮는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _floodSeconds = 0.7f;

        private float[] _errorAge;
        private float[] _fixProgress;
        private Stage _stage;
        private float _elapsed;
        private float _spawnT;
        private float _pauseT;
        private int _cursorIndex;
        private int _overflow;
        private int _fails;
        private float _floodT;
        private float _siegeT;
        private int _openingLeft;
        private float _redAlertT;
        private float _blinkT;

        private float Slow => _stage == Stage.Siege ? 1f : (_fails >= _assistFails ? _assistSlow : 1f);
        private float Life => _stage == Stage.Siege ? Mathf.Lerp(_siegeErrorLife, _siegeErrorLifeEnd, Mathf.Clamp01(_siegeT / _siegeRampSeconds)) : _errorLife;

        protected override void Awake()
        {
            base.Awake();
            _errorAge = new float[_ports.Count];
            _fixProgress = new float[_ports.Count];
        }

        /// <summary>
        /// 버티는 단계에서는 단자 고르기, 오류 켜기·자라기·넘치기, 복구를 진행하고, 실패 뒤 쉬는 단계와 끝의 덮임을 진행한다.
        /// dt와 방향·확인 키 입력을 사용하며, 단계, 오류 상태, 커서, 넘친 수, 그림, 흔들림을 바꾼다.
        /// </summary>
        protected override void TickGame(float dt)
        {
            switch (_stage)
            {
                case Stage.Running:
                case Stage.Siege: TickRunning(dt); break;
                case Stage.FailPause:
                    _pauseT -= dt;
                    _redAlertT -= dt;
                    RefreshPorts();
                    if (_pauseT <= 0f) StartRound();
                    break;
            }
        }

        /// <summary>
        /// 창을 열 때 처음부터 버티기를 시작한다. 한 판짜리라 남길 부분이 없다.
        /// 입력값은 없으며, StartRound가 바꾸는 상태를 바꾼다.
        /// </summary>
        protected override void OnOpenGame() => StartRound();

        /// <summary>
        /// 제어반을 처음 상태로 되돌린다.
        /// 입력값은 없으며, 실패 횟수와 StartRound가 바꾸는 상태를 바꾼다.
        /// </summary>
        protected override void ResetGame()
        {
            _fails = 0;
            if (_errorAge == null) return;
            StartRound();
        }

        /// <summary>
        /// 다른 창이 열리면 누르던 복구를 멈춘다.
        /// 입력값은 없으며, 복구 진행과 막대를 바꾼다.
        /// </summary>
        protected override void OnInputBlocked()
        {
            for (int i = 0; i < _fixProgress.Length; i++) _fixProgress[i] = 0f;
            RefreshPorts();
        }

        /// <summary>
        /// 다 버틴 뒤 오류창이 화면을 덮는다. 다 덮으면 끝난다.
        /// dt와 _floodSeconds를 사용하며, _floodT, 덮는 창의 투명도, 오류등을 바꾸고 다 덮었으면 true를 반환한다.
        /// </summary>
        protected override bool TickEnding(float dt)
        {
            _floodT = Mathf.Min(1f, _floodT + dt / _floodSeconds);
            if (_floodCover != null) _floodCover.alpha = _floodT;
            SteadyShake = 3f * (1f - _floodT);
            return _floodT >= 1f;
        }

        /// <summary>
        /// 버티는 동안과 몰아치는 동안 한 프레임을 진행한다. 몰아칠 때는 처음에 여섯 단자에 오류를 연달아 켜고, 갈수록 더 자주 켠다.
        /// dt, 입력, 오류 설정을 사용하며, _elapsed, _siegeT, _spawnT, 커서, 오류 상태, 넘친 수, 단계를 바꾼다.
        /// </summary>
        private void TickRunning(float dt)
        {
            bool siege = _stage == Stage.Siege;
            _elapsed += dt;
            _blinkT += dt;
            _redAlertT -= dt;
            if (siege) _siegeT += dt;
            MoveCursor(DirectionPressed());

            // 끝으로 갈수록 오류가 더 자주 켜진다.
            float interval = siege
                ? (_openingLeft > 0 ? _siegeOpeningGap : Mathf.Lerp(_siegeSpawnStart, _siegeSpawnEnd, Mathf.Clamp01(_siegeT / _siegeRampSeconds)))
                : Mathf.Lerp(_spawnIntervalStart, _spawnIntervalEnd, Mathf.Clamp01(_elapsed / _duration)) * Slow;
            _spawnT += dt;
            if (_spawnT >= interval)
            {
                _spawnT = 0f;
                SpawnError();
                if (_openingLeft > 0) _openingLeft--;
            }

            bool held = ConfirmHeld();
            for (int i = 0; i < _errorAge.Length; i++)
            {
                if (_errorAge[i] < 0f) continue;
                _errorAge[i] += dt / Slow;
                if (i == _cursorIndex && held) _fixProgress[i] += dt / _fixSeconds;
                else _fixProgress[i] = 0f;
                if (_fixProgress[i] >= 1f)
                {
                    ClearError(i);
                    Shake(2f);
                    continue;
                }
                if (_errorAge[i] >= Life) Overflow(i);
                if (_stage != Stage.Running && _stage != Stage.Siege) return;
            }
            SteadyShake = siege ? 2.5f : Mathf.Lerp(0.3f, 2f, Mathf.Clamp01(_elapsed / _duration));
            RefreshPorts();
            if (!siege && _elapsed >= _duration) BeginSiege();
        }

        /// <summary>
        /// 버티기를 마치면 몰아치기를 시작한다. 넘친 수를 비우고, 여섯 단자에 오류를 연달아 켤 차례를 잡는다.
        /// 입력값은 없으며, 단계, _siegeT, _spawnT, 넘친 수와 표시, 켤 차례, 흔들림을 바꾼다.
        /// </summary>
        private void BeginSiege()
        {
            _stage = Stage.Siege;
            _siegeT = 0f;
            _spawnT = _siegeOpeningGap;
            _overflow = 0;
            _openingLeft = _ports.Count;
            Shake(10f);
        }

        /// <summary>
        /// 고른 단자를 누른 방향으로 한 칸 옮긴다. 가장자리에서는 멈춘다.
        /// dir과 _columns를 사용하며, _cursorIndex와 커서 위치를 바꾼다.
        /// </summary>
        private void MoveCursor(Vector2Int dir)
        {
            if (dir == Vector2Int.zero) return;
            int rows = Mathf.CeilToInt(_ports.Count / (float)_columns);
            int x = Mathf.Clamp(_cursorIndex % _columns + dir.x, 0, _columns - 1);
            int y = Mathf.Clamp(_cursorIndex / _columns - dir.y, 0, rows - 1);
            _cursorIndex = Mathf.Min(y * _columns + x, _ports.Count - 1);
            PlaceCursor();
        }

        /// <summary>
        /// 꺼져 있는 단자 하나에 오류를 켠다. 고른 단자는 되도록 피한다.
        /// 오류 상태와 _cursorIndex를 사용하며, 오류 상태를 바꾼다.
        /// </summary>
        private void SpawnError()
        {
            List<int> free = new List<int>();
            // 몰아칠 때는 고른 단자도 가리지 않는다.
            bool avoidCursor = _stage != Stage.Siege;
            for (int i = 0; i < _errorAge.Length; i++) if (_errorAge[i] < 0f && (!avoidCursor || i != _cursorIndex)) free.Add(i);
            if (free.Count == 0 && _errorAge[_cursorIndex] < 0f) free.Add(_cursorIndex);
            if (free.Count == 0) return;
            int pick = free[Random.Range(0, free.Count)];
            _errorAge[pick] = 0f;
            _fixProgress[pick] = 0f;
        }

        /// <summary>
        /// 단자의 오류를 끈다.
        /// index를 사용하며, 그 단자의 오류 상태와 복구 진행을 바꾼다.
        /// </summary>
        private void ClearError(int index)
        {
            _errorAge[index] = -1f;
            _fixProgress[index] = 0f;
        }

        /// <summary>
        /// 단자의 오류가 넘쳤다. 넘친 수를 하나 늘리고, 정해진 수에 닿으면 앞부분에서는 쉬었다가 처음부터 다시 하고, 몰아치는 동안이면 끝난다.
        /// index와 _maxOverflow를 사용하며, 오류 상태, 넘친 수와 표시, 실패 횟수, 단계, 흔들림을 바꾼다.
        /// </summary>
        private void Overflow(int index)
        {
            ClearError(index);
            _redAlertT = _redAlertSeconds;
            _overflow++;
            Shake(8f);
            if (_overflow < _maxOverflow) return;
            // 몰아치는 동안 넘치면 다시 하지 않고 끝난다.
            if (_stage == Stage.Siege)
            {
                BeginFlood();
                return;
            }
            _fails++;
            _stage = Stage.FailPause;
            _pauseT = _failPause;
            Shake(14f);
        }

        /// <summary>
        /// 한 판을 처음부터 시작한다. 오류와 넘친 수를 비우고 커서를 가운데 위에 둔다.
        /// 입력값은 없으며, 단계, 시간, 오류 상태, 넘친 수와 표시, 커서, 덮는 창, 그림을 바꾼다.
        /// </summary>
        private void StartRound()
        {
            _stage = Stage.Running;
            _elapsed = 0f;
            _spawnT = _spawnIntervalStart * 0.5f;
            _overflow = 0;
            _floodT = 0f;
            _siegeT = 0f;
            _openingLeft = 0;
            _redAlertT = 0f;
            for (int i = 0; i < _errorAge.Length; i++) ClearError(i);
            if (_floodCover != null) _floodCover.alpha = 0f;
            _cursorIndex = Mathf.Min(_columns / 2, _ports.Count - 1);
            PlaceCursor();
            RefreshPorts();
        }

        /// <summary>
        /// 몰아치는 오류를 막지 못했다. 모든 단자에 오류를 켜고 오류창이 덮기 시작한다.
        /// 입력값은 없으며, 오류 상태, 단계, 그림, 흔들림을 바꾸고 Finish를 부른다.
        /// </summary>
        private void BeginFlood()
        {
            float life = Life;
            _stage = Stage.Flood;
            for (int i = 0; i < _errorAge.Length; i++)
            {
                _errorAge[i] = life * 0.99f;
                _fixProgress[i] = 0f;
            }
            RefreshPorts();
            Shake(10f);
            Finish();
        }

        /// <summary>
        /// 커서를 고른 단자 위에 둔다.
        /// _cursorIndex와 단자 위치를 사용하며, 커서 위치를 바꾼다.
        /// </summary>
        private void PlaceCursor()
        {
            if (_cursor != null && _ports.Count > 0) _cursor.anchoredPosition = _ports[_cursorIndex].anchoredPosition;
        }

        /// <summary>
        /// 오류 상태에 맞춰 단자마다 오류등 색, 고리 채움과 색, 복구 막대, 오류 글을 보인다. 고리는 찰수록 빨개지고,
        /// 하나라도 넘친 직후와 오류창이 덮을 때는 여섯 원이 모두 빨갛다. 오류 상태, 색 설정, _redAlertT를 사용하며, 그림의 색, 채움, 표시를 바꾼다.
        /// </summary>
        private void RefreshPorts()
        {
            bool allRed = _redAlertT > 0f || _stage == Stage.Flood;
            for (int i = 0; i < _ports.Count; i++)
            {
                bool error = _errorAge[i] >= 0f;
                float danger = error ? Mathf.Clamp01(_errorAge[i] / Life) : 0f;
                if (i < _lights.Count)
                {
                    // 넘치기 직전에는 오류등이 빨리 깜빡인다. 게임 시간을 따르므로 다른 창이 열려 멈춘 동안에는 깜빡이지 않는다.
                    bool blinkOff = danger > 0.66f && Mathf.Repeat(_blinkT * 8f, 1f) < 0.35f;
                    _lights[i].color = allRed ? _dangerColor : error && !blinkOff ? _lightError : _lightOff;
                }
                if (i < _rings.Count)
                {
                    _rings[i].fillAmount = allRed ? 1f : danger;
                    _rings[i].color = allRed ? _dangerColor : Color.Lerp(_ringColor, _dangerColor, danger);
                }
                if (i < _fixBars.Count) _fixBars[i].fillAmount = error ? Mathf.Clamp01(_fixProgress[i]) : 0f;
                if (i < _errorLabels.Count && _errorLabels[i].activeSelf != error) _errorLabels[i].SetActive(error);
            }
        }
    }
}
