using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>수사실 카메라의 파니니 투영 전후로 포인터와 안내 위치를 변환한다.</summary>
    internal sealed class DeskProjection
    {
        private VolumeStack _stack;
        private UniversalAdditionalCameraData _data;
        private int _frame = -1;
        private float _distance;
        private float _extent;
        private float _crop;

        /// <summary>camera의 볼륨 혼합 결과와 화각을 읽어 프레임별 투영 계수를 갱신한다.</summary>
        private void Refresh(Camera camera)
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            _distance = 0f;
            if (!_data) _data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (!_data || !_data.renderPostProcessing) return;

            VolumeManager manager = VolumeManager.instance;
            if (!manager.isInitialized) return;
            if (_stack == null || !_stack.isValid) _stack = manager.CreateStack();
            Transform trigger = _data.volumeTrigger ? _data.volumeTrigger : camera.transform;
            manager.Update(_stack, trigger, _data.volumeLayerMask);
            PaniniProjection panini = _stack.GetComponent<PaniniProjection>();
            if (!panini.active || !panini.IsActive()) return;

            _distance = panini.distance.value;
            _extent = camera.aspect * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            _crop = Mathf.Lerp(1f, Scale(_extent), panini.cropToFit.value);
        }

        /// <summary>시야 평면에서 가로 위치 x에 적용되는 원통 투영 배율을 반환한다.</summary>
        private float Scale(float x) => (1f + _distance) / (1f + _distance * Mathf.Sqrt(1f + x * x));

        /// <summary>camera의 후처리된 화면 좌표 point를 메시와 유리 판정에 쓰는 원본 픽셀로 변환한다.</summary>
        internal Vector2 SourcePixel(Camera camera, Vector2 point)
        {
            Refresh(camera);
            if (_distance <= 0f) return point;
            Rect viewport = camera.pixelRect;
            Vector2 offset = (point - viewport.center) * _crop;
            float x = 2f * _extent * offset.x / viewport.width;
            float d = _distance;
            float v = 1f + d;
            float z = (v * Mathf.Sqrt(v * v + (1f - d * d) * x * x) - d * x * x) / (x * x + v * v);
            return viewport.center + offset * ((z + d) / (v * z));
        }

        /// <summary>원본 정규화 영역 bounds의 양 끝과 광축에 가장 가까운 지점을 투영해 문구 배치 영역을 반환한다.</summary>
        internal Rect DisplayBounds(Rect bounds)
        {
            if (_distance <= 0f) return bounds;
            float left = bounds.xMin - .5f;
            float right = bounds.xMax - .5f;
            float a = Scale(2f * _extent * left) / _crop;
            float b = Scale(2f * _extent * right) / _crop;
            float near = Scale(2f * _extent * Mathf.Clamp(0f, left, right)) / _crop;
            float far = Mathf.Min(a, b);
            float bottom = bounds.yMin - .5f;
            float top = bounds.yMax - .5f;
            return Rect.MinMaxRect(.5f + left * a, .5f + bottom * (bottom < 0 ? near : far),
                .5f + right * b, .5f + top * (top > 0 ? near : far));
        }

        /// <summary>이 카메라 전용 볼륨 스택을 반환하고 참조를 비운다.</summary>
        internal void Release()
        {
            if (_stack == null) return;
            if (_stack.isValid && VolumeManager.instance.isInitialized)
                VolumeManager.instance.DestroyStack(_stack);
            _stack = null;
        }
    }
}
