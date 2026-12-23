using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 벽에서 계속 도는 환풍기. 도트가 비뚤어지지 않게 그림을 돌리지 않고, 날개 각도마다 그린 그림을 차례로 바꾼다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class WallFan : MonoBehaviour
    {
        [Header("그림")]
        [Tooltip("날개가 도는 차례대로 놓은 그림. 마지막 다음은 처음으로 이어진다")]
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [Tooltip("1초에 넘기는 그림 수. 클수록 빨리 돈다")]
        [SerializeField, Min(0f)] private float _framesPerSecond = 12f;

        private SpriteRenderer _renderer;
        private float _frame;

        void Awake() => _renderer = GetComponent<SpriteRenderer>();

        void Update()
        {
            _frame = Mathf.Repeat(_frame + _framesPerSecond * Time.deltaTime, _frames.Length);
            // Repeat의 결과가 반올림으로 길이와 같아질 수 있어 한 번 더 막는다.
            _renderer.sprite = _frames[Mathf.Min((int)_frame, _frames.Length - 1)];
        }
    }
}
