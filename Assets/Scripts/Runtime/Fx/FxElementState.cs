using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 요소 대상 효과가 이번 프레임에 요소 하나에 얹는 움직임과 투명도. 그리기 직전에 얹고 그린 뒤 원래 값으로 되돌려,
    /// 게임 코드가 보는 값과 씬 저장값은 바뀌지 않는다.
    /// </summary>
    public class FxElementState
    {
        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private readonly Vector3 _scale;
        private readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();
        private readonly List<Graphic> _graphics = new List<Graphic>();
        private readonly List<Color> _spriteColors = new List<Color>();
        private readonly List<Color> _graphicColors = new List<Color>();
        private FxCameraPose _pose = FxCameraPose.Identity;
        private Vector3 _pivot;
        private bool _hasPivot;
        private float _alpha = 1f;
        private bool _moved;
        private bool _faded;

        public Transform Target { get; }

        /// <summary>
        /// 요소의 지금 자리, 회전, 크기를 원래 값으로 기억한다.
        /// target을 사용하며, 기억한 값을 정한다.
        /// </summary>
        public FxElementState(Transform target)
        {
            Target = target;
            _position = target.position;
            _rotation = target.rotation;
            _scale = target.localScale;
        }

        /// <summary>
        /// 움직임 효과 하나를 이 요소의 자세에 더한다. 배율과 기울임의 중심은 처음 더한 효과의 자리를 쓴다.
        /// move, weight(세기를 곱한 0~1 값), time, pivot(요소 안 자리의 월드 위치)을 사용하며, 합친 자세와 중심을 바꾼다.
        /// </summary>
        public void AddMove(FxCameraEffect move, float weight, float time, Vector3 pivot)
        {
            if (!_hasPivot)
            {
                _pivot = pivot;
                _hasPivot = true;
            }
            move.ApplyElement(ref _pose, weight, time);
        }

        /// <summary>
        /// 요소 전체의 투명도에 값을 곱한다.
        /// alpha(0~1)를 사용하며, 합친 투명도를 바꾼다.
        /// </summary>
        public void MultiplyAlpha(float alpha)
        {
            _alpha *= Mathf.Clamp01(alpha);
        }

        /// <summary>
        /// 합친 자세와 투명도를 요소에 얹는다. 배율, 기울임, 옮김 순서로 걸고, 투명도는 요소 아래의 그림과 UI 색에 곱한다.
        /// 합친 자세, 중심, 투명도와 요소를 그리는 카메라를 사용하며, 요소의 Transform과 색을 바꾼다.
        /// </summary>
        public void Apply()
        {
            if (Target == null) return;
            if (!_pose.IsIdentity)
            {
                FxElement.ScreenAxes(Target, out Vector3 right, out Vector3 up, out Vector3 forward);
                Vector3 pivot = _hasPivot ? _pivot : _position;
                Quaternion roll = Quaternion.AngleAxis(_pose.Roll, forward);
                Vector3 position = pivot + roll * ((_position - pivot) * _pose.Zoom);
                float height = FxElement.WorldPerScreenHeight(Target);
                // 옮기는 거리는 창 전체가 아니라 게임이 그려지는 16:9 칸의 비율로 환산한다.
                Rect frame = CameraAspectFit.FramePixels;
                float aspect = frame.height > 0f ? frame.width / frame.height : Screen.width / (float)Mathf.Max(Screen.height, 1);
                position += right * (_pose.Shift.x * height * aspect) + up * (_pose.Shift.y * height);
                Target.position = position;
                Target.rotation = roll * _rotation;
                Target.localScale = _scale * _pose.Zoom;
                _moved = true;
            }
            if (_alpha < 0.999f) Fade();
        }

        /// <summary>
        /// 얹었던 자세와 색을 원래 값으로 되돌린다.
        /// 기억한 원래 값을 사용하며, 요소의 Transform과 색을 바꾼다.
        /// </summary>
        public void Restore()
        {
            if (_moved && Target != null)
            {
                Target.position = _position;
                Target.rotation = _rotation;
                Target.localScale = _scale;
            }
            if (_faded)
            {
                for (int i = 0; i < _sprites.Count; i++)
                {
                    if (_sprites[i] != null) _sprites[i].color = _spriteColors[i];
                }
                for (int i = 0; i < _graphics.Count; i++)
                {
                    if (_graphics[i] != null) _graphics[i].color = _graphicColors[i];
                }
            }
            _moved = false;
            _faded = false;
        }

        /// <summary>
        /// 요소 아래의 그림과 UI 색을 기억하고 투명도를 곱한다.
        /// 합친 투명도와 요소를 사용하며, 색을 바꾸고 원래 색을 기억한다.
        /// </summary>
        private void Fade()
        {
            Target.GetComponentsInChildren(false, _sprites);
            Target.GetComponentsInChildren(false, _graphics);
            _spriteColors.Clear();
            _graphicColors.Clear();
            foreach (SpriteRenderer sprite in _sprites)
            {
                Color color = sprite.color;
                _spriteColors.Add(color);
                color.a *= _alpha;
                sprite.color = color;
            }
            foreach (Graphic graphic in _graphics)
            {
                Color color = graphic.color;
                _graphicColors.Add(color);
                color.a *= _alpha;
                graphic.color = color;
            }
            _faded = true;
        }
    }
}
