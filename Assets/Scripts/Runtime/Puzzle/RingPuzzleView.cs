using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 층 맞추기 퍼즐을 그린다. 뒤 원, 층 경계, 그림 선, 고른 층 표시를 씬에 저장하지 않는 숨은 LineRenderer로 만들고 매 프레임 그린다.
    /// 그릴 값은 퍼즐 컴포넌트가 Style로 넘긴다.
    /// </summary>
    public class RingPuzzleView
    {
        private const int CIRCLE_SEGMENTS = 96;

        private static readonly AnimationCurve CONSTANT_WIDTH = AnimationCurve.Constant(0f, 1f, 1f);

        /// <summary>한 프레임을 그릴 때 쓰는 값</summary>
        public struct Style
        {
            public float Radius;
            public float[] LayerEdges;
            public List<RingPuzzle.Segment> Segments;
            /// <summary>층마다 지금 화면 각도(도)</summary>
            public float[] LayerDegs;
            public int LayerCount;
            public Color Backdrop;
            public Color WhiteColor;
            public Color BlackColor;
            public Color EdgeColor;
            public Color SelectColor;
            public Color SolvedColor;
            public float WhiteWidth;
            public float BlackDegrees;
            public float EdgeWidth;
            public float SelectWidth;
            public float UnselectedAlpha;
            public int SortingOrder;
            /// <summary>전체 투명도 배율</summary>
            public float Alpha;
            /// <summary>다 맞췄을 때 빛나는 정도 (0~1)</summary>
            public float Glow;
            /// <summary>푸는 중이라 고른 층을 표시하는지</summary>
            public bool Playing;
            public int Selected;
        }

        private readonly Transform _owner;
        private readonly List<LineRenderer> _edgeLines = new List<LineRenderer>();
        private readonly List<LineRenderer> _segmentLines = new List<LineRenderer>();
        private readonly List<float> _segmentCurveRatio = new List<float>();
        private LineRenderer _backdrop;
        private LineRenderer _selectOuter;
        private LineRenderer _selectInner;
        // 선들을 담는 숨은 자식. 확대 정도에 맞춰 파편 자리의 작은 퍼즐에서 눈 가운데의 원래 크기로 옮긴다.
        private Transform _view;
        private float _viewScale = 1f;

        /// <summary>
        /// 퍼즐 오브젝트를 받아 만든다. 선 오브젝트는 그 아래에 만든다.
        /// owner(퍼즐 Transform)를 사용하며, 선을 붙일 곳을 정한다.
        /// </summary>
        public RingPuzzleView(Transform owner) => _owner = owner;

        /// <summary>
        /// 그림에 필요한 LineRenderer 수를 맞춘다. 선 오브젝트는 씬에 저장하지 않는 숨은 자식이다.
        /// mat(선 재질), edges(층 경계 수), segments(선 수)를 사용하며, 선 목록을 바꾼다.
        /// </summary>
        public void Ensure(Material mat, int edges, int segments)
        {
            if (_view == null)
            {
                var view = new GameObject("보기") { hideFlags = HideFlags.HideAndDontSave };
                view.transform.SetParent(_owner, false);
                _view = view.transform;
            }
            if (_backdrop == null) _backdrop = CreateLine("뒤 원", mat, 16);
            if (_selectOuter == null) _selectOuter = CreateLine("고른 층 바깥", mat, 0);
            if (_selectInner == null) _selectInner = CreateLine("고른 층 안쪽", mat, 0);
            while (_edgeLines.Count < edges) _edgeLines.Add(CreateLine("층 경계", mat, 0));
            while (_edgeLines.Count > edges) RemoveLast(_edgeLines);
            while (_segmentLines.Count < segments)
            {
                _segmentLines.Add(CreateLine("선", mat, 0));
                _segmentCurveRatio.Add(1f);
            }
            while (_segmentLines.Count > segments)
            {
                RemoveLast(_segmentLines);
                _segmentCurveRatio.RemoveAt(_segmentCurveRatio.Count - 1);
            }
        }

        /// <summary>
        /// 선들을 담은 자식을 놓는다.
        /// local(퍼즐 기준 위치)과 scale(크기)을 사용하며, 보기 자식의 위치와 크기를 바꾼다.
        /// </summary>
        public void Place(Vector3 local, float scale)
        {
            _viewScale = scale;
            _view.localPosition = local;
            _view.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// 뒤 원, 층 경계, 선, 고른 층 표시를 그린다.
        /// s(그릴 값)를 사용하며, 선들의 점, 두께, 색, 표시 상태를 바꾼다.
        /// </summary>
        public void Draw(in Style s)
        {
            Shapes.SetBlob(_backdrop, s.Radius * 2f * _viewScale);
            Shapes.SetColor(_backdrop, Faded(s.Backdrop, s.Alpha));
            _backdrop.sortingOrder = s.SortingOrder;
            _backdrop.enabled = true;

            Color edge = Color.Lerp(s.EdgeColor, s.SolvedColor, s.Glow);
            for (int i = 0; i < _edgeLines.Count; i++)
            {
                LineRenderer lr = _edgeLines[i];
                Shapes.SetCircle(lr, s.LayerEdges[i] * s.Radius, CIRCLE_SEGMENTS);
                lr.widthMultiplier = s.EdgeWidth * _viewScale;
                Shapes.SetColor(lr, Faded(edge, s.Alpha));
                lr.sortingOrder = s.SortingOrder + 1;
                // 반지름 0인 중심 경계는 점으로 찍히지 않게 끈다.
                lr.enabled = s.LayerEdges[i] > 0f;
            }

            for (int i = 0; i < s.Segments.Count; i++) DrawSegment(i, s);

            _selectOuter.enabled = s.Playing;
            _selectInner.enabled = s.Playing;
            if (!s.Playing) return;
            DrawSelectRing(_selectOuter, s.LayerEdges[s.Selected], s);
            DrawSelectRing(_selectInner, s.LayerEdges[s.Selected + 1], s);
            _selectInner.enabled = s.LayerEdges[s.Selected + 1] > 0f;
        }

        /// <summary>
        /// 선 하나를 그 층의 지금 각도로 그린다. 검은 방사선은 바깥으로 갈수록 넓어지는 건반 모양이다.
        /// index(선 번호)와 s(그릴 값)를 사용하며, 그 선의 LineRenderer를 바꾼다.
        /// </summary>
        private void DrawSegment(int index, in Style s)
        {
            RingPuzzle.Segment seg = s.Segments[index];
            LineRenderer lr = _segmentLines[index];
            bool black = seg.Tone == RingPuzzle.LineTone.Black;
            float deg = seg.Layer >= 0 && seg.Layer < s.LayerDegs.Length ? s.LayerDegs[seg.Layer] : 0f;
            float ratio = 1f;
            if (seg.Kind == RingPuzzle.LineKind.Radial)
            {
                float a = seg.Angle + deg;
                float outer = Mathf.Max(seg.RadiusFrom, seg.RadiusTo) * s.Radius;
                float inner = Mathf.Min(seg.RadiusFrom, seg.RadiusTo) * s.Radius;
                Shapes.SetPoints(lr, new[] { Shapes.Polar(outer, a), Shapes.Polar(inner, a) }, false);
                if (black && outer > 0f)
                {
                    // 바깥 끝의 호 길이를 두께로 쓰고, 안쪽으로 갈수록 반지름에 비례해 좁힌다.
                    lr.widthMultiplier = outer * s.BlackDegrees * Mathf.Deg2Rad * _viewScale;
                    ratio = inner / outer;
                }
                else lr.widthMultiplier = s.WhiteWidth * _viewScale;
            }
            else if (seg.Kind == RingPuzzle.LineKind.Line)
            {
                Shapes.SetPoints(lr, new[] { Shapes.Polar(seg.RadiusFrom * s.Radius, seg.Angle + deg), Shapes.Polar(seg.RadiusTo * s.Radius, seg.AngleEnd + deg) }, false);
                lr.widthMultiplier = s.WhiteWidth * _viewScale;
            }
            else
            {
                float span = Mathf.Abs(seg.AngleEnd - seg.Angle);
                Shapes.SetArc(lr, seg.RadiusFrom * s.Radius, seg.Angle + deg, seg.AngleEnd + deg, Mathf.Max(4, Mathf.CeilToInt(span / 4f)));
                lr.widthMultiplier = s.WhiteWidth * _viewScale;
            }
            if (!Mathf.Approximately(_segmentCurveRatio[index], ratio))
            {
                _segmentCurveRatio[index] = ratio;
                lr.widthCurve = Mathf.Approximately(ratio, 1f) ? CONSTANT_WIDTH : AnimationCurve.Linear(0f, 1f, 1f, ratio);
            }
            Color c = black ? s.BlackColor : Color.Lerp(s.WhiteColor, s.SolvedColor, s.Glow);
            float a2 = s.Alpha * (s.Playing && seg.Layer != s.Selected ? s.UnselectedAlpha : 1f);
            Shapes.SetColor(lr, Faded(c, a2));
            // 검은 건반은 흰 경계선 위에 놓인다.
            lr.sortingOrder = s.SortingOrder + (black ? 3 : 2);
            lr.enabled = seg.Layer >= 0 && seg.Layer < s.LayerCount;
        }

        /// <summary>
        /// 고른 층의 경계 원 하나를 그린다.
        /// lr, edge(반지름 비율), s(그릴 값)를 사용하며, lr의 점, 두께, 색을 바꾼다.
        /// </summary>
        private void DrawSelectRing(LineRenderer lr, float edge, in Style s)
        {
            Shapes.SetCircle(lr, edge * s.Radius, CIRCLE_SEGMENTS);
            lr.widthMultiplier = s.SelectWidth * _viewScale;
            Shapes.SetColor(lr, Faded(s.SelectColor, s.Alpha));
            lr.sortingOrder = s.SortingOrder + 4;
        }

        /// <summary>
        /// 색의 투명도에 배율을 곱한다.
        /// c와 alpha를 사용하며, 곱한 색을 반환한다.
        /// </summary>
        private static Color Faded(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        /// <summary>
        /// 저장하지 않는 숨은 자식 오브젝트에 LineRenderer를 만든다. Play 중에는 눈동자 원 밖으로 넘치지 않게 자르고, 에디트 모드 미리보기에는 가림이 없다.
        /// name, mat, caps(둥근 끝 꼭짓점 수)를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine(string name, Material mat, int caps)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(_view, false);
            LineRenderer lr = Shapes.Ensure(go, mat, caps);
            lr.numCornerVertices = 0;
            lr.maskInteraction = Application.isPlaying ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            lr.enabled = false;
            return lr;
        }

        /// <summary>
        /// 목록의 마지막 선 오브젝트를 지운다.
        /// list를 사용하며, list와 자식 오브젝트를 바꾼다.
        /// </summary>
        private static void RemoveLast(List<LineRenderer> list)
        {
            LineRenderer lr = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            if (lr != null) DestroyObject(lr.gameObject);
        }

        /// <summary>
        /// 만들어 둔 선 오브젝트를 모두 지운다.
        /// 입력값은 없으며, 선 목록과 자식 오브젝트를 비운다.
        /// </summary>
        public void Destroy()
        {
            if (_backdrop != null) DestroyObject(_backdrop.gameObject);
            if (_selectOuter != null) DestroyObject(_selectOuter.gameObject);
            if (_selectInner != null) DestroyObject(_selectInner.gameObject);
            foreach (LineRenderer lr in _edgeLines) if (lr != null) DestroyObject(lr.gameObject);
            foreach (LineRenderer lr in _segmentLines) if (lr != null) DestroyObject(lr.gameObject);
            if (_view != null) DestroyObject(_view.gameObject);
            _view = null;
            _backdrop = null;
            _selectOuter = null;
            _selectInner = null;
            _edgeLines.Clear();
            _segmentLines.Clear();
            _segmentCurveRatio.Clear();
        }

        /// <summary>
        /// 저장하지 않는 선 오브젝트를 지운다. 에디트 모드에서는 바로 지운다.
        /// go를 사용하며, 반환값은 없다.
        /// </summary>
        private static void DestroyObject(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        /// <summary>
        /// 만들어 둔 선을 모두 켜거나 끈다.
        /// on을 사용하며, 선들의 enabled를 바꾼다.
        /// </summary>
        public void SetEnabled(bool on)
        {
            if (_backdrop != null) _backdrop.enabled = on;
            if (_selectOuter != null) _selectOuter.enabled = on;
            if (_selectInner != null) _selectInner.enabled = on;
            foreach (LineRenderer lr in _edgeLines) if (lr != null) lr.enabled = on;
            foreach (LineRenderer lr in _segmentLines) if (lr != null) lr.enabled = on;
        }
    }
}
