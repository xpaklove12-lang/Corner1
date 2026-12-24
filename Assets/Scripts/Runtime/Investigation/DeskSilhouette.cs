using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>책상 물체의 삼각형을 화면에 투영해 클릭과 강조에 함께 쓸 마스크를 보관한다.</summary>
    internal sealed class DeskSilhouette
    {
        private const int MAX_HEIGHT = 1080;
        private readonly List<Vector3> _vertices = new();
        private readonly List<int> _indices = new();
        private Matrix4x4[] _transforms;
        private Matrix4x4 _view;
        private Rect _viewport;
        private byte[] _pixels;
        private int _width;
        private int _height;
        private int _count;

        internal Texture2D Mask { get; private set; }
        internal Rect Bounds { get; private set; }

        /// <summary>카메라와 앞쪽 count개 부품의 배치가 달라졌을 때만 투영을 갱신하고 화면 내 점유 영역을 저장한다.</summary>
        internal void Project(Camera camera, MeshFilter[] parts, int count)
        {
            Matrix4x4 view = camera.projectionMatrix * camera.worldToCameraMatrix;
            bool changed = _view != view || _viewport != camera.pixelRect || _count != count;
            _transforms ??= new Matrix4x4[parts.Length];
            for (int i = 0; i < count; i++)
            {
                Matrix4x4 matrix = parts[i].transform.localToWorldMatrix;
                changed |= matrix != _transforms[i];
                _transforms[i] = matrix;
            }
            if (!changed) return;
            _view = view;
            _count = count;
            _viewport = camera.pixelRect;
            _height = Mathf.Clamp(camera.pixelHeight, 1, MAX_HEIGHT);
            _width = Mathf.Max(1, Mathf.RoundToInt(_height * camera.aspect));
            if (!Mask || Mask.width != _width || Mask.height != _height)
            {
                Release();
                Mask = new Texture2D(_width, _height, TextureFormat.Alpha8, false, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    name = "Desk silhouette"
                };
                _pixels = new byte[_width * _height];
            }
            else Array.Clear(_pixels, 0, _pixels.Length);

            Vector2 min = Vector2.one;
            Vector2 max = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Mesh mesh = parts[i].sharedMesh;
                Matrix4x4 matrix = view * _transforms[i];
                mesh.GetVertices(_vertices);
                for (int v = 0; v < _vertices.Count; v++)
                {
                    Vector3 p = _vertices[v];
                    Vector4 clip = matrix * new Vector4(p.x, p.y, p.z, 1f);
                    if (clip.w <= camera.nearClipPlane)
                    {
                        _vertices[v] = Vector3.back;
                        continue;
                    }
                    Vector2 uv = new Vector2(clip.x, clip.y) * (.5f / clip.w) + Vector2.one * .5f;
                    min = Vector2.Min(min, uv);
                    max = Vector2.Max(max, uv);
                    _vertices[v] = new Vector3(uv.x * _width, uv.y * _height, 1f);
                }
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    mesh.GetTriangles(_indices, sub);
                    for (int j = 0; j < _indices.Count; j += 3)
                        Fill(_vertices[_indices[j]], _vertices[_indices[j + 1]], _vertices[_indices[j + 2]]);
                }
            }
            Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            Mask.LoadRawTextureData(_pixels);
            Mask.Apply(false);
        }

        /// <summary>투영된 삼각형 a, b, c의 양쪽 변 사이에 들어오는 픽셀을 각 행에 채운다.</summary>
        private void Fill(Vector3 a, Vector3 b, Vector3 c)
        {
            if (a.z < 0 || b.z < 0 || c.z < 0) return;
            if (a.y > b.y) (a, b) = (b, a);
            if (a.y > c.y) (a, c) = (c, a);
            if (b.y > c.y) (b, c) = (c, b);
            int first = Mathf.Max(0, Mathf.CeilToInt(a.y - .5f));
            int end = Mathf.Min(_height, Mathf.CeilToInt(c.y - .5f));
            for (int y = first; y < end; y++)
            {
                float row = y + .5f;
                Vector3 start = row < b.y ? a : b;
                Vector3 finish = row < b.y ? b : c;
                float left = a.x + (c.x - a.x) * (row - a.y) / (c.y - a.y);
                float right = start.x + (finish.x - start.x) * (row - start.y) / (finish.y - start.y);
                if (left > right) (left, right) = (right, left);
                int x = Mathf.Max(0, Mathf.CeilToInt(left - .5f));
                int limit = Mathf.Min(_width, Mathf.CeilToInt(right - .5f));
                if (limit > x) Array.Fill(_pixels, byte.MaxValue, y * _width + x, limit - x);
            }
        }

        /// <summary>화면 좌표 point가 투영된 부품 안쪽의 픽셀인지 반환한다.</summary>
        internal bool Contains(Vector2 point)
        {
            if (!_viewport.Contains(point)) return false;
            Vector2 uv = Rect.PointToNormalized(_viewport, point);
            int x = Mathf.Min(_width - 1, (int)(uv.x * _width));
            int y = Mathf.Min(_height - 1, (int)(uv.y * _height));
            return _pixels[y * _width + x] != 0;
        }

        /// <summary>현재 투영에 쓰던 텍스처가 있으면 해제한다.</summary>
        internal void Release()
        {
            if (Mask) UnityEngine.Object.Destroy(Mask);
        }
    }
}
