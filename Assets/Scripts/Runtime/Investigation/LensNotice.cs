using UnityEngine;

namespace EyeMaze
{
    /// <summary>판독할 망막 데이터가 없을 때 조리개가 열리는 만큼 렌즈 안의 글과 다이얼의 불을 함께 밝힌다.</summary>
    internal sealed class LensNotice : MonoBehaviour
    {
        private static readonly int EMISSION = Shader.PropertyToID("_EmissionColor");

        [Header("렌즈 안의 글")]
        [SerializeField] private CanvasGroup _group;

        [Header("다이얼의 불")]
        [SerializeField] private MeshRenderer _lamp;
        [SerializeField, Range(.01f, .5f), Tooltip("눈금 링이 돌기 시작해 불이 다 꺼질 때까지의 구동 진행률입니다.")] private float _lampOff = .08f;
        private MaterialPropertyBlock _properties;
        private Color _lit;

        void Awake()
        {
            _properties = new MaterialPropertyBlock();
            _lit = _lamp.sharedMaterial.GetColor(EMISSION);
        }

        /// <summary>글을 켜고 조리개가 열리기 전까지 보이지 않게 한다.</summary>
        internal void Prepare()
        {
            gameObject.SetActive(true);
            _group.alpha = 0f;
        }

        /// <summary>조리개의 구동 진행률 progress로 불을 끄고, 열린 정도 opening만큼 불과 글을 함께 밝힌다.</summary>
        internal void Light(float progress, float opening)
        {
            _group.alpha = opening;
            _properties.SetColor(EMISSION, _lit * Mathf.Max(1f - progress / _lampOff, opening));
            _lamp.SetPropertyBlock(_properties);
        }

        /// <summary>닫히는 조리개의 열린 정도 opening만큼 글을 어둡게 하고 다 닫히면 끈다.</summary>
        internal void Fade(float opening)
        {
            if (!gameObject.activeSelf) return;
            _group.alpha = opening;
            if (opening <= 0f) gameObject.SetActive(false);
        }
    }
}
