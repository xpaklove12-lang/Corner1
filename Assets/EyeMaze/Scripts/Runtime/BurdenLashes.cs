using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 위 속눈썹을 부담감 게이지 칸으로 쓴다. 부담감이 차는 만큼 왼쪽 속눈썹부터 차례로, 한 속눈썹 안에서는 아래(눈꺼풀 쪽)에서 위로 빨갛게 차오르고, 높으면 떨린다.
    /// 속눈썹의 모양과 위치는 눈 그림이 정하고, 이 컴포넌트는 그 위에 색과 떨림만 덧입힌다.
    /// </summary>
    public class BurdenLashes : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private EyeVisual _eye;

        [Header("채움")]
        [Tooltip("부담감이 찬 속눈썹의 색")]
        [SerializeField] private Color _fullColor = new Color(0.95f, 0.2f, 0.2f, 1f);
        [Tooltip("속눈썹 색이 부담감을 따라가는 시간(초). 0이면 바로 바뀐다")]
        [SerializeField, Min(0f)] private float _followSeconds = 0.3f;
        [Tooltip("속눈썹의 정렬 순서. 윗눈꺼풀 선(22)보다 낮게 두어 눈과 겹치는 뿌리 부분이 눈꺼풀 뒤로 가려지게 한다")]
        [SerializeField] private int _sortingOrder = 21;

        [Header("떨림")]
        [Tooltip("이 부담감부터 속눈썹이 떨린다. 가득 찼을 때 가장 세다")]
        [SerializeField, Range(0f, 1f)] private float _trembleFrom = 0.8f;
        [Tooltip("가장 셀 때 속눈썹 끝이 흔들리는 거리")]
        [SerializeField, Min(0f)] private float _trembleAmount = 0.06f;
        [Tooltip("떨림 빠르기")]
        [SerializeField, Min(0f)] private float _trembleSpeed = 40f;

        // 표시 중인 부담감
        private float _shown;
        // 속눈썹마다 눈 그림이 그린 기준 점과 색, 이 컴포넌트가 마지막으로 쓴 점과 색
        private Vector3[] _base0 = new Vector3[0];
        private Vector3[] _base1 = new Vector3[0];
        private Color[] _baseColor = new Color[0];
        private Vector3[] _written0 = new Vector3[0];
        private Vector3[] _written1 = new Vector3[0];
        private Color[] _writtenColor = new Color[0];
        private bool[] _hasBase = new bool[0];
        // 반쯤 찬 속눈썹을 칠하는 그라디언트 (매 프레임 새로 만들지 않는다)
        private readonly Gradient _gradient = new Gradient();

        void LateUpdate()
        {
            LineRenderer[] lashes = _eye.Lashes;
            if (lashes == null) return;
            EnsureBuffers(lashes.Length);

            float target = _director.Burden;
            _shown = _followSeconds <= 0f ? target : Mathf.MoveTowards(_shown, target, Time.deltaTime / _followSeconds);

            int count = 0;
            foreach (LineRenderer l in lashes) if (l != null && l.enabled) count++;
            if (count == 0) return;
            float tremble = _shown <= _trembleFrom ? 0f : Mathf.Clamp01((_shown - _trembleFrom) / Mathf.Max(0.0001f, 1f - _trembleFrom));

            int order = 0;
            for (int i = 0; i < lashes.Length; i++)
            {
                LineRenderer l = lashes[i];
                if (l == null || !l.enabled || l.positionCount < 2) continue;
                TakeBase(i, l);
                // 왼쪽 속눈썹이 다 차야 다음 속눈썹이 차기 시작한다.
                float fill = Mathf.Clamp01(_shown * count - order);
                order++;
                Vector3 tip = _base1[i];
                if (tremble > 0f)
                {
                    float t = Time.time * _trembleSpeed;
                    tip += new Vector3(Mathf.Sin(t + i * 1.7f), Mathf.Cos(t * 1.3f + i * 2.3f), 0f) * (_trembleAmount * tremble);
                }
                Write(i, l, _base0[i], tip, fill);
            }
        }

        /// <summary>
        /// 속눈썹 수에 맞춰 기준과 기록 배열을 다시 만든다. 수가 같으면 그대로 둔다.
        /// count를 사용하며, 기준 점과 색, 기록 배열을 바꾼다.
        /// </summary>
        private void EnsureBuffers(int count)
        {
            if (_hasBase.Length == count) return;
            _base0 = new Vector3[count];
            _base1 = new Vector3[count];
            _baseColor = new Color[count];
            _written0 = new Vector3[count];
            _written1 = new Vector3[count];
            _writtenColor = new Color[count];
            _hasBase = new bool[count];
        }

        /// <summary>
        /// 속눈썹이 이 컴포넌트가 마지막으로 쓴 값과 다르면 눈 그림이 다시 그린 것이므로, 지금 점과 색을 새 기준으로 받아 둔다.
        /// i와 l을 사용하며, 그 속눈썹의 기준 점과 색을 바꾼다.
        /// </summary>
        private void TakeBase(int i, LineRenderer l)
        {
            Vector3 p0 = l.GetPosition(0);
            Vector3 p1 = l.GetPosition(l.positionCount - 1);
            Color c = l.startColor;
            if (_hasBase[i] && l.positionCount == 4 && p0 == _written0[i] && p1 == _written1[i] && c == _writtenColor[i]) return;
            _hasBase[i] = true;
            _base0[i] = p0;
            _base1[i] = p1;
            _baseColor[i] = c;
        }

        /// <summary>
        /// 속눈썹에 점을 쓰고, 아래(첫 점)에서 fill 비율까지는 찬 색, 그 위는 기준 색으로 경계가 또렷하게 칠한다. 색은 점마다 정해지므로 경계 자리에 점 두 개를 바로 붙여 넣는다. 다시 그렸는지 알아보도록 쓴 값을 기록한다.
        /// i, l, 두 점, fill, 기준 색, _fullColor, _sortingOrder를 사용하며, 속눈썹의 정렬 순서, 점과 색 그라디언트, 기록 배열을 바꾼다.
        /// </summary>
        private void Write(int i, LineRenderer l, Vector3 p0, Vector3 p1, float fill)
        {
            float edge = Mathf.Clamp(fill, 0.001f, 0.998f);
            l.sortingOrder = _sortingOrder;
            l.positionCount = 4;
            l.SetPosition(0, p0);
            l.SetPosition(1, Vector3.Lerp(p0, p1, edge));
            l.SetPosition(2, Vector3.Lerp(p0, p1, edge + 0.001f));
            l.SetPosition(3, p1);
            Color empty = _baseColor[i];
            Color full = new Color(_fullColor.r, _fullColor.g, _fullColor.b, empty.a);
            if (fill <= 0f) Shapes.SetColor(l, empty);
            else if (fill >= 1f) Shapes.SetColor(l, full);
            else
            {
                _gradient.SetKeys(
                    new[] { new GradientColorKey(full, 0f), new GradientColorKey(full, edge), new GradientColorKey(empty, edge + 0.001f), new GradientColorKey(empty, 1f) },
                    new[] { new GradientAlphaKey(empty.a, 0f), new GradientAlphaKey(empty.a, 1f) });
                l.colorGradient = _gradient;
            }
            _written0[i] = p0;
            _written1[i] = p1;
            _writtenColor[i] = l.startColor;
        }
    }
}
