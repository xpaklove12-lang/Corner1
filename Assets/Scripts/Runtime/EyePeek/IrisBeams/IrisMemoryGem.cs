using UnityEngine;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>판별로 다른 빛의 형상을 갖는 기억 조각 한 개를 월드에 표시한다.</summary>
    internal sealed class IrisMemoryGem
    {
        private enum Cut { Ruby, Emerald, Sapphire, Topaz }

        private readonly Transform _root;
        private readonly Material _light;

        /// <summary>stage에 해당하는 색과 형상을 material에 전달하고 parent 아래에 order 순서로 빛이 퍼질 면을 둔다.</summary>
        internal IrisMemoryGem(int stage, Transform parent, Material material, int order)
        {
            Cut cut = (Cut)stage;
            var stone = new GameObject(cut.ToString());
            _root = stone.transform;
            _root.SetParent(parent, false);
            stone.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            MeshRenderer renderer = stone.AddComponent<MeshRenderer>();
            // 한 조각의 빛은 월드와 수집창에서 같은 형상과 색으로 이어진다.
            _light = CreateLight(stage, material);
            renderer.sharedMaterial = _light;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>stage 순서의 형상과 색을 원본 material의 사본에 적용해 눈과 제조판에서 같은 조각을 그릴 재질을 반환한다.</summary>
        internal static Material CreateLight(int stage, Material material)
        {
            Color light = (Cut)stage switch
            {
                Cut.Ruby => new Color(0.94f, 0.036f, 0.112f),
                Cut.Emerald => new Color(0.025f, 0.69f, 0.38f),
                Cut.Sapphire => new Color(0.056f, 0.24f, 1f),
                _ => new Color(0.97f, 0.49f, 0.065f)
            };
            var copy = new Material(material);
            copy.SetFloat("_Cut", stage);
            copy.SetVector("_LightTint", light);
            return copy;
        }

        /// <summary>camera에 보이는 조각의 중심과 한 변의 픽셀 수를 구하고, 월드 표시를 숨긴 뒤 수집창에 쓸 재질을 반환한다.</summary>
        internal Material Transfer(Camera camera, out Vector2 center, out float pixels)
        {
            center = camera.WorldToScreenPoint(_root.position);
            Vector2 edge = camera.WorldToScreenPoint(_root.TransformPoint(Vector3.right));
            pixels = Vector2.Distance(center, edge);
            _root.gameObject.SetActive(false);
            return _light;
        }

        /// <summary>position과 size로 중심과 번짐 영역을 정하고 진행률 t에 맞춰 말려 들어오던 조각을 천천히 세운다.</summary>
        internal void Place(Vector3 position, float size, float t)
        {
            _root.gameObject.SetActive(size > 0f);
            if (size <= 0f) return;
            _root.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, 35f * (t - 0.5f)));
            _root.localScale = Vector3.one * (size * 4f);
        }

        /// <summary>수집을 초기화할 때 이 조각의 월드 오브젝트와 조각 전용 재질을 해제한다.</summary>
        internal void Release()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            Object.Destroy(_light);
        }
    }
}
