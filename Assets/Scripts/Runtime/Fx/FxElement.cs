using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 연출 효과를 거는 씬 요소를 경로로 찾고, 요소의 화면 자리와 요소 안의 자리를 계산한다.
    /// 그림 요소(SpriteRenderer 등 Renderer)와 UI 요소(캔버스 안의 RectTransform)를 함께 다룬다. 연출 표는 씬 밖 애셋이라 요소를 경로 글로 기억한다.
    /// </summary>
    public static class FxElement
    {
        private const string CLONE_SUFFIX = "(Clone)";

        private static readonly Dictionary<string, Transform> CACHE = new Dictionary<string, Transform>();
        private static readonly List<GameObject> ROOTS = new List<GameObject>();
        private static readonly List<Renderer> RENDERERS = new List<Renderer>();
        private static readonly Vector3[] CORNERS = new Vector3[4];

        /// <summary>
        /// 화면의 한 점에 겹친 요소 하나와 그리는 순서. 위에 그려지는 것부터 늘어놓는 데 쓴다.
        /// </summary>
        public readonly struct Hit
        {
            public Transform Transform { get; }
            /// <summary>0 월드 그림과 월드 캔버스, 1 카메라 캔버스, 2 화면 위 캔버스. 클수록 위에 그려진다</summary>
            public int Group { get; }
            public int Layer { get; }
            public int Order { get; }
            public int Depth { get; }

            /// <summary>
            /// 겹친 요소와 그리는 순서 값을 묶는다.
            /// transform, group, layer, order, depth를 사용하며, 각 값을 정한다.
            /// </summary>
            public Hit(Transform transform, int group, int layer, int order, int depth)
            {
                Transform = transform;
                Group = group;
                Layer = layer;
                Order = order;
                Depth = depth;
            }
        }

        /// <summary>
        /// 경로로 요소를 찾는다. 불러온 씬들과 씬을 넘어 남는 오브젝트에서 찾고, 이름의 (Clone)은 무시한다. 같은 이름 형제가 있으면 켜진 것을 먼저 쓴다.
        /// path를 사용하며, 찾은 Transform을 반환한다. 없으면 null을 반환한다.
        /// </summary>
        public static Transform Find(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (CACHE.TryGetValue(path, out Transform cached) && cached != null) return cached;
            string[] parts = path.Split('/');
            Transform found = null;
            for (int i = 0; i < SceneManager.sceneCount && found == null; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) found = FindIn(scene, parts);
            }
            if (found == null && FxPlayer.HasInstance) found = FindIn(FxPlayer.Instance.gameObject.scene, parts);
            if (found != null) CACHE[path] = found;
            return found;
        }

        /// <summary>
        /// 요소의 경로를 만든다. 루트부터 이름을 '/'로 잇고 이름의 (Clone)은 뺀다.
        /// t를 사용하며, 경로 글을 반환한다.
        /// </summary>
        public static string PathOf(Transform t)
        {
            if (t == null) return "";
            string path = CleanName(t.name);
            for (Transform p = t.parent; p != null; p = p.parent) path = CleanName(p.name) + "/" + path;
            return path;
        }

        /// <summary>
        /// 요소가 캔버스 안의 UI인지 본다.
        /// t를 사용하며, UI면 true를 반환한다.
        /// </summary>
        public static bool IsUi(Transform t)
        {
            return t is RectTransform && t.GetComponentInParent<Canvas>() != null;
        }

        /// <summary>
        /// 요소가 화면에서 차지하는 사각형을 구한다. UI는 칸의 네 모서리로, 그림은 켜진 Renderer들의 범위로 잰다.
        /// t와 그 요소를 그리는 카메라를 사용하며, 화면 비율 사각형(왼쪽 아래 0, 오른쪽 위 1)을 넘기고 구했으면 true를 반환한다.
        /// </summary>
        public static bool TryGetViewportRect(Transform t, out Rect rect)
        {
            rect = default;
            if (t == null) return false;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            if (IsUi(t))
            {
                ((RectTransform)t).GetWorldCorners(CORNERS);
                foreach (Vector3 corner in CORNERS) Grow(UiToViewport(t, corner), ref min, ref max);
            }
            else
            {
                Camera cam = GameFx.WorldCamera();
                if (cam == null || !TryGetWorldBounds(t, out Bounds b)) return false;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    Grow(cam.WorldToViewportPoint(corner), ref min, ref max);
                }
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return rect.width > 0f && rect.height > 0f;
        }

        /// <summary>
        /// 요소 안의 자리를 월드 위치로 바꾼다. UI는 칸 안의 비율로, 그림은 그림 범위 안의 비율로 잡아 요소가 움직이거나 돌아도 같은 곳을 가리킨다.
        /// t와 point(요소의 왼쪽 아래 0, 오른쪽 위 1)를 사용하며, 월드 위치를 반환한다.
        /// </summary>
        public static Vector3 PointToWorld(Transform t, Vector2 point)
        {
            if (t is RectTransform rt && IsUi(t))
            {
                Rect r = rt.rect;
                return rt.TransformPoint(new Vector3(r.xMin + point.x * r.width, r.yMin + point.y * r.height, 0f));
            }
            Renderer own = t.GetComponent<Renderer>();
            if (own != null)
            {
                Bounds lb = own.localBounds;
                return t.TransformPoint(lb.min + Vector3.Scale(lb.size, new Vector3(point.x, point.y, 0.5f)));
            }
            if (TryGetWorldBounds(t, out Bounds b)) return b.min + Vector3.Scale(b.size, new Vector3(point.x, point.y, 0.5f));
            return t.position;
        }

        /// <summary>
        /// 요소 안의 자리가 지금 화면의 어디인지 구한다.
        /// t와 point를 사용하며, 화면 비율 위치(왼쪽 아래 0, 오른쪽 위 1)를 반환한다.
        /// </summary>
        public static Vector2 PointToViewport(Transform t, Vector2 point)
        {
            Vector3 world = PointToWorld(t, point);
            if (IsUi(t)) return UiToViewport(t, world);
            Camera cam = GameFx.WorldCamera();
            return cam != null ? (Vector2)cam.WorldToViewportPoint(world) : new Vector2(0.5f, 0.5f);
        }

        /// <summary>
        /// 요소를 이루는 켜진 Renderer들을 모은다. 가림판에 실루엣을 그릴 때 쓴다.
        /// t를 사용하며, into를 비우고 채운다.
        /// </summary>
        public static void CollectRenderers(Transform t, List<Renderer> into)
        {
            into.Clear();
            if (t == null) return;
            t.GetComponentsInChildren(false, into);
            into.RemoveAll(r => r == null || !r.enabled);
        }

        /// <summary>
        /// 요소가 있는 곳에서 화면 높이 하나가 월드 거리로 얼마인지 구한다. 화면 비율로 정한 흔들림을 요소 움직임으로 바꿀 때 쓴다.
        /// t와 그 요소를 그리는 카메라를 사용하며, 월드 거리를 반환한다. 화면 위 캔버스는 픽셀 수를 반환한다.
        /// </summary>
        public static float WorldPerScreenHeight(Transform t)
        {
            Camera cam = IsUi(t) ? CanvasCamera(t) : GameFx.WorldCamera();
            if (cam == null) return OverlayPixels(t).height;
            if (cam.orthographic) return cam.orthographicSize * 2f;
            float distance = Mathf.Max(Vector3.Dot(t.position - cam.transform.position, cam.transform.forward), 0.01f);
            return 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        /// <summary>
        /// 요소를 그리는 카메라의 화면 오른쪽, 위, 앞 방향을 구한다. 화면 위 캔버스는 월드 축을 쓴다.
        /// t를 사용하며, 세 방향을 넘긴다.
        /// </summary>
        public static void ScreenAxes(Transform t, out Vector3 right, out Vector3 up, out Vector3 forward)
        {
            Camera cam = IsUi(t) ? CanvasCamera(t) : GameFx.WorldCamera();
            right = cam != null ? cam.transform.right : Vector3.right;
            up = cam != null ? cam.transform.up : Vector3.up;
            forward = cam != null ? cam.transform.forward : Vector3.forward;
        }

        /// <summary>
        /// 화면의 한 점에 겹친 요소들을 위에 그려지는 것부터 모은다. 그림은 SpriteRenderer의 범위로, UI는 보이는 Graphic의 칸으로 잰다.
        /// 편집기 창에서도 부르므로 Screen 크기 대신 카메라와 캔버스의 화면 비율로 잰다.
        /// viewport(화면 비율 위치)를 사용하며, hits를 비우고 채운다.
        /// </summary>
        public static void FindAt(Vector2 viewport, List<Hit> hits)
        {
            hits.Clear();
            foreach (SpriteRenderer sprite in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (!sprite.enabled || sprite.sprite == null || sprite.color.a <= 0.01f) continue;
                if (!TryGetViewportRect(sprite.transform, out Rect rect) || !rect.Contains(viewport)) continue;
                hits.Add(new Hit(sprite.transform, 0, SortingLayer.GetLayerValueFromID(sprite.sortingLayerID), sprite.sortingOrder, 0));
            }
            foreach (Graphic graphic in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                Canvas canvas = graphic.canvas;
                if (!graphic.isActiveAndEnabled || canvas == null || !canvas.rootCanvas.enabled) continue;
                if (graphic.color.a <= 0.01f || graphic.canvasRenderer.GetInheritedAlpha() <= 0.01f) continue;
                // 글이 비어 아무것도 그리지 않는 글 칸은 고를 거리에서 뺀다.
                if (graphic is Text text && string.IsNullOrEmpty(text.text)) continue;
                if (graphic is TMP_Text tmp && string.IsNullOrEmpty(tmp.text)) continue;
                if (!TryGetViewportRect(graphic.transform, out Rect rect) || !rect.Contains(viewport)) continue;
                RenderMode mode = canvas.rootCanvas.renderMode;
                int group = mode == RenderMode.ScreenSpaceOverlay ? 2 : mode == RenderMode.ScreenSpaceCamera ? 1 : 0;
                hits.Add(new Hit(graphic.transform, group, SortingLayer.GetLayerValueFromID(canvas.sortingLayerID), canvas.sortingOrder, graphic.depth));
            }
            hits.Sort(CompareTopFirst);
        }

        /// <summary>
        /// 지금 화면에 보이는 요소들을 모은다. 켜진 그림(SpriteRenderer)과 보이는 UI(Graphic, 빈 글 칸은 뺀다)다. 편집기의 대상 목록이 쓴다.
        /// 입력값은 없으며, into를 비우고 채운다.
        /// </summary>
        public static void CollectVisible(List<Transform> into)
        {
            into.Clear();
            foreach (SpriteRenderer sprite in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sprite.enabled && sprite.sprite != null && sprite.color.a > 0.01f) into.Add(sprite.transform);
            }
            foreach (Graphic graphic in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                Canvas canvas = graphic.canvas;
                if (!graphic.isActiveAndEnabled || canvas == null || !canvas.rootCanvas.enabled) continue;
                if (graphic.color.a <= 0.01f || graphic.canvasRenderer.GetInheritedAlpha() <= 0.01f) continue;
                if (graphic is Text text && string.IsNullOrEmpty(text.text)) continue;
                if (graphic is TMP_Text tmp && string.IsNullOrEmpty(tmp.text)) continue;
                into.Add(graphic.transform);
            }
        }

        /// <summary>
        /// 이름에서 (Clone)과 앞뒤 공백을 뺀다.
        /// name을 사용하며, 다듬은 이름을 반환한다.
        /// </summary>
        public static string CleanName(string name)
        {
            string clean = (name ?? "").Trim();
            while (clean.EndsWith(CLONE_SUFFIX)) clean = clean.Substring(0, clean.Length - CLONE_SUFFIX.Length).Trim();
            return clean;
        }

        /// <summary>
        /// Play를 새로 시작할 때 지난 Play에서 찾아 둔 요소 기록을 지운다.
        /// 입력값은 없으며, 찾은 요소 기록을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            CACHE.Clear();
        }

        /// <summary>
        /// 한 씬의 루트부터 경로를 따라 내려가며 요소를 찾는다.
        /// scene과 parts(경로의 이름들)를 사용하며, 찾은 Transform을 반환한다. 없으면 null을 반환한다.
        /// </summary>
        private static Transform FindIn(Scene scene, string[] parts)
        {
            scene.GetRootGameObjects(ROOTS);
            Transform fallback = null;
            foreach (GameObject root in ROOTS)
            {
                if (CleanName(root.name) != parts[0]) continue;
                Transform t = root.transform;
                for (int i = 1; i < parts.Length && t != null; i++) t = Child(t, parts[i]);
                if (t == null) continue;
                if (t.gameObject.activeInHierarchy) return t;
                if (fallback == null) fallback = t;
            }
            return fallback;
        }

        /// <summary>
        /// 이름이 같은 자식을 찾는다. 켜진 자식을 먼저 쓴다.
        /// parent와 name을 사용하며, 찾은 자식을 반환한다. 없으면 null을 반환한다.
        /// </summary>
        private static Transform Child(Transform parent, string name)
        {
            Transform fallback = null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (CleanName(child.name) != name) continue;
                if (child.gameObject.activeSelf) return child;
                if (fallback == null) fallback = child;
            }
            return fallback;
        }

        /// <summary>
        /// 요소 아래 켜진 Renderer들의 월드 범위를 합친다.
        /// t를 사용하며, 합친 범위를 넘기고 Renderer가 있으면 true를 반환한다.
        /// </summary>
        private static bool TryGetWorldBounds(Transform t, out Bounds bounds)
        {
            bounds = default;
            CollectRenderers(t, RENDERERS);
            if (RENDERERS.Count == 0) return false;
            bounds = RENDERERS[0].bounds;
            for (int i = 1; i < RENDERERS.Count; i++) bounds.Encapsulate(RENDERERS[i].bounds);
            return true;
        }

        /// <summary>
        /// UI 요소를 그리는 카메라를 찾는다. 화면 위 캔버스는 카메라 없이 그린다.
        /// t를 사용하며, 카메라를 반환한다. 화면 위 캔버스면 null을 반환한다.
        /// </summary>
        private static Camera CanvasCamera(Transform t)
        {
            Canvas canvas = t.GetComponentInParent<Canvas>();
            if (canvas == null) return GameFx.WorldCamera();
            Canvas root = canvas.rootCanvas;
            if (root.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return root.worldCamera != null ? root.worldCamera : GameFx.WorldCamera();
        }

        /// <summary>
        /// UI 요소의 월드 위치를 화면 비율 위치로 바꾼다. 화면 위 캔버스는 월드 위치가 화면 픽셀이라 캔버스 크기로 나눈다.
        /// t와 world를 사용하며, 화면 비율 위치를 반환한다.
        /// </summary>
        private static Vector2 UiToViewport(Transform t, Vector3 world)
        {
            Camera cam = CanvasCamera(t);
            if (cam != null) return cam.WorldToViewportPoint(world);
            Rect pixels = OverlayPixels(t);
            return new Vector2((world.x - pixels.x) / Mathf.Max(pixels.width, 1f), (world.y - pixels.y) / Mathf.Max(pixels.height, 1f));
        }

        /// <summary>
        /// 화면 위 캔버스가 차지하는 화면 픽셀 범위를 구한다.
        /// t를 사용하며, 루트 캔버스의 픽셀 범위를 반환한다. 캔버스가 없으면 게임 화면 크기를 반환한다.
        /// </summary>
        private static Rect OverlayPixels(Transform t)
        {
            Canvas canvas = t.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
        }

        /// <summary>
        /// 점을 넣어 사각형 범위를 넓힌다.
        /// point, min, max를 사용하며, min과 max를 바꾼다.
        /// </summary>
        private static void Grow(Vector2 point, ref Vector2 min, ref Vector2 max)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        /// <summary>
        /// 위에 그려지는 요소가 앞에 오도록 두 요소를 비교한다.
        /// a, b를 사용하며, a가 위에 그려지면 음수를 반환한다.
        /// </summary>
        private static int CompareTopFirst(Hit a, Hit b)
        {
            if (a.Group != b.Group) return b.Group.CompareTo(a.Group);
            if (a.Layer != b.Layer) return b.Layer.CompareTo(a.Layer);
            if (a.Order != b.Order) return b.Order.CompareTo(a.Order);
            return b.Depth.CompareTo(a.Depth);
        }
    }
}
