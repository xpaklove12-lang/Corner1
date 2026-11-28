using UnityEngine;

namespace IntroCuttoon
{
    /// <summary>
    /// 칸 카메라 그림을 두 번 줄여 작은 그림에 옮긴다. 작은 그림을 칸 크기로 늘려 보이면 흐린 화면이 된다.
    /// 흐림 화면이 보이지 않을 때는 옮기지 않는다.
    /// </summary>
    public class CuttoonBlurCopy : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("칸 카메라가 그리는 그림")]
        [SerializeField] private RenderTexture _source;
        [Tooltip("흐림 화면이 보여 주는 작은 그림")]
        [SerializeField] private RenderTexture _target;
        [Tooltip("흐림 화면의 투명도. 0이면 옮기지 않는다")]
        [SerializeField] private CanvasGroup _group;

        [Header("흐림")]
        [Tooltip("중간 그림을 원래 그림의 몇 분의 1로 줄일지")]
        [SerializeField] private int _middleDivisor = 4;

        void LateUpdate()
        {
            if (_group.alpha <= 0f)
            {
                return;
            }

            // 한 번에 크게 줄이면 가는 조명 줄이 사라지므로 중간 크기를 한 번 거친다.
            RenderTexture middle = RenderTexture.GetTemporary(_source.width / _middleDivisor, _source.height / _middleDivisor, 0);
            middle.filterMode = FilterMode.Bilinear;
            Graphics.Blit(_source, middle);
            Graphics.Blit(middle, _target);
            RenderTexture.ReleaseTemporary(middle);
        }

        void OnValidate()
        {
            _middleDivisor = Mathf.Max(1, _middleDivisor);
        }
    }
}
