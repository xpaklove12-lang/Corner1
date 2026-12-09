using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Events;

namespace EyeMaze
{
    /// <summary>
    /// 눈 모양을 이루는 선 조각을 퍼즐을 풀 때마다 하나씩 천천히 그어 보인다.
    /// 손님마다 다른 마음 모양 선도 같은 순서 끝에 이어 그리고, 모든 조각이 그려지면 알린다.
    /// </summary>
    public class EyeLineReveal : MonoBehaviour
    {
        [Serializable]
        private class HeartShape
        {
            [Tooltip("이 마음 모양을 쓸 손님의 이름(Person의 이름)")]
            public string PersonName;
            [Tooltip("마음 모양을 이루는 선 조각")]
            public List<LineRenderer> Lines = new List<LineRenderer>();
        }

        [Header("선 조각")]
        [Tooltip("눈 모양 선 조각. 그려질 순서대로 적는다")]
        [SerializeField] private List<LineRenderer> _eyePieces = new List<LineRenderer>();
        [Tooltip("속눈썹. 눈 모양 조각 다음에 한 번에 같이 그려진다")]
        [SerializeField] private List<LineRenderer> _lashes = new List<LineRenderer>();
        [Tooltip("손님별 마음 모양. 눈 모양이 다 그려진 뒤에 그려진다")]
        [SerializeField] private List<HeartShape> _hearts = new List<HeartShape>();
        [Tooltip("지금 손님. 마음 모양을 고르는 데 쓴다")]
        [SerializeField] private Person _person;

        [Header("처음부터 보이는 눈")]
        [Tooltip("처음부터 그려져 있는 눈 모양 선. 그려지는 조각이 아니라 배경으로 연하게 보인다")]
        [SerializeField] private List<LineRenderer> _staticLines = new List<LineRenderer>();
        [Tooltip("처음부터 보이는 눈 그림(흰자 그림, 홍채 그림). 배경으로 연하게 보인다")]
        [SerializeField] private List<SpriteRenderer> _staticSprites = new List<SpriteRenderer>();

        [Header("홍채")]
        [Tooltip("홍채 그림. 처음부터 아주 연하게 보인다")]
        [SerializeField] private SpriteRenderer _irisSprite;
        [Tooltip("홍채 테두리 선. 처음부터 아주 연하게 보인다")]
        [SerializeField] private LineRenderer _irisRim;
        [Tooltip("홍채 그림과 테두리의 진하기(0~1). 낮을수록 흐리다")]
        [SerializeField, Range(0f, 1f)] private float _irisOpacity = 0.12f;

