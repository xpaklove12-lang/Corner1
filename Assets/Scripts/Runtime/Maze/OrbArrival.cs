using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 단서를 먹은 자리에서 모은 기억 칸까지 빛가루 파티클을 옮긴다.
    /// </summary>
    public class OrbArrival : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("옮겨 다니며 빛가루를 흘리는 파티클")]
        [SerializeField] private ParticleSystem _effect;

        [Header("빛 이동")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.55f;
        [Tooltip("길이 위로 휘는 높이(UI 단위)")]
        [SerializeField] private float _arcHeight = 80f;
        [Tooltip("빛가루의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _alpha = 0.18f;
        [Tooltip("단서 색에 흰색을 섞는 정도")]
        [SerializeField, Range(0f, 1f)] private float _whiten = 0.5f;

        private RectTransform _target;
        private Vector3 _start;
        private float _elapsed;

        /// <summary>빛이 아직 칸에 닿지 않았는지</summary>
        public bool IsFlying => _target != null;

        /// <summary>
        /// 화면의 한 점에서 target 칸으로 빛을 보내기 시작한다.
        /// screenPoint, target, color를 사용하며, 출발 자리와 지난 시간, 파티클의 색과 그리는 순서를 바꾼다.
        /// </summary>
        public void Begin(Vector2 screenPoint, RectTransform target, Color color)
        {
            Hide();
            Canvas canvas = GetComponentInParent<Canvas>();
            if (!canvas.overrideSorting) canvas = canvas.rootCanvas;
            RectTransformUtility.ScreenPointToWorldPointInRectangle(
                (RectTransform)transform, screenPoint, canvas.rootCanvas.worldCamera, out _start);

            ParticleSystemRenderer particleRenderer = _effect.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sortingLayerID = canvas.sortingLayerID;
            particleRenderer.sortingOrder = canvas.sortingOrder + 1;

            ParticleSystem.MainModule main = _effect.main;
            color = Color.Lerp(color, Color.white, _whiten);
            color.a = _alpha;
            main.startColor = color;

            _effect.transform.position = _start;
            _target = target;
            _elapsed = 0f;
        }

        /// <summary>
        /// 빛을 dt만큼 옮긴다. 출발 자리와 대상 칸의 자리를 사용하며, 파티클의 위치와 방출을 바꾼다.
        /// 이번에 칸에 닿았으면 true를 반환한다.
        /// </summary>
        public bool Tick(float dt)
        {
            if (_target == null) return false;
            _elapsed += dt;
            float time = Mathf.Clamp01(_elapsed / _seconds);

            // 부드럽게 출발해 속도를 잃지 않고 칸으로 들어간다.
            float eased = time * time * (2f - time);
            Vector3 up = transform.up * (_arcHeight * transform.lossyScale.y);
            _effect.transform.position = Vector3.Lerp(_start, _target.position, eased) + up * (4f * eased * (1f - eased));
            if (!_effect.isPlaying) _effect.Play();

            if (time < 1f) return false;
            // 남은 빛가루는 제 수명대로 사라진다.
            _target = null;
            _effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return true;
        }

        /// <summary>
        /// 보이는 빛가루를 모두 지운다. 이동 상태는 두어 다음 Tick에서 이어진다.
        /// </summary>
        public void Hide() => _effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        /// <summary>
        /// 빛 이동을 끝낸다. 대상과 파티클을 비운다.
        /// </summary>
        public void Cancel()
        {
            _target = null;
            Hide();
        }
    }
}
