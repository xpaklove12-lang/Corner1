using UnityEngine;

namespace EyeMaze
{
    /// <summary>사건에 맞춰 창유리 너머의 서울 야경과 판독실, 벽을 보여 준다.</summary>
    public sealed class ReadingRoomWindow : MonoBehaviour
    {
        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseDay _blackout;
        [SerializeField] private CaseDay _repeatedRoom;
        [SerializeField] private CaseDay _concrete;

        [Header("창밖")]
        [SerializeField] private Transform _glass;
        [SerializeField] private MeshRenderer _backdrop;

        void Start()
        {
            CaseDay day = _calendar.Today;
            if (day == _blackout) TurnOffLights();
            if (day != _repeatedRoom && day != _concrete) return;

            foreach (Transform child in transform)
            {
                if (child != _glass) child.gameObject.SetActive(false);
            }

            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Concrete", day == _concrete ? 1f : 0f);
            _backdrop.SetPropertyBlock(properties);
            _backdrop.enabled = true;
        }

        /// <summary>야경의 건물과 간판, 남산 배경에만 소등 값을 적용하고 원본 재질과 하늘은 유지한다.</summary>
        private void TurnOffLights()
        {
            var properties = new MaterialPropertyBlock();
            foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>())
            {
                Material[] materials = mesh.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (!material) continue;
                    bool building = material.HasProperty("_Style") && material.GetFloat("_Style") is > 0f and < 3f;
                    if (!building && !material.HasProperty("_WindowIntensity") && !material.HasProperty("_EmissionIntensity")) continue;

                    mesh.GetPropertyBlock(properties, i);
                    // 상가의 1층 조명은 창 밝기와 별도로 계산하므로 일반 외벽으로 바꾼다.
                    if (building) properties.SetFloat("_Style", 0f);
                    properties.SetFloat("_EmissionIntensity", 0f);
                    properties.SetFloat("_NeonIntensity", 0f);
                    properties.SetFloat("_WindowIntensity", 0f);
                    properties.SetFloat("_Exposure", 0.035f);
                    mesh.SetPropertyBlock(properties, i);
                }
            }
        }
    }
}
