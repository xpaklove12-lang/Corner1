using System;

using UnityEngine;
using UnityEngine.UI;

using Object = UnityEngine.Object;

namespace EyeMaze
{
    /// <summary>조리개가 열린 뒤 눈이 0과 1로 번졌다가 걷히며 퍼즐이 드러나는 연출을 진행한다.</summary>
    [Serializable]
    internal sealed class IrisDigits
    {
        private const float UNTOUCHED = -9f;
        private const float FIRST_REACH = 0.26f;
        private const float FULL_REACH = 1.23f;
        private static readonly int TURN = Shader.PropertyToID("_Turn");
        private static readonly int LENS = Shader.PropertyToID("_Lens");

        [Header("눈이 숫자로 바뀌는 연출")]
        [SerializeField, Tooltip("렌즈 안의 눈 그림입니다.")] private Graphic _eye;
        [SerializeField, Tooltip("눈 위에 얹힌 고리와 빛입니다.")] private Graphic _puzzle;
        [SerializeField, Tooltip("연출하는 동안 고리와 빛을 칸마다 드러내는 재질입니다.")] private Material _reveal;
        [SerializeField, Min(0f), Tooltip("조리개가 다 열린 뒤 눈을 그대로 보여 주는 시간(초)")] private float _holdSeconds = 0.4f;
        [SerializeField, Min(0.05f), Tooltip("숫자가 눈 전체로 번지는 시간(초)")] private float _spreadSeconds = 0.85f;
        [SerializeField, Min(0f), Tooltip("숫자로 덮인 채 머무는 시간(초)")] private float _keepSeconds = 0.3f;
        [SerializeField, Min(0.05f), Tooltip("숫자가 걷히며 퍼즐이 드러나는 시간(초)")] private float _clearSeconds = 0.8f;
        [SerializeField, Min(0f), Tooltip("숫자보다 소리를 먼저 내는 시간(초)")] private float _soundLead = 0.11f;
        private Material _eyeHome;
        private Material _eyeTurn;
        private Material _puzzleTurn;
        private float _elapsed;
        private bool _sounded;

        /// <summary>눈이 아직 퍼즐로 다 바뀌지 않아 연출 재질로 그리고 있는지</summary>
        internal bool Playing { get; private set; }

        /// <summary>조리개가 열리기 전에 퍼즐을 감추고 밝은 눈만 남긴다. 연출용 재질을 만들어 눈과 퍼즐에 적용한다.</summary>
        internal void Prepare()
        {
            Finish();
            _eyeHome = _eye.material;
            _eyeTurn = new Material(_eyeHome);
            _puzzleTurn = new Material(_reveal);
            _puzzleTurn.SetVector(LENS, LensOnCanvas());
            _eye.material = _eyeTurn;
            _puzzle.material = _puzzleTurn;
            _elapsed = 0f;
            _sounded = false;
            Playing = true;
            Apply();
        }

        /// <summary>흐른 시간 delta만큼 연출을 진행하고 퍼즐이 다 드러나 끝났는지 반환한다. 연출하지 않을 때는 바로 끝난 것으로 본다.</summary>
        internal bool Advance(float delta)
        {
            if (!Playing) return true;
            _elapsed += delta;
            if (!_sounded && _elapsed >= _holdSeconds - _soundLead)
            {
                _sounded = true;
                GameSound.Play(SoundCue.EyeData);
            }
            if (_elapsed < _holdSeconds + _spreadSeconds + _keepSeconds + _clearSeconds)
            {
                Apply();
                return false;
            }
            Finish();
            return true;
        }

        /// <summary>눈과 퍼즐을 원래 재질로 되돌리고 연출용 재질을 지운다.</summary>
        internal void Finish()
        {
            if (!Playing) return;
            _eye.material = _eyeHome;
            _puzzle.material = null;
            Release();
        }

        /// <summary>연출용 재질만 지우고 연출을 끝난 것으로 둔다. 씬이 닫힐 때는 눈과 퍼즐이 먼저 사라질 수 있어 건드리지 않는다.</summary>
        internal void Release()
        {
            if (!Playing) return;
            Playing = false;
            Object.Destroy(_eyeTurn);
            Object.Destroy(_puzzleTurn);
        }

        /// <summary>흐른 시간으로 숫자가 번진 거리와 걷힌 거리를 구해 두 재질에 넘긴다.</summary>
        private void Apply()
        {
            float spread = Reach(_elapsed - _holdSeconds, _spreadSeconds);
            float cleared = Reach(_elapsed - _holdSeconds - _spreadSeconds - _keepSeconds, _clearSeconds);
            Vector4 turn = new Vector4(1f, spread, cleared, _elapsed);
            _eyeTurn.SetVector(TURN, turn);
            _puzzleTurn.SetVector(TURN, turn);
        }

        /// <summary>시작한 지 age초가 지났을 때 가운데에서 번진 거리를 반환한다. seconds는 끝까지 번지는 시간이고, 시작 전이면 닿지 않은 거리를 반환한다.</summary>
        private static float Reach(float age, float seconds)
        {
            return age < 0f ? UNTOUCHED : Mathf.SmoothStep(FIRST_REACH, FULL_REACH, age / seconds);
        }

        /// <summary>눈 그림의 중심과 반지름을 퍼즐이 그려지는 캔버스 좌표로 바꿔 반환한다.</summary>
        private Vector4 LensOnCanvas()
        {
            // 하루의 첫 눈은 렌즈 화면이 켜지는 순간에 준비하므로 그래픽이 아직 캔버스를 모른다. 부모에서 직접 찾는다.
            Transform canvas = _puzzle.GetComponentInParent<Canvas>(true).transform;
            Rect rect = _eye.rectTransform.rect;
            Vector3 center = canvas.InverseTransformPoint(_eye.rectTransform.TransformPoint(rect.center));
            Vector3 edge = canvas.InverseTransformPoint(_eye.rectTransform.TransformPoint(new Vector3(rect.xMax, rect.center.y)));
            return new Vector4(center.x, center.y, (edge - center).magnitude, 0f);
        }
    }
}