        [Header("농도")]
        [Tooltip("눈 모양 선의 진하기(0~1). 낮을수록 뒤 배경처럼 연하다. 마음 모양은 그대로 진하다")]
        [SerializeField, Range(0f, 1f)] private float _lineOpacity = 0.35f;
        [Tooltip("다 그려진 뒤 나타나는 눈 그림의 진하기(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _spriteOpacity = 0.4f;

        [Header("완성")]
        [Tooltip("선이 다 그려지면 서서히 나타나는 눈 그림(흰자 그림, 홍채 그림). 처음에는 투명하다")]
        [SerializeField] private List<SpriteRenderer> _fadeInSprites = new List<SpriteRenderer>();
        [Tooltip("그림이 나타나는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 1.5f;

        [Header("그리기")]
        [Tooltip("선 한 조각이 그어지는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _drawSeconds = 1.2f;
        [Tooltip("퍼즐 하나를 풀 때 그어지는 조각 수")]
        [SerializeField, Min(1)] private int _piecesPerSolve = 1;

        [Header("이벤트")]
        [Tooltip("모든 조각이 그려지면 부른다")]
        [SerializeField] private UnityEvent _allDrawn = new UnityEvent();

        private readonly List<LineRenderer> _order = new List<LineRenderer>();
        private readonly List<Vector3[]> _points = new List<Vector3[]>();
        // 한 번에 그려지는 단계마다 그 단계가 시작하는 _order 번호. 속눈썹은 여러 줄이 한 단계다
        private readonly List<int> _stepStarts = new List<int>();
        private int _drawn;
        private int _pending;
        private bool _running;
        private bool _ready;

        /// <summary>마음 모양까지 모든 조각이 그려졌는지</summary>
        public bool Completed => _order.Count > 0 && _drawn >= _order.Count;

        private IEnumerator Start()
        {
            // 눈 그림 컴포넌트가 첫 프레임에 선을 다 그린 뒤에 모양을 기억하고 숨긴다.
            yield return null;
            BuildOrder();
            HideAll();
            SetSpritesAlpha(0f);
            foreach (SpriteRenderer sprite in _staticSprites)
            {
                if (sprite == null) continue;
                Color c = sprite.color; c.a = _spriteOpacity; sprite.color = c;
            }
            if (_irisSprite != null)
            {
                Color c = _irisSprite.color; c.a = _irisOpacity; _irisSprite.color = c;
            }
            _ready = true;
        }

        /// <summary>
        /// 눈 그림 스프라이트들의 투명도를 정한다.
        /// alpha(0~1)를 사용하며, 스프라이트의 색 알파를 바꾼다.
        /// </summary>
        private void SetSpritesAlpha(float alpha)
        {
            foreach (SpriteRenderer sprite in _fadeInSprites)
            {
                if (sprite == null) continue;
                Color c = sprite.color; c.a = alpha * _spriteOpacity; sprite.color = c;
            }
        }

        /// <summary>
        /// 눈 그림 스프라이트를 서서히 나타낸다.
        /// 입력값은 없으며, 스프라이트의 알파를 바꾼다.
        /// </summary>
        private IEnumerator FadeInRoutine()
        {
            for (float t = 0f; t < _fadeSeconds; t += Time.deltaTime)
            {
                SetSpritesAlpha(t / _fadeSeconds);
                yield return null;
            }
            SetSpritesAlpha(1f);
        }

        /// <summary>
        /// 그릴 순서를 만든다. 눈 모양 조각 뒤에 지금 손님의 마음 모양 조각을 잇고, 선 점을 기억해 둔다.
        /// 지금 손님과 조각 목록을 사용하며, 그릴 순서와 점 목록을 채운다.
        /// </summary>
        private void BuildOrder()
        {
            _order.Clear();
            _points.Clear();
            _stepStarts.Clear();
            foreach (LineRenderer piece in _eyePieces) { _stepStarts.Add(_order.Count); _order.Add(piece); }
            if (_lashes.Count > 0) { _stepStarts.Add(_order.Count); _order.AddRange(_lashes); }
            string name = _person != null ? _person.DisplayName : null;
            foreach (HeartShape heart in _hearts)
            {
                if (heart.PersonName != name) continue;
                foreach (LineRenderer line in heart.Lines) { _stepStarts.Add(_order.Count); _order.Add(line); }
            }
            foreach (LineRenderer line in _order)
            {
                if (line == null) { _points.Add(new Vector3[0]); continue; }
                line.enabled = true;
                Vector3[] pts = new Vector3[line.positionCount];
                line.GetPositions(pts);
                _points.Add(pts);
            }
            foreach (HeartShape heart in _hearts)
            {
                if (heart.PersonName == name) continue;
                foreach (LineRenderer line in heart.Lines) if (line != null) line.positionCount = 0;
            }
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            // 눈 모양 선은 뒤 배경처럼 연하게 보이도록 매 프레임 진하기를 맞춘다.
            foreach (LineRenderer piece in _eyePieces) FadeLine(piece);
            foreach (LineRenderer piece in _lashes) FadeLine(piece);
            foreach (LineRenderer piece in _staticLines) FadeLine(piece);
            if (_irisRim != null)
            {
                Color rim = _irisRim.startColor;
                if (!Mathf.Approximately(rim.a, _irisOpacity)) { rim.a = _irisOpacity; _irisRim.startColor = rim; _irisRim.endColor = rim; }
            }
            // 눈 그림이 선을 다시 그려도 아직 그리지 않은 조각은 계속 숨긴다.
            for (int i = _drawn; i < _order.Count; i++)
            {
                if (_order[i] == null) continue;
                if (_running && i == _drawn) continue;
                if (_order[i].positionCount != 0) _order[i].positionCount = 0;
            }
        }

        /// <summary>
        /// 눈 모양 선의 진하기를 연한 값으로 맞춘다.
        /// piece를 사용하며, 선의 시작과 끝 색 알파를 바꾼다.
        /// </summary>
        private void FadeLine(LineRenderer piece)
        {
            if (piece == null) return;
            Color c = piece.startColor;
            if (Mathf.Approximately(c.a, _lineOpacity)) return;
            c.a = _lineOpacity;
            piece.startColor = c;
            piece.endColor = c;
        }

        /// <summary>
        /// 모든 선 조각을 보이지 않게 한다. 점 수를 0으로 두며, 그릴 때 기억해 둔 점으로 다시 긋는다.
        /// 입력값은 없으며, 선 조각의 점 수와 그려진 수를 바꾼다.
        /// </summary>
        private void HideAll()
        {
            _drawn = 0;
            foreach (LineRenderer line in _order) if (line != null) line.positionCount = 0;
        }

        /// <summary>
        /// 퍼즐 하나를 풀었을 때 부른다. 정해진 수만큼 다음 조각을 차례로 긋는다.
        /// 입력값은 없으며, 그릴 조각 수를 늘리고 그리기를 시작한다.
        /// </summary>
        public void RevealNext()
        {
            _pending += _piecesPerSolve;
            if (!_running) StartCoroutine(DrawRoutine());
        }

        /// <summary>
        /// 가장 나중에 그린 조각 하나를 지운다. 잘못 눌러 패널티를 받았을 때 부른다. 선을 긋는 중이거나 그린 조각이 없으면 하지 않는다.
        /// 입력값은 없으며, 그려진 수와 눈 그림의 투명도를 바꾼다.
        /// </summary>
        public void EraseLast()
        {
            if (!_ready || _running || _drawn <= 0) return;
            int start = 0;
            foreach (int step in _stepStarts) if (step < _drawn) start = step;
            for (int i = start; i < _drawn; i++) if (_order[i] != null) _order[i].positionCount = 0;
            _drawn = start;
            SetSpritesAlpha(0f);
        }

        /// <summary>
        /// 한 단계로 그려지는 줄들의 끝 번호를 알려 준다.
        /// first(단계가 시작하는 _order 번호)를 사용하며, 그 단계 바로 다음 줄의 번호를 반환한다.
        /// </summary>
        private int StepEnd(int first)
        {
            foreach (int step in _stepStarts) if (step > first) return step;
            return _order.Count;
        }

        /// <summary>
        /// 기다리는 조각을 하나씩 천천히 긋는다. 모두 그려지면 알린다.
        /// 입력값은 없으며, 선 조각의 점 수와 그려진 수를 바꾼다.
        /// </summary>
        private IEnumerator DrawRoutine()
        {
            _running = true;
            while (!_ready) yield return null;
            while (_pending > 0 && _drawn < _order.Count)
            {
                int first = _drawn;
                int end = StepEnd(first);
                for (float t = 0f; t < _drawSeconds; t += Time.deltaTime)
                {
                    for (int i = first; i < end; i++) SetProgress(_order[i], _points[i], t / _drawSeconds);
                    yield return null;
                }
                for (int i = first; i < end; i++) SetProgress(_order[i], _points[i], 1f);
                _drawn = end;
                _pending--;
            }
            _pending = 0;
            _running = false;
            if (Completed)
            {
                if (_fadeInSprites.Count > 0) yield return FadeInRoutine();
                _allDrawn.Invoke();
            }
        }

        /// <summary>
        /// 선을 시작점부터 지정한 비율까지만 보이게 한다.
        /// line, pts(원래 점), ratio(0~1)를 사용하며, 선의 점을 바꾼다.
        /// </summary>
        private static void SetProgress(LineRenderer line, Vector3[] pts, float ratio)
        {
            if (line == null || pts.Length < 2) return;
            float f = Mathf.Clamp01(ratio) * (pts.Length - 1);
            int whole = Mathf.Min(Mathf.FloorToInt(f), pts.Length - 1);
            float frac = f - whole;
            int count = whole + 1 + (whole < pts.Length - 1 ? 1 : 0);
            line.positionCount = count;
            for (int i = 0; i <= whole; i++) line.SetPosition(i, pts[i]);
            if (whole < pts.Length - 1) line.SetPosition(whole + 1, Vector3.Lerp(pts[whole], pts[whole + 1], frac));
        }
    }
}
