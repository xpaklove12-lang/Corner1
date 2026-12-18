using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 미로 만남과 따로 손님의 눈을 들여다보는 기믹을 맡는 매니저.
    /// 배경 초상화가 연결된 씬에서는 초상화와 미로 눈의 깜박임을 맞춘다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EyePeekDirector : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("이 매니저가 움직이는 눈 그림")]
        [SerializeField] private EyeVisual _eye;
        [SerializeField] private NadiaMazeIdle _idle;

        [Header("눈꺼풀")]
        [Tooltip("눈꺼풀이 닫힌 정도 (0 = 뜸, 1 = 완전히 감김)")]
        [SerializeField, Range(0f, 1f)] private float _closed;

        void OnEnable()
        {
            if (_idle != null) _idle.RegisterEntry(true);
            if (_eye != null && _idle != null) _eye.CoverOutline = _idle.CoverOutline;
        }

        void OnDisable()
        {
            if (_eye != null) _eye.EntryMask = false;
            if (_idle != null) _idle.DrawOnCover(null);
            if (_idle != null) _idle.RegisterEntry(false);
            if (_eye != null && _idle != null) _eye.CoverOutline = null;
        }

        void Update()
        {
            ApplyLid();
        }

        void LateUpdate()
        {
            if (_idle == null) return;
            // 플레이어가 이번 프레임의 미로를 그린 뒤 덮개에도 같은 반사광을 입힌다.
            if (_idle.isActiveAndEnabled) _idle.ApplyReflection(Time.deltaTime);
            _idle.DrawOnCover(_eye != null && _idle.isActiveAndEnabled ? _eye.LidRenderer : null);
        }

        /// <summary>
        /// 프레임 경과 시간으로 배경 초상화를 갱신한다.
        /// 자동 깜박임과 Inspector의 닫힘 값 중 큰 값으로 미로 눈의 Closed를 바꾼다.
        /// </summary>
        private void ApplyLid()
        {
            float blink = _idle != null && _idle.isActiveAndEnabled ? _idle.Advance(Time.deltaTime) : 0f;
            if (_eye == null) return;
            _eye.EntryMask = _idle != null && _idle.isActiveAndEnabled && _idle.Entering;
            _eye.Closed = Mathf.Max(_closed, blink);
        }
    }
}
