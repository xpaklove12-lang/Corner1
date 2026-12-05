using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 빈 점검표 게임이다. 흔들리는 점검표의 칸마다 펜을 내려 칸 안에서 떼면 확인 표시가 그어진다.
    /// 칸을 지날수록 흔들림이 커지고, 마지막 칸으로 내려가는 도중 흔들림이 치솟는다. 오른쪽을 돌아보는 순간 벽이 깨지며 폭발이 일고,
    /// 두 손을 들어 막으며 몸이 뒤로 젖혀지고 초점이 풀리다 기억이 끊긴다. 마지막 칸은 빈 채로 끝난다.
    /// </summary>
    public class PenChecklistGimmick : StoryGimmick
    {
        [Header("점검표")]
        [Tooltip("확인 칸. 위에서부터 차례로 채운다. 마지막 칸은 채우지 못하고 끝난다")]
        [SerializeField] private List<RectTransform> _boxes = new List<RectTransform>();
        [Tooltip("칸마다 그어지는 확인 표시. 칸과 같은 순서")]
        [SerializeField] private List<GameObject> _checkMarks = new List<GameObject>();
        [Tooltip("칸 밖에서 뗐을 때 남는 펜 자국. 차례로 꺼내 쓴다")]
        [SerializeField] private List<RectTransform> _missMarks = new List<RectTransform>();

        [Header("펜")]
        [Tooltip("펜. 기준점(pivot)이 펜 끝이어야 한다")]
        [SerializeField] private RectTransform _pen;
        [Tooltip("펜이 칸 가운데보다 얼마나 위에서 내려오기 시작하는지(px)")]
        [SerializeField, Min(0f)] private float _liftHeight = 150f;
        [Tooltip("끝까지 누르고 있을 때 펜이 칸 아래까지 내려가는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _descendSeconds = 1.1f;
        [Tooltip("칸마다 펜이 좌우로 흔들리는 폭(px). 칸 순서와 같다")]
        [SerializeField] private List<float> _swayAmplitudes = new List<float> { 8f, 18f, 30f, 44f, 52f };
        [Tooltip("칸마다 흔들리는 빠르기(초당 라디안). 칸 순서와 같다")]
        [SerializeField] private List<float> _swaySpeeds = new List<float> { 2.2f, 2.7f, 3.2f, 3.7f, 4f };
        [Tooltip("칸마다 점검표 전체가 떨리는 세기(px). 칸 순서와 같다")]
        [SerializeField] private List<float> _boardTremble = new List<float> { 0.5f, 1f, 1.8f, 2.6f, 3.4f };
        [Tooltip("한 칸에서 이만큼 놓치면 흔들림을 줄인다")]
        [SerializeField, Min(1)] private int _assistMisses = 3;
        [Tooltip("흔들림을 줄일 때 곱하는 값")]
        [SerializeField, Range(0f, 1f)] private float _assistScale = 0.5f;

        [Header("흔들림이 치솟음")]
        [Tooltip("마지막 칸에서 펜이 이만큼(0~1) 내려가면 끝 장면이 시작된다")]
        [SerializeField, Range(0f, 1f)] private float _interruptProgress = 0.62f;
        [Tooltip("흔들림이 치솟는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _quakeSeconds = 0.7f;
        [Tooltip("치솟은 흔들림 세기(px)")]
        [SerializeField, Min(0f)] private float _quakeShake = 9f;

        [Header("오른쪽 보기")]
        [Tooltip("흔들림이 치솟은 뒤 오른쪽으로 고개를 돌리기 시작하는 때(초)")]
        [SerializeField, Min(0f)] private float _lookDelay = 0.35f;
        [Tooltip("오른쪽을 돌아보는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lookSeconds = 1f;
        [Tooltip("오른쪽을 돌아볼 때 화면이 옮겨 가는 양(px). 왼쪽으로 옮기면 시선이 오른쪽으로 간다")]
        [SerializeField] private Vector2 _lookOffset = new Vector2(-2900f, -60f);

        [Header("벽이 깨지며 폭발")]
        [Tooltip("벽에 퍼지는 금. 기준점(pivot)이 금이 시작하는 쪽 끝이어야 한다")]
        [SerializeField] private List<RectTransform> _wallCracks = new List<RectTransform>();
        [Tooltip("시선이 벽에 닿기 이만큼 전(초)부터 금이 가기 시작한다")]
        [SerializeField, Min(0f)] private float _crackLead = 0.25f;
        [Tooltip("금이 다 퍼지기까지의 시간(초). 다 퍼지면 벽이 터진다")]
        [SerializeField, Min(0.01f)] private float _crackSeconds = 0.4f;
        [Tooltip("벽이 터질 때의 흔들림 세기(px)")]
        [SerializeField, Min(0f)] private float _breakShake = 34f;
        [Tooltip("화면을 밝히는 폭발 빛")]
        [SerializeField] private Image _blastFlash;
        [Tooltip("폭발 빛이 가장 밝을 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _flashPeak = 0.85f;
        [Tooltip("벽 자리에서 커지는 폭발 덩어리. 투명도는 같은 오브젝트의 CanvasGroup으로 정한다")]
        [SerializeField] private RectTransform _blastRing;
        [Tooltip("기억이 끊기기 직전까지 폭발 덩어리가 커지는 배율")]
        [SerializeField, Min(1f)] private float _blastRingScale = 7f;
        [Tooltip("벽이 터질 때 화면 쪽으로 날아오는 벽 조각")]
        [SerializeField] private List<RectTransform> _debris = new List<RectTransform>();
        [Tooltip("벽 조각이 퍼지는 거리(px)")]
        [SerializeField, Min(0f)] private float _debrisDistance = 700f;

        [Header("뒤로 젖혀짐과 초점 풀림")]
        [Tooltip("폭발에 몸이 뒤로 젖혀지며 화면이 멀어지는 배율")]
        [SerializeField, Range(0.3f, 1f)] private float _leanScale = 0.78f;
        [Tooltip("뒤로 젖혀질 때 화면이 옮겨 가는 양(px). 아래로 옮기면 시선이 위로 들린다")]
        [SerializeField] private Vector2 _leanOffset = new Vector2(0f, -140f);
        [Tooltip("뒤로 젖혀질 때 화면이 기우는 각도")]
        [SerializeField] private float _leanAngle = 3f;
        [Tooltip("뒤로 젖혀지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _leanSeconds = 0.5f;
        [Tooltip("초점이 풀리며 겹쳐 보이는 그림자. 그림마다 좌우로 한 쌍씩 둔다")]
        [SerializeField] private List<Shadow> _defocusGhosts = new List<Shadow>();
        [Tooltip("초점이 다 풀렸을 때 겹친 그림이 어긋나는 거리(px)")]
        [SerializeField, Min(0f)] private float _defocusDistance = 18f;
        [Tooltip("초점이 풀리며 시야를 덮는 뿌연 막")]
        [SerializeField] private Image _haze;
        [Tooltip("뿌연 막이 가장 짙을 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _hazePeak = 0.3f;

        [Header("두 손")]
        [Tooltip("막으려고 드는 두 손. 화면에 붙어 있으므로 내용 묶음 밖에 둔다")]
        [SerializeField] private RectTransform _hands;
        [Tooltip("벽이 터진 뒤 손이 올라오기 시작하는 때(초)")]
        [SerializeField, Min(0f)] private float _handsDelay = 0.06f;
        [Tooltip("손이 다 올라오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _handsSeconds = 0.22f;
        [Tooltip("손이 숨어 있을 때 씬 자리에서 옮겨 둔 양(px). 화면 아래로 내려 둔다")]
        [SerializeField] private Vector2 _handsHiddenOffset = new Vector2(0f, -750f);

        [Header("기억이 끊김")]
        [Tooltip("벽이 터진 뒤 기억이 끊기기까지의 시간(초). 폭발에 휩쓸리기 직전")]
        [SerializeField, Min(0.05f)] private float _cutDelay = 0.85f;
        [Tooltip("기억이 끊기며 화면을 덮는 암전")]
        [SerializeField] private Image _cutCover;
        [Tooltip("끊긴 뒤 어두운 채로 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _cutHold = 0.8f;

        private readonly List<Vector2> _debrisBase = new List<Vector2>();
        private CanvasGroup _blastAlpha;
        private Vector2 _handsBase;
        private int _row;
        private float _progress;
        private bool _holding;
        private float _swayT;
        private int _missesInRow;
        private int _missUsed;
        private Vector2 _penTip;
        private float _endT;
        private bool _broken;

        protected override void Awake()
        {
            base.Awake();
            foreach (RectTransform d in _debris) _debrisBase.Add(d.anchoredPosition);
            _blastAlpha = _blastRing.GetComponent<CanvasGroup>();
            _handsBase = _hands.anchoredPosition;
        }

        /// <summary>
        /// 지금 칸의 펜을 흔들며 누르는 동안 내리고, 뗀 자리로 칸 안인지 판정한다. 마지막 칸은 도중에 끝 장면으로 넘어간다.
        /// dt와 확인 키 입력을 사용하며, 진행도, 펜 위치, 확인 표시, 펜 자국, 칸, 떨림을 바꾼다.
        /// </summary>
        protected override void TickGame(float dt)
        {
            int last = _boxes.Count - 1;
            SteadyShake = At(_boardTremble, _row);
            _swayT += dt;
            if (ConfirmPressed()) _holding = true;
            if (_holding && ConfirmHeld()) _progress = Mathf.Min(1f, _progress + dt / _descendSeconds);
            PlacePen();
            if (_row == last && _progress >= _interruptProgress)
            {
                BeginInterrupt();
                return;
            }
            if (!_holding) return;
            // 끝까지 누르고 있으면 펜이 칸 아래 종이에 닿은 것으로 본다.
            if (_progress >= 1f)
            {
                Miss();
                return;
            }
            if (ConfirmHeld()) return;
            // 키를 뗀 순간이다.
            _holding = false;
            if (TipInsideBox()) CheckRow();
            else Miss();
        }

        /// <summary>
        /// 창을 열 때 채운 칸과 펜 자국은 두고, 지금 칸의 펜만 처음 높이로 올린다. 끝 장면의 그림은 모두 감춘다.
        /// _row를 사용하며, 진행도, 누름, 펜 위치, 금, 폭발, 조각, 손, 암전을 바꾼다.
        /// </summary>
        protected override void OnOpenGame()
        {
            _progress = 0f;
            _holding = false;
            _swayT = 0f;
            _broken = false;
            SetAlpha(_blastFlash, 0f);
            SetAlpha(_cutCover, 0f);
            SetAlpha(_haze, 0f);
            SetDefocus(0f);
            _blastRing.localScale = Vector3.one;
            _blastRing.gameObject.SetActive(false);
            foreach (RectTransform c in _wallCracks)
            {
                c.localScale = new Vector3(0f, 1f, 1f);
                c.gameObject.SetActive(false);
            }
            _hands.anchoredPosition = _handsBase + _handsHiddenOffset;
            _hands.gameObject.SetActive(false);
            HideDebris();
            PlacePen();
        }

        /// <summary>
        /// 점검표를 처음 상태로 되돌린다.
        /// 입력값은 없으며, 칸, 확인 표시, 펜 자국과 OnOpenGame이 바꾸는 상태를 바꾼다.
        /// </summary>
        protected override void ResetGame()
        {
            _row = 0;
            _missesInRow = 0;
            _missUsed = 0;
            foreach (GameObject m in _checkMarks) m.SetActive(false);
            foreach (RectTransform m in _missMarks) m.gameObject.SetActive(false);
            OnOpenGame();
        }

        /// <summary>
        /// 누르는 중에 다른 창이 열리면 판정 없이 펜을 처음 높이로 올린다.
        /// 입력값은 없으며, 누름과 진행도를 바꾼다.
        /// </summary>
        protected override void OnInputBlocked()
        {
            if (!_holding) return;
            _holding = false;
            _progress = 0f;
        }

        /// <summary>
        /// 마지막 칸 앞에서 끝 장면을 진행한다. 흔들림이 치솟고, 오른쪽을 돌아보는 순간 벽에 금이 퍼지다 터지며 폭발이 덮쳐 온다.
        /// 두 손이 올라와 막으며 몸이 뒤로 젖혀져 화면이 멀어지고, 초점이 풀리다 화면이 검게 끊긴다. dt와 끝 장면 설정을 사용하며,
        /// 떨림, 펜, 화면 옮김·크기·기울기, 금, 폭발, 조각, 손, 초점, 뿌연 막, 암전을 바꾸고 끊긴 뒤 머무는 시간이 지나면 true를 반환한다.
        /// </summary>
        protected override bool TickEnding(float dt)
        {
            _endT += dt;
            float breakT = _lookDelay + _lookSeconds - _crackLead + _crackSeconds;
            float cutT = breakT + _cutDelay;
            if (_endT >= cutT)
            {
                // 폭발에 휩쓸리기 직전 기억이 끊긴다.
                SetAlpha(_cutCover, 1f);
                SteadyShake = 0f;
                return _endT >= cutT + _cutHold;
            }
            SteadyShake = Mathf.Lerp(At(_boardTremble, _row), _quakeShake, Mathf.Clamp01(_endT / _quakeSeconds));
            _swayT += dt;
            PlacePen();
            TickCracks(Mathf.Clamp01((_endT - (breakT - _crackSeconds)) / _crackSeconds));
            float look = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_endT - _lookDelay) / _lookSeconds));
            float after = _endT - breakT;
            float lean = 0f;
            if (after >= 0f)
            {
                if (!_broken) BreakWall();
                TickBlast(after);
                float h = Ease(Mathf.Clamp01((after - _handsDelay) / _handsSeconds));
                _hands.anchoredPosition = _handsBase + _handsHiddenOffset * (1f - h);
                lean = Ease(Mathf.Clamp01(after / _leanSeconds));
                // 젖혀진 뒤부터 끊기기 직전까지 초점이 점점 풀린다.
                float blur = Mathf.Clamp01((after - _leanSeconds * 0.4f) / (_cutDelay - _leanSeconds * 0.4f));
                SetDefocus(blur);
                SetAlpha(_haze, _hazePeak * blur);
            }
            // 화면이 멀어져도 폭발 자리가 화면 가운데 근처에 머물게 옮김을 맞춘다.
            float scale = Mathf.Lerp(1f, _leanScale, lean);
            ContentScale = scale;
            ContentAngle = _leanAngle * lean;
            ContentOffset = _lookOffset * look + _blastRing.anchoredPosition * (1f - scale) + _leanOffset * lean;
            return false;
        }

        /// <summary>
        /// 초점이 풀린 정도만큼 그림마다 겹친 그림을 좌우로 어긋나게 한다. 0이면 겹친 그림을 끈다.
        /// amount(0~1), 겹친 그림 목록, _defocusDistance를 사용하며, 겹친 그림의 켜짐과 어긋남을 바꾼다.
        /// </summary>
        private void SetDefocus(float amount)
        {
            for (int i = 0; i < _defocusGhosts.Count; i++)
            {
                Shadow ghost = _defocusGhosts[i];
                ghost.enabled = amount > 0f;
                float side = i % 2 == 0 ? 1f : -1f;
                ghost.effectDistance = new Vector2(side * _defocusDistance * amount, -side * _defocusDistance * 0.35f * amount);
            }
        }

        /// <summary>
        /// 벽에 금이 퍼지게 한다. 금마다 조금씩 늦게 뻗는다.
        /// t(0~1)와 금 목록을 사용하며, 금의 표시와 길이를 바꾼다.
        /// </summary>
        private void TickCracks(float t)
        {
            for (int i = 0; i < _wallCracks.Count; i++)
            {
                float k = Mathf.Clamp01(t * 1.4f - i * 0.05f);
                if (k > 0f && !_wallCracks[i].gameObject.activeSelf) _wallCracks[i].gameObject.SetActive(true);
                _wallCracks[i].localScale = new Vector3(Ease(k), 1f, 1f);
            }
        }

        /// <summary>
        /// 벽이 터진다. 폭발 덩어리, 벽 조각, 두 손을 보이고 크게 흔든다.
        /// 입력값은 없으며, _broken, 폭발과 조각과 손의 표시, 흔들림을 바꾼다.
        /// </summary>
        private void BreakWall()
        {
            _broken = true;
            _blastRing.gameObject.SetActive(true);
            for (int i = 0; i < _debris.Count; i++)
            {
                _debris[i].anchoredPosition = _debrisBase[i];
                _debris[i].gameObject.SetActive(true);
            }
            _hands.gameObject.SetActive(true);
            Shake(_breakShake);
        }

        /// <summary>
        /// 벽이 터진 뒤 폭발 빛, 폭발 덩어리, 벽 조각을 그린다. 빛은 한순간 번쩍인 뒤 잦아들었다가 폭발이 덮쳐 오며 다시 밝아진다.
        /// after(벽이 터진 뒤 지난 시간)와 폭발 설정을 사용하며, 폭발 빛의 투명도, 덩어리 크기·투명도, 조각 위치·크기·각도를 바꾼다.
        /// </summary>
        private void TickBlast(float after)
        {
            float burst = after < 0.04f ? after / 0.04f : Mathf.Pow(1f - Mathf.Clamp01((after - 0.04f) / 0.3f), 2f);
            float rising = Mathf.Clamp01((after - 0.25f) / Mathf.Max(0.01f, _cutDelay - 0.25f)) * 0.8f;
            SetAlpha(_blastFlash, _flashPeak * Mathf.Max(burst, rising));
            float grow = Ease(Mathf.Clamp01(after / _cutDelay));
            _blastRing.localScale = Vector3.one * Mathf.Lerp(1f, _blastRingScale, grow);
            _blastAlpha.alpha = 1f;
            float fly = Ease(Mathf.Clamp01(after / 0.5f));
            for (int i = 0; i < _debris.Count; i++)
            {
                float angle = (i + 0.5f) / _debris.Count * Mathf.PI * 2f;
                _debris[i].anchoredPosition = _debrisBase[i] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_debrisDistance * fly);
                // 화면 쪽으로 날아오는 조각은 점점 크게 보인다.
                _debris[i].localScale = Vector3.one * (1f + 3f * fly);
                _debris[i].localEulerAngles = new Vector3(0f, 0f, 360f * fly * (i % 2 == 0 ? 1f : -1.4f));
            }
        }

        /// <summary>
        /// 펜 끝을 지금 칸 위, 진행도 높이, 흔들림만큼 비킨 자리에 놓는다.
        /// _row, _progress, _swayT, 흔들림 설정을 사용하며, _penTip과 펜 위치를 바꾼다.
        /// </summary>
        private void PlacePen()
        {
            RectTransform box = _boxes[_row];
            float assist = _missesInRow >= _assistMisses ? _assistScale : 1f;
            float sway = Mathf.Sin(_swayT * At(_swaySpeeds, _row)) * At(_swayAmplitudes, _row) * assist;
            float top = box.anchoredPosition.y + _liftHeight;
            float bottom = box.anchoredPosition.y - box.rect.height;
            _penTip = new Vector2(box.anchoredPosition.x + sway, Mathf.Lerp(top, bottom, _progress));
            _pen.anchoredPosition = _penTip;
        }

        /// <summary>
        /// 펜 끝이 지금 칸 안에 있는지 본다.
        /// _penTip과 지금 칸의 위치·크기를 사용하며, 칸 안이면 true를 반환한다.
        /// </summary>
        private bool TipInsideBox()
        {
            RectTransform box = _boxes[_row];
            Vector2 d = _penTip - box.anchoredPosition;
            return Mathf.Abs(d.x) <= box.rect.width * 0.5f && Mathf.Abs(d.y) <= box.rect.height * 0.5f;
        }

        /// <summary>
        /// 지금 칸에 확인 표시를 긋고 다음 칸으로 넘어간다.
        /// _row를 사용하며, 확인 표시, _row, 놓친 횟수, 진행도, 흔들림을 바꾼다.
        /// </summary>
        private void CheckRow()
        {
            if (_row < _checkMarks.Count) _checkMarks[_row].SetActive(true);
            _row = Mathf.Min(_row + 1, _boxes.Count - 1);
            _missesInRow = 0;
            _progress = 0f;
            _swayT = 0f;
            Shake(4f);
        }

        /// <summary>
        /// 칸 밖에 펜 자국을 남기고 그 칸을 처음 높이부터 다시 하게 한다.
        /// _penTip과 펜 자국 목록을 사용하며, 펜 자국 표시, 놓친 횟수, 누름, 진행도, 흔들림을 바꾼다.
        /// </summary>
        private void Miss()
        {
            if (_missMarks.Count > 0)
            {
                RectTransform mark = _missMarks[_missUsed % _missMarks.Count];
                mark.anchoredPosition = _penTip;
                mark.gameObject.SetActive(true);
                _missUsed++;
            }
            _missesInRow++;
            _holding = false;
            _progress = 0f;
            Shake(7f);
        }

        /// <summary>
        /// 마지막 칸으로 내려가는 도중 끝 장면을 시작한다.
        /// 입력값은 없으며, 누름, _endT, _broken, 단계를 바꾼다.
        /// </summary>
        private void BeginInterrupt()
        {
            _holding = false;
            _endT = 0f;
            _broken = false;
            Finish();
        }

        /// <summary>
        /// 벽 조각을 감추고 제자리에 둔다.
        /// 조각 목록과 _debrisBase를 사용하며, 조각의 표시, 위치, 크기를 바꾼다.
        /// </summary>
        private void HideDebris()
        {
            for (int i = 0; i < _debris.Count; i++)
            {
                _debris[i].gameObject.SetActive(false);
                if (i < _debrisBase.Count) _debris[i].anchoredPosition = _debrisBase[i];
                _debris[i].localScale = Vector3.one;
            }
        }

        /// <summary>
        /// 그림의 투명도만 바꾼다.
        /// image와 alpha를 사용하며, 그 그림의 색을 바꾼다.
        /// </summary>
        private static void SetAlpha(Graphic image, float alpha)
        {
            Color c = image.color;
            c.a = alpha;
            image.color = c;
        }

        /// <summary>
        /// 처음에 빠르고 끝에서 느려지는 움직임 값을 계산한다.
        /// t(0~1)를 사용하며, 0~1 값을 반환한다.
        /// </summary>
        private static float Ease(float t) => 1f - (1f - t) * (1f - t);

        /// <summary>
        /// 칸 순서로 정한 값 목록에서 그 칸의 값을 꺼낸다. 목록이 짧으면 마지막 값을 쓴다.
        /// values와 index를 사용하며, 값(목록이 비면 0)을 반환한다.
        /// </summary>
        private static float At(List<float> values, int index)
        {
            if (values.Count == 0) return 0f;
            return values[Mathf.Clamp(index, 0, values.Count - 1)];
        }
    }
}
