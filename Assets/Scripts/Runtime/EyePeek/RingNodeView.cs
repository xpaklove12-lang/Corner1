using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 노드 하나의 그림. 노드 프리팹의 뿌리에 붙어 속 채움, 테두리, 끊긴 테두리, 방향 꺾쇠 스프라이트를 묶는다.
    /// 링 미로는 칸마다 이 프리팹을 놓고 Setup으로 날아갈 방향과 사라지는 노드인지만 정한다. 모양과 색은 프리팹의 스프라이트에서 고친다.
    /// 진하기와 커지는 정도는 링 미로가 알려 주는 대로 그림 묶음에 적용한다.
    /// </summary>
    public class RingNodeView : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("노드 그림을 모두 담는 묶음. 크기 변화는 이 묶음에 준다")]
        [SerializeField] private Transform _body;
        [Tooltip("노드 속을 옅게 채우는 그림")]
        [SerializeField] private SpriteRenderer _fill;
        [Tooltip("노드 뒤에 까는 어두운 그림자")]
        [SerializeField] private SpriteRenderer _shadow;
        [Tooltip("보통 노드의 이어진 테두리")]
        [SerializeField] private SpriteRenderer _outline;
        [Tooltip("사라지는 노드의 끊긴 테두리")]
        [SerializeField] private SpriteRenderer _dashed;
        [Tooltip("날아갈 방향을 가리키는 꺾쇠를 담는 오브젝트. 꺾쇠 스프라이트는 이 오브젝트의 +X를 가리키게 두고, Setup이 이 오브젝트를 돌린다")]
        [SerializeField] private Transform _pointer;
        [Tooltip("영혼이 이 노드에 서 있을 때 노드 속을 가운데에서 가장자리로 차오르는 빛. 크기 1이 속 채움 크기다")]
        [SerializeField] private SpriteRenderer _restMark;

        [Header("서 있음 테두리 빛")]
        [Tooltip("노드에 서 있을 때 테두리를 따라 도는 빛의 머리 쪽 색. 꼬리로 갈수록 투명해진다")]
        [SerializeField] private Color _runColor = new Color(0.85f, 1f, 0.85f, 1f);
        [Tooltip("테두리를 따라 도는 빛의 두께")]
        [SerializeField, Min(0.005f)] private float _runWidth = 0.06f;
        [Tooltip("테두리를 따라 도는 빛의 길이 (테두리 한 바퀴에 대한 비율)")]
        [SerializeField, Range(0.05f, 0.9f)] private float _runLength = 0.4f;
        [Tooltip("테두리를 따라 함께 도는 빛 줄기 수. 둘레를 같은 간격으로 나눠 서로 반대편에서 돈다")]
        [SerializeField, Range(1, 4)] private int _runCount = 2;
        [Tooltip("테두리를 따라 도는 빛이 한 바퀴 도는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _runSeconds = 1.6f;
        [Tooltip("테두리를 따라 도는 빛의 Sorting Order. 노드 테두리 위에 둔다")]
        [SerializeField] private int _runSortingOrder = 11;
        [Tooltip("원 노드에서 빛이 도는 원의 반지름. 원 테두리 그림의 선 가운데에 맞춘다. 칸 모양 판 노드는 판 테두리를 따라 돌아 이 값을 쓰지 않는다")]
        [SerializeField, Min(0.01f)] private float _runCircleRadius = 0.17f;

        private SpriteRenderer[] _sprites;
        private Color[] _baseColors;
        private float _alpha = 1f;
        private float _grow = 1f;
        private Color _selectionTint = Color.white;
        private Color _restBaseColor;
        // 칸 모양 판의 테두리 점과 점마다의 누적 거리, 테두리를 따라 도는 빛. 칸 모양 판이 아니면 비어 있다.
        private List<Vector3> _runOutline;
        private float[] _runAlong;
        private readonly List<LineRenderer> _runs = new List<LineRenderer>();
        private readonly List<Vector3> _runPoints = new List<Vector3>();
        // 테두리 빛 색과 지금 칠해 둔 진하기. 진하기가 바뀔 때만 다시 칠한다.
        private readonly Gradient _runGradient = new Gradient();
        private float _runAlpha = -1f;
        private bool _restCaptured;
        // 칸 모양 판으로 그릴 때 이 노드가 만들어 가진 그림. 노드가 없어질 때 함께 지운다.
        private readonly List<Object> _ownedArt = new List<Object>();

        /// <summary>노드 그림을 모두 담는 묶음. 노드에 덧붙이는 그림도 이 아래에 두면 함께 옅어지고 커진다.</summary>
        public Transform Body => _body;
        /// <summary>보통 노드 테두리를 담는 오브젝트. 칸 모양 판의 테두리 조각은 이 아래에 둔다.</summary>
        public Transform OutlineRoot => _outline.transform;
        /// <summary>끊긴 테두리를 담는 오브젝트. 칸 모양 판의 끊긴 테두리 조각은 이 아래에 둔다.</summary>
        public Transform DashedRoot => _dashed.transform;
        /// <summary>방향 꺾쇠를 담는 오브젝트</summary>
        public Transform Pointer => _pointer;
        /// <summary>테두리 색</summary>
        public Color OutlineColor => _outline.color;

        void OnDestroy()
        {
            foreach (Object art in _ownedArt)
            {
                if (art != null) DestroyImmediate(art);
            }
            _ownedArt.Clear();
        }

        /// <summary>
        /// 노드를 칸 모양 판으로 그리게 그림을 바꾼다. 속, 그림자, 서 있음 표시를 받은 스프라이트로 바꾸고, 프리팹의 테두리 스프라이트는 비워 테두리 조각을 대신 쓰게 한다.
        /// 받은 스프라이트와 그 텍스처는 이 노드가 가지고 있다가 노드가 없어질 때 지운다. fill, shadow, rest 스프라이트를 사용하며, 그림과 _ownedArt를 바꾼다.
        /// </summary>
        public void UseTile(Sprite fill, Sprite shadow, Sprite rest)
        {
            _fill.sprite = fill;
            _shadow.sprite = shadow;
            _shadow.transform.localScale = Vector3.one;
            _restMark.sprite = rest;
            _outline.sprite = null;
            _dashed.sprite = null;
            foreach (Sprite sprite in new[] { fill, shadow, rest })
            {
                if (sprite == null || _ownedArt.Contains(sprite)) continue;
                _ownedArt.Add(sprite);
                _ownedArt.Add(sprite.texture);
            }
        }

        /// <summary>
        /// 날아갈 방향과 사라지는 노드인지에 맞춰 그림을 고른다. 사라지는 노드는 끊긴 테두리를, 보통 노드는 이어진 테두리를 보이고 꺾쇠를 방향으로 돌린다.
        /// 부모 기준 방향 direction과 oneShot을 사용하며, 테두리와 끊긴 테두리가 보이는지, _pointer의 회전을 바꾼다.
        /// </summary>
        public void Setup(Vector3 direction, bool oneShot)
        {
            _outline.gameObject.SetActive(!oneShot);
            _dashed.gameObject.SetActive(oneShot);
            _pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 노드 그림의 진하기와 커지는 정도를 정한다. 진하기는 스프라이트마다 프리팹의 원래 알파에 곱한다.
        /// alpha(0~1)와 grow(크기 배율)를 사용하며, _alpha, _grow와 스프라이트 색, _body 크기를 바꾼다.
        /// </summary>
        public void SetLook(float alpha, float grow)
        {
            _alpha = alpha;
            _grow = grow;
            Apply();
        }

        /// <summary>
        /// 영혼이 이 노드에 서 있음을 보이는 표시의 진하기와 크기를 정한다. 진하기가 0이면 숨긴다. 테두리 빛을 준비한 노드면 속을 채우지 않고 테두리를 따라 빛이 돈다.
        /// 물결 진하기 alpha(0~1), 크기 배율 scale, 테두리 빛 진하기 steady(0~1)를 사용하며, _restMark의 색, 크기, 보이는지나 테두리 빛을 바꾼다.
        /// </summary>
        public void SetRest(float alpha, float scale, float steady)
        {
            if (!_restCaptured)
            {
                _restBaseColor = _restMark.color;
                _restCaptured = true;
            }
            if (_runs.Count > 0)
            {
                _restMark.enabled = false;
                PlaceRun(steady);
                return;
            }
            _restMark.enabled = alpha > 0.001f;
            if (!_restMark.enabled) return;
            Color color = _restBaseColor;
            color.a *= alpha;
            _restMark.color = color;
            _restMark.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 원 노드의 테두리를 따라 도는 빛을 준비한다. 반지름 _runCircleRadius인 원을 테두리로 삼는다.
        /// 선 재질 material과 _runCircleRadius를 사용하며, UseOutlineRun으로 테두리 빛을 만든다.
        /// </summary>
        public void UseCircleRun(Material material)
        {
            const int CIRCLE_POINTS = 48;
            var circle = new List<Vector3>(CIRCLE_POINTS);
            for (int i = 0; i < CIRCLE_POINTS; i++) circle.Add(Shapes.Polar(_runCircleRadius, 360f * i / CIRCLE_POINTS));
            UseOutlineRun(circle, material);
        }

        /// <summary>
        /// 칸 모양 판이나 원의 테두리를 따라 도는 빛을 준비한다. 빛은 판 테두리 위에 그리는 선이고, 꼬리로 갈수록 가늘고 투명해진다.
        /// 판 가운데 기준 닫힌 테두리 점 outline과 선 재질 material, 테두리 빛 설정을 사용하며, _runOutline, _runAlong과 _runCount개의 빛 줄기 _runs를 만든다.
        /// </summary>
        public void UseOutlineRun(List<Vector3> outline, Material material)
        {
            _runOutline = new List<Vector3>(outline);
            _runAlong = new float[outline.Count + 1];
            for (int i = 0; i < outline.Count; i++) _runAlong[i + 1] = _runAlong[i] + Vector3.Distance(outline[i], outline[(i + 1) % outline.Count]);

            for (int k = 0; k < _runCount; k++)
            {
                GameObject go = new GameObject($"테두리 도는 빛 {k}");
                go.transform.SetParent(_body, false);
                if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
                LineRenderer run = Shapes.Ensure(go, material, 4);
                run.sortingOrder = _runSortingOrder;
                run.widthMultiplier = _runWidth;
                run.widthCurve = AnimationCurve.Linear(0f, 0.4f, 1f, 1f);
                run.enabled = false;
                _runs.Add(run);
            }
            _runAlpha = -1f;
        }

        /// <summary>
        /// 테두리를 따라 도는 빛 줄기들을 지금 시간에 맞는 자리에 그린다. 머리는 _runSeconds마다 한 바퀴 돌고, 줄기들은 둘레를 같은 간격으로 나눠 반대편에서 함께 돈다. 꼬리는 테두리 한 바퀴의 _runLength만큼 뒤에 있다.
        /// 진하기 alpha(0~1), _runOutline, _runAlong, 테두리 빛 설정을 사용하며, _runs의 점, 진하기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceRun(float alpha)
        {
            bool shown = alpha > 0.001f;
            foreach (LineRenderer run in _runs) run.enabled = shown;
            if (!shown) return;
            if (alpha != _runAlpha) PaintRun(alpha);
            float total = _runAlong[_runAlong.Length - 1];
            float lead = Mathf.Repeat(Time.time / _runSeconds, 1f) * total;
            for (int k = 0; k < _runs.Count; k++)
            {
                float head = lead + total * k / _runs.Count;
                PlaceRunLine(_runs[k], head, head - _runLength * total, total);
            }
        }

        /// <summary>
        /// 빛 줄기 하나를 꼬리에서 머리까지 테두리를 따라 잇는다. 한 바퀴 시작점을 지나면 앞 바퀴 거리로 잇는다.
        /// 선 run, 머리 거리 head, 꼬리 거리 tail, 둘레 total, _runOutline, _runAlong을 사용하며, run의 점과 _runPoints를 바꾼다.
        /// </summary>
        private void PlaceRunLine(LineRenderer run, float head, float tail, float total)
        {
            _runPoints.Clear();
            _runPoints.Add(RunPointAt(tail));
            for (int lap = -1; lap <= 1; lap++)
            {
                for (int i = 1; i < _runAlong.Length; i++)
                {
                    float d = _runAlong[i] + lap * total;
                    if (d > tail && d < head) _runPoints.Add(_runOutline[i % _runOutline.Count]);
                }
            }
            _runPoints.Add(RunPointAt(head));
            Shapes.SetPoints(run, _runPoints.ToArray(), false);
        }

        /// <summary>
        /// 테두리를 따라 도는 빛 줄기들을 진하기에 맞춰 칠한다. 꼬리는 투명하고 머리로 갈수록 _runColor가 된다.
        /// alpha(0~1)와 _runColor를 사용하며, _runs의 색과 _runAlpha를 바꾼다.
        /// </summary>
        private void PaintRun(float alpha)
        {
            _runGradient.SetKeys(
                new[] { new GradientColorKey(_runColor, 0f), new GradientColorKey(_runColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(_runColor.a * alpha, 1f) });
            foreach (LineRenderer run in _runs) run.colorGradient = _runGradient;
            _runAlpha = alpha;
        }

        /// <summary>
        /// 테두리를 따라 처음부터 distance만큼 간 점을 구한다. 음수나 한 바퀴를 넘는 거리는 한 바퀴 안으로 되돌린다.
        /// distance, _runOutline, _runAlong을 사용하며, 판 가운데 기준 점을 반환한다.
        /// </summary>
        private Vector3 RunPointAt(float distance)
        {
            float total = _runAlong[_runAlong.Length - 1];
            distance = Mathf.Repeat(distance, total);
            for (int i = 1; i < _runAlong.Length; i++)
            {
                if (_runAlong[i] < distance) continue;
                float length = _runAlong[i] - _runAlong[i - 1];
                float t = length > 0f ? (distance - _runAlong[i - 1]) / length : 0f;
                return Vector3.Lerp(_runOutline[i - 1], _runOutline[i % _runOutline.Count], t);
            }
            return _runOutline[0];
        }

        /// <summary>
        /// tint의 RGB로 회전 노드의 선택 색을 갱신하고 기존 진하기를 유지한다.
        /// </summary>
        public void SetSelectionTint(Color tint)
        {
            tint.a = 1f;
            _selectionTint = tint;
            Apply();
        }

        /// <summary>
        /// 지금 진하기와 커지는 정도를 그림에 적용한다. 처음 부를 때 스프라이트들의 원래 색을 기억한다.
        /// _alpha와 _grow를 사용하며, 스프라이트 색과 _body 크기를 바꾼다.
        /// </summary>
        private void Apply()
        {
            if (_sprites == null)
            {
                // 서 있음 표시는 SetRest가 따로 다루므로 뺀다.
                _sprites = System.Array.FindAll(GetComponentsInChildren<SpriteRenderer>(true), sprite => sprite != _restMark);
                _baseColors = new Color[_sprites.Length];
                for (int i = 0; i < _sprites.Length; i++) _baseColors[i] = _sprites[i].color;
            }
            for (int i = 0; i < _sprites.Length; i++)
            {
                Color color = _baseColors[i] * _selectionTint;
                color.a *= _alpha;
                _sprites[i].color = color;
            }
            _body.localScale = Vector3.one * _grow;
        }
    }
}
