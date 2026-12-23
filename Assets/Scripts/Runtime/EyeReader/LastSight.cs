using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 이름을 찾은 순간 눈 안에 펼쳐지는, 주인이 죽기 직전에 본 시야. 동공 크기에서 커져 눈을 채우고, 상황 글의 줄마다 다른 그림을 조금씩 움직여 보인다.
    /// 다 펼쳤을 때의 크기는 씬에 정한 그림의 크기다. 펼치는 정도와 보일 그림, 밝기는 NameFoundMoment가 정한다.
    /// </summary>
    public class LastSight : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private RawImage _image;

        [Header("모습")]
        [Tooltip("동공 크기가 1일 때 동공의 지름 (캔버스 길이). 펼치기 시작하고 닫히는 크기를 눈의 동공에 맞춘다")]
        [SerializeField, Min(1f)] private float _pupilWidth = 57.5f;
        [Tooltip("1초에 바뀌는 그림 칸 수")]
        [SerializeField, Min(0f)] private float _framesPerSecond = 5f;

        private Texture2D[] _views = new Texture2D[0];

        /// <summary>지금 눈에 보여 줄 시야가 있는지. 없는 눈은 글만 나온다</summary>
        public bool HasViews => _views.Length > 0;

        /// <summary>
        /// 이번 장면에서 보일 시야를 정하고, 펼치기 전이므로 그림을 숨긴다.
        /// views(상황 글의 줄 순서대로인 그림들)를 사용하며, _views와 그림이 보이는지를 바꾼다.
        /// </summary>
        public void Prepare(Texture2D[] views)
        {
            _views = views;
            Hide();
        }

        /// <summary>
        /// 시야를 한 프레임 그린다. 그림이 줄보다 적으면 마지막 그림을 이어 보인다.
        /// open(0이면 동공 크기, 1이면 눈을 가득 채움), line(상황 글의 줄 번호), light(0이면 깜깜함, 1이면 그대로), pupil(지금 동공 크기)을 사용하며, 그림과 보이는 칸, 크기, 밝기를 바꾼다.
        /// </summary>
        public void Show(float open, int line, float light, float pupil)
        {
            Texture2D view = _views[Mathf.Clamp(line, 0, _views.Length - 1)];
            _image.enabled = true;
            _image.texture = view;
            // 정사각형 칸을 가로로 이어 놓은 그림이다.
            int count = view.width / view.height;
            int frame = Mathf.FloorToInt(Time.time * _framesPerSecond) % count;
            _image.uvRect = new Rect((float)frame / count, 0f, 1f / count, 1f);
            _image.color = new Color(light, light, light, 1f);
            RectTransform rect = _image.rectTransform;
            rect.localScale = Vector3.one * Mathf.Lerp(_pupilWidth * pupil / rect.rect.width, 1f, open);
        }

        /// <summary>
        /// 시야를 바로 숨긴다.
        /// 입력값은 없으며, 그림이 보이는지를 바꾼다.
        /// </summary>
        public void Hide() => _image.enabled = false;
    }
}
