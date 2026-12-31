using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>떠오른 광경에서 볼 곳을 차례로 옮겨 가는 시선과 눈꺼풀, 초점, 눈부심을 시간에 맞춰 계산한다.</summary>
    [Serializable]
    internal sealed class GlimpseGaze
    {
        [Tooltip("볼 곳을 정하지 않은 사진에서 눈을 뜨는 시간(초)")]
        [SerializeField, Min(.01f)] private float _openSeconds = .45f;
        [Tooltip("볼 곳을 정하지 않은 사진에서 눈을 다 뜬 뒤 초점이 마저 잡히는 시간(초)")]
        [SerializeField, Min(0f)] private float _focusSeconds = .5f;
        [SerializeField, Range(0f, 2f)] private float _glare = .75f;
        [Tooltip("볼 곳을 정하지 않은 사진에서 글이 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = .8f;
        [Tooltip("눈을 뜰 때 시선이 앞서 본 곳 쪽으로 치우쳐 있는 정도. 두 곳 사이의 거리에 대한 비율이다")]
        [SerializeField, Range(0f, 1f)] private float _arriveShift = .42f;
        [Tooltip("눈을 감는 동안 시선이 다음 곳 쪽으로 먼저 움직이는 정도")]
        [SerializeField, Range(0f, 1f)] private float _leaveShift = .1f;
        [Tooltip("초점이 완전히 풀렸을 때의 흐림. 원의 지름에 대한 비율이다")]
        [SerializeField, Range(0f, .2f)] private float _blur = .056f;
        [Tooltip("눈을 감는 동안 초점이 풀리는 정도")]
        [SerializeField, Range(0f, 1f)] private float _closeBlur = .45f;
        private CaseDay.Look[] _looks;
        private Vector3 _whole;
        private float _startAt;
        private float _closeAt;
        private float _finalCloseSeconds;

        /// <summary>보고 있는 곳의 중심(x, y)과 담는 범위(z)</summary>
        internal Vector3 View { get; private set; }
        /// <summary>눈을 감은 정도. 1이면 다 감았다.</summary>
        internal float Lid { get; private set; }
        internal float Blur { get; private set; }
        internal float Glare { get; private set; }
        /// <summary>볼 곳을 다 보아 글이 나와도 되는 시각</summary>
        internal float EndsAt { get; private set; }

        /// <summary>사진 shot을 startAt초부터 판독한다. 시선이 없으면 whole을 보고 마지막 눈 감김까지의 시간을 EndsAt에 저장한다.</summary>
        internal void Begin(CaseDay.Shot shot, Vector3 whole, float startAt)
        {
            _looks = shot.Looks;
            _whole = whole;
            _startAt = startAt;
            _closeAt = startAt;
            for (int i = 0; i < _looks.Length; i++) _closeAt += Length(i);
            if (_looks.Length == 0) _closeAt += _openSeconds + _focusSeconds + _holdSeconds;
            _finalCloseSeconds = shot.FinalCloseSeconds;
            EndsAt = _closeAt + _finalCloseSeconds;
            Move(0f);
        }

        /// <summary>경과 시간 elapsed가 사진에 지정한 마지막 눈 감김을 지났으면 참을 반환한다.</summary>
        internal bool HasFaded(float elapsed) => _finalCloseSeconds > 0f && elapsed >= EndsAt;

        /// <summary>연출이 시작된 뒤 elapsed초가 지난 순간의 시선과 눈의 상태를 구해 저장한다.</summary>
        internal void Move(float elapsed)
        {
            if (_finalCloseSeconds > 0f && elapsed >= _closeAt)
            {
                float closing = Mathf.SmoothStep(0f, 1f, (elapsed - _closeAt) / _finalCloseSeconds);
                Set(_looks.Length == 0 ? _whole : ViewOf(_looks[^1]), closing, _closeBlur * closing, 0f);
                return;
            }
            float time = elapsed - _startAt;
            if (_looks.Length == 0)
            {
                Open(_whole, _whole, time, _openSeconds, _focusSeconds, _glare);
                return;
            }
            int index = 0;
            while (index < _looks.Length - 1 && time >= Length(index)) time -= Length(index++);
            CaseDay.Look look = _looks[index];
            Vector3 view = ViewOf(look);
            Vector3 from = index > 0 ? ViewOf(_looks[index - 1]) : view;
            if (look.PullSeconds > 0f)
            {
                Pull(from, view, time / look.PullSeconds);
                return;
            }
            if (index > 0)
            {
                if (time < look.CloseSeconds)
                {
                    float closed = time / look.CloseSeconds;
                    Set(Shift(from, view, _leaveShift * closed * closed), Mathf.Pow(closed, 1.8f), _closeBlur * closed, 0f);
                    return;
                }
                time -= look.CloseSeconds + look.ShutSeconds;
            }
            Open(from, view, time, look.OpenSeconds, look.FocusSeconds, look.Glare);
        }

        /// <summary>time초째 눈을 뜨는 중의 상태를 저장한다. 시선은 from 쪽에서 view로 미끄러지고, 다 뜨기 전부터 초점이 잡히며 눈부심 glare가 가라앉는다.</summary>
        private void Open(Vector3 from, Vector3 view, float time, float open, float focus, float glare)
        {
            float lid = Mathf.Pow(1f - Mathf.Clamp01(time / open), 2.2f);
            float arrived = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / (open + focus * .95f)), 2.2f);
            float sharp = Mathf.SmoothStep(0f, 1f, (time - open * .45f) / (focus + open * .55f));
            float calm = Mathf.SmoothStep(0f, 1f, time / (open + focus));
            Set(Shift(view, from, _arriveShift * (1f - arrived)), lid, 1f - sharp, glare * (1f - calm));
        }

        /// <summary>눈을 뜬 채 from에서 view로 옮겨 가는 상태를 저장한다. progress는 0에서 1이며, 천천히 시작해 천천히 멈춘다.</summary>
        private void Pull(Vector3 from, Vector3 view, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float eased = t * t * t * (t * (6f * t - 15f) + 10f);
            // 범위를 곱으로 바꿔야 물러나는 빠르기가 고르게 보인다.
            float size = from.z * Mathf.Pow(view.z / from.z, eased);
            float moved = Mathf.Approximately(from.z, view.z) ? eased : (size - from.z) / (view.z - from.z);
            Vector3 current = Vector3.Lerp(from, view, moved);
            current.z = size;
            Set(current, 0f, 0f, 0f);
        }

        /// <summary>시선 view와 감은 정도 lid, 풀린 초점 blur, 눈부심 glare를 저장한다. blur는 0에서 1로 받아 실제 흐림으로 바꾼다.</summary>
        private void Set(Vector3 view, float lid, float blur, float glare)
        {
            View = view;
            Lid = lid;
            Blur = _blur * blur;
            Glare = glare;
        }

        /// <summary>index번째 곳을 보는 데 드는 시간을 반환한다. 첫 번째 곳은 감고 있던 눈을 뜨기만 한다.</summary>
        private float Length(int index)
        {
            CaseDay.Look look = _looks[index];
            if (look.PullSeconds > 0f) return look.PullSeconds + look.HoldSeconds;
            float blink = index > 0 ? look.CloseSeconds + look.ShutSeconds : 0f;
            return blink + look.OpenSeconds + look.FocusSeconds + look.HoldSeconds;
        }

        /// <summary>look의 중심과 범위를 한 값으로 묶어 반환한다.</summary>
        private static Vector3 ViewOf(CaseDay.Look look) => new Vector3(look.Center.x, look.Center.y, look.Size);

        /// <summary>범위는 view 그대로 두고 중심만 toward 쪽으로 amount만큼 옮긴 시선을 반환한다.</summary>
        private static Vector3 Shift(Vector3 view, Vector3 toward, float amount)
        {
            Vector3 shifted = Vector3.Lerp(view, toward, amount);
            shifted.z = view.z;
            return shifted;
        }
    }
}
