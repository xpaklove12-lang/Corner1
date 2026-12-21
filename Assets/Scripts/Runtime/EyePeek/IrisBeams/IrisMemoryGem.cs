using UnityEngine;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>판별로 다른 빛의 형상을 갖는 기억 조각 한 개를 월드에 표시한다.</summary>
    internal sealed class IrisMemoryGem
    {
        private enum Cut { Ruby, Emerald, Sapphire, Topaz }

        private readonly Transform _root;

        /// <summary>stage에 해당하는 색과 형상을 material에 전달하고 parent 아래에 order 순서로 빛이 퍼질 면을 둔다.</summary>
        internal IrisMemoryGem(int stage, Transform parent, Material material, int order)
        {
            Cut cut = (Cut)stage;
            Color light = cut switch
            {
                Cut.Ruby => new Color(0.94f, 0.036f, 0.112f),
                Cut.Emerald => new Color(0.025f, 0.69f, 0.38f),
                Cut.Sapphire => new Color(0.056f, 0.24f, 1f),
                _ => new Color(0.97f, 0.49f, 0.065f)
            };
            var stone = new GameObject(cut.ToString());
            _root = stone.transform;
            _root.SetParent(parent, false);
            stone.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            MeshRenderer renderer = stone.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Cut", stage);
            properties.SetVector("_LightTint", light);
            renderer.SetPropertyBlock(properties);
        }

        /// <summary>position과 size로 중심과 번짐 영역을 정하고 진행률 t에 맞춰 말려 들어오던 조각을 천천히 세운다.</summary>
        internal void Place(Vector3 position, float size, float t)
        {
            _root.gameObject.SetActive(size > 0f);
            if (size <= 0f) return;
            _root.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, 35f * (t - 0.5f)));
            _root.localScale = Vector3.one * (size * 4f);
        }

        /// <summary>수집을 초기화할 때 이 조각의 월드 오브젝트만 해제한다.</summary>
        internal void Release()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
        }
    }
}
