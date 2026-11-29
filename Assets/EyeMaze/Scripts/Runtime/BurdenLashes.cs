using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 위 속눈썹을 부담감 게이지 칸으로 쓴다. 부담감이 차는 만큼 바깥쪽 속눈썹부터 가운데로 차례로 물들고, 높으면 떨린다.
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
            int ranks = (count + 1) / 2;
            float tremble = _shown <= _trembleFrom ? 0f : Mathf.Clamp01((_shown - _trembleFrom) / Mathf.Max(0.0001f, 1f - _trembleFrom));

            int order = 0;
            for (int i = 0; i < lashes.Length; i++)
            {
                LineRenderer l = lashes[i];
                if (l == null || !l.enabled || l.positionCount < 2) continue;
                TakeBase(i, l);
                // 바깥쪽 속눈썹이 낮은 단계라 먼저 찬다.
                int rank = Mathf.Min(order, count - 1 - order);
                order++;
                float fill = Mathf.Clamp01(_shown * ranks - rank);
                Color c = Color.Lerp(_baseColor[i], new Color(_fullColor.r, _fullColor.g, _fullColor.b, _baseColor[i].a), fill);
                Vector3 tip = _base1[i];
                if (tremble > 0f)
                {
                    float t = Time.time * _trembleSpeed;
                    tip += new Vector3(Mathf.Sin(t + i * 1.7f), Mathf.Cos(t * 1.3f + i * 2.3f), 0f) * (_trembleAmount * tremble);
                }
                Write(i, l, _base0[i], tip, c);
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
            Vector3 p1 = l.GetPosition(1);
            Color c = l.startColor;
            if (_hasBase[i] && p0 == _written0[i] && p1 == _written1[i] && c == _writtenColor[i]) return;
            _hasBase[i] = true;
            _base0[i] = p0;
            _base1[i] = p1;
            _baseColor[i] = c;
        }

        /// <summary>
        /// 속눈썹에 점과 색을 쓰고, 다시 그렸는지 알아보도록 쓴 값을 기록한다.
        /// i, l, 두 점, 색을 사용하며, 속눈썹의 점과 색, 기록 배열을 바꾼다.
        /// </summary>
        private void Write(int i, LineRenderer l, Vector3 p0, Vector3 p1, Color c)
        {
            l.SetPosition(0, p0);
            l.SetPosition(1, p1);
            Shapes.SetColor(l, c);
            _written0[i] = p0;
            _written1[i] = p1;
            _writtenColor[i] = c;
        }
    }
}
