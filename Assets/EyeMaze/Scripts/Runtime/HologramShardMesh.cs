using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 홀로그램 창 안의 그림이나 글 하나를 조각 연출 동안 조각 격자 선으로 잘라, 정점마다 조각 자리를 싣는다.
    /// 연출 중에는 기본 UI 재질을 조각 셰이더 재질로 바꾸고, 연출이 끝나면 원래 메시와 재질로 돌아간다.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class HologramShardMesh : BaseMeshEffect, IMaterialModifier
    {
        // 그림 하나의 메시가 넘으면 안 되는 정점 수. 넘을 것 같으면 자르지 않고 그대로 둔다.
        private const int MAX_VERTICES = 64000;
        // 조각 자리가 실린 정점 표시. 정점에 값이 없을 때 그래픽 장치가 넣는 기본값 0, 1과 겹치지 않게 2를 쓴다.
        private const float SHARD_MARK = 2f;

        private static readonly List<UIVertex> _stream = new List<UIVertex>();
        private static readonly List<UIVertex> _polygon = new List<UIVertex>();
        private static readonly List<Vector2> _polygonGrid = new List<Vector2>();
        private static readonly List<UIVertex> _clipped = new List<UIVertex>();
        private static readonly List<Vector2> _clippedGrid = new List<Vector2>();
        private static readonly List<UIVertex> _scratch = new List<UIVertex>();
        private static readonly List<Vector2> _scratchGrid = new List<Vector2>();

        [Header("상태")]
        private HologramShards _owner;
        private int _window;
        private bool _warned;

        /// <summary>
        /// 이 그림이 어느 연출 조절 부품의 어느 창에 속하는지 정한다.
        /// owner와 window(창 번호)를 사용하며, _owner와 _window를 바꾼다.
        /// </summary>
        public void Bind(HologramShards owner, int window)
        {
            _owner = owner;
            _window = window;
        }

        /// <summary>
        /// 메시와 재질을 다시 만들게 한다. 연출이 시작하거나 끝날 때 부른다.
        /// 입력값은 없으며, 그림의 메시와 재질을 다시 그릴 대상으로 표시한다.
        /// </summary>
        public void Refresh()
        {
            graphic.SetVerticesDirty();
            graphic.SetMaterialDirty();
        }

        /// <summary>
        /// 연출 중이면 그림의 메시를 조각 격자 선으로 자르고 정점마다 조각 자리(열, 줄, 창 번호, 1)를 넣는다.
        /// vh(그림의 메시)와 연출 조절 부품의 격자 값을 사용하며, vh의 정점과 세모를 바꾼다.
        /// </summary>
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || _owner == null || !_owner.IsSplitting(_window)) return;

            vh.GetUIVertexStream(_stream);
            vh.Clear();
            Matrix4x4 toGrid = _owner.GridMatrix(_window) * transform.localToWorldMatrix;
            Vector2 origin = _owner.GridOrigin(_window);
            Vector2 cell = _owner.CellSize(_window);
            int i = 0;
            while (i + 2 < _stream.Count)
            {
                _polygon.Clear();
                // UI 메시는 네모 하나를 세모 둘(0,1,2와 2,3,0)로 그린다. 네모로 묶어 자르면 정점 수가 절반이 된다.
                bool quad = i + 5 < _stream.Count
                            && _stream[i + 3].position == _stream[i + 2].position
                            && _stream[i + 5].position == _stream[i].position;
                _polygon.Add(_stream[i]);
                _polygon.Add(_stream[i + 1]);
                _polygon.Add(_stream[i + 2]);
                if (quad) _polygon.Add(_stream[i + 4]);
                i += quad ? 6 : 3;
                if (!SplitPolygon(vh, toGrid, origin, cell))
                {
                    // 조각이 너무 많으면 이 그림은 자르지 않고 원래 메시로 둔다.
                    if (!_warned) Debug.LogWarning($"[HologramShardMesh] {name}: 조각이 너무 많아 이 그림은 조각 연출 없이 보인다.", this);
                    _warned = true;
                    vh.Clear();
                    vh.AddUIVertexTriangleStream(_stream);
                    return;
                }
            }
        }

        /// <summary>
        /// 연출 중이면 기본 UI 재질을 조각 셰이더 재질로 바꾼다. 홀로그램 전용 셰이더는 조각 계산이 들어 있어 그대로 쓴다.
        /// baseMaterial(앞에서 정한 재질)을 사용하며, 이 그림이 쓸 재질을 반환한다.
        /// </summary>
        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (_owner == null || !_owner.IsSplitting(_window)) return baseMaterial;
            return _owner.ShardMaterial(baseMaterial);
        }

        /// <summary>
        /// _polygon(세모나 네모)을 겹치는 조각 칸마다 잘라 vh에 더한다.
        /// vh, toGrid(그림 자리를 창 자리로 바꾸는 행렬), origin(격자 왼쪽 아래), cell(조각 크기)을 사용하며, 정점 수가 넘치면 false를 반환한다.
        /// </summary>
        private bool SplitPolygon(VertexHelper vh, Matrix4x4 toGrid, Vector2 origin, Vector2 cell)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            _polygonGrid.Clear();
            foreach (UIVertex v in _polygon)
            {
                Vector2 p = toGrid.MultiplyPoint3x4(v.position);
                Vector2 g = new Vector2((p.x - origin.x) / cell.x, (p.y - origin.y) / cell.y);
                _polygonGrid.Add(g);
                min = Vector2.Min(min, g);
                max = Vector2.Max(max, g);
            }
            int c0 = Mathf.FloorToInt(min.x);
            int c1 = Mathf.Max(c0, Mathf.CeilToInt(max.x) - 1);
            int r0 = Mathf.FloorToInt(min.y);
            int r1 = Mathf.Max(r0, Mathf.CeilToInt(max.y) - 1);

            for (int c = c0; c <= c1; c++)
            {
                for (int r = r0; r <= r1; r++)
                {
                    _clipped.Clear();
                    _clippedGrid.Clear();
                    _clipped.AddRange(_polygon);
                    _clippedGrid.AddRange(_polygonGrid);
                    ClipAgainst(0, c, true);
                    ClipAgainst(0, c + 1, false);
                    ClipAgainst(1, r, true);
                    ClipAgainst(1, r + 1, false);
                    if (_clipped.Count < 3) continue;
                    if (vh.currentVertCount + _clipped.Count > MAX_VERTICES) return false;

                    int first = vh.currentVertCount;
                    Vector4 shard = new Vector4(c, r, _window, SHARD_MARK);
                    foreach (UIVertex v in _clipped)
                    {
                        UIVertex shardVertex = v;
                        shardVertex.uv1 = shard;
                        vh.AddVert(shardVertex);
                    }
                    for (int k = 1; k + 1 < _clipped.Count; k++) vh.AddTriangle(first, first + k, first + k + 1);
                }
            }
            return true;
        }

        /// <summary>
        /// _clipped 다각형을 격자 선 하나로 잘라 한쪽만 남긴다.
        /// axis(0 가로 자리, 1 세로 자리), line(격자 선 자리), keepGreater(선보다 큰 쪽을 남기는지)를 사용하며, _clipped와 _clippedGrid를 바꾼다.
        /// </summary>
        private static void ClipAgainst(int axis, float line, bool keepGreater)
        {
            int count = _clipped.Count;
            if (count == 0) return;
            _scratch.Clear();
            _scratchGrid.Clear();
            for (int k = 0; k < count; k++)
            {
                UIVertex a = _clipped[k];
                UIVertex b = _clipped[(k + 1) % count];
                Vector2 ga = _clippedGrid[k];
                Vector2 gb = _clippedGrid[(k + 1) % count];
                float da = keepGreater ? ga[axis] - line : line - ga[axis];
                float db = keepGreater ? gb[axis] - line : line - gb[axis];
                if (da >= 0f)
                {
                    _scratch.Add(a);
                    _scratchGrid.Add(ga);
                }
                if ((da >= 0f) != (db >= 0f))
                {
                    float t = da / (da - db);
                    _scratch.Add(Lerp(a, b, t));
                    _scratchGrid.Add(Vector2.Lerp(ga, gb, t));
                }
            }
            _clipped.Clear();
            _clippedGrid.Clear();
            _clipped.AddRange(_scratch);
            _clippedGrid.AddRange(_scratchGrid);
        }

        /// <summary>
        /// 두 정점 사이의 정점을 만든다.
        /// a, b, t(0이면 a, 1이면 b)를 사용하며, 자리, 색, 글자 그림 자리를 섞은 정점을 반환한다.
        /// </summary>
        private static UIVertex Lerp(UIVertex a, UIVertex b, float t)
        {
            UIVertex v = a;
            v.position = Vector3.Lerp(a.position, b.position, t);
            v.normal = Vector3.Lerp(a.normal, b.normal, t);
            v.tangent = Vector4.Lerp(a.tangent, b.tangent, t);
            v.color = Color32.Lerp(a.color, b.color, t);
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, t);
            v.uv1 = Vector4.Lerp(a.uv1, b.uv1, t);
            v.uv2 = Vector4.Lerp(a.uv2, b.uv2, t);
            v.uv3 = Vector4.Lerp(a.uv3, b.uv3, t);
            return v;
        }
    }
}
