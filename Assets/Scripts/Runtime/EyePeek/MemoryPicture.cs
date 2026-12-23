using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 그림 한 장을 눈 안에 펼친다. 조각 크기에서 커져 눈을 채우고, 칸을 차례로 바꿔 조금씩 움직이며, 닫으면 다시 조각 크기로 줄어든다.
    /// 다 펼쳤을 때의 크기는 씬에 정한 그림의 크기다. 자리와 닫는 때는 PupilVoice가 정한다.
    /// </summary>
    public class MemoryPicture : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("조각마다의 기억 그림")]
        [SerializeField] private MemoryPictureSet _pictures;
        [SerializeField] private RawImage _image;

        [Header("움직임")]
        [Tooltip("그림이 조각 크기에서 다 펼쳐지기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.9f;
        [Tooltip("조사 글을 넘긴 뒤 그림이 조각 크기로 줄어드는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.5f;
        [Tooltip("1초에 바뀌는 그림 칸 수")]
        [SerializeField, Min(0f)] private float _framesPerSecond = 5f;

        // 펼쳐진 정도(0~1)와 펼친 뒤 지난 시간
        private float _open;
        private float _time;
        private bool _closing;

        /// <summary>그림이 떠 있는지. 줄어들어 닫히는 동안에도 참이다</summary>
        public bool IsOpen { get; private set; }

        /// <summary>그림이 조각 크기에서 다 펼쳐지기까지의 시간(초)</summary>
        public float OpenSeconds => _openSeconds;

        // 펼쳐진 정도 (0 조각 크기 ~ 1 눈을 가득 채움)
        private float Openness => IsOpen ? Mathf.SmoothStep(0f, 1f, _open) : 0f;

        /// <summary>다 펼쳤을 때 그림의 반지름 (캔버스 길이)</summary>
        public float Radius => _image.rectTransform.rect.width * 0.5f;

        void Awake() => Hide();

        void Update()
        {
            if (!IsOpen) return;
            _time += Time.deltaTime;
            ShowFrame();
            _open = Mathf.MoveTowards(_open, _closing ? 0f : 1f, Time.deltaTime / (_closing ? _closeSeconds : _openSeconds));
            if (_closing && _open <= 0f) Hide();
        }

        /// <summary>
        /// 조각에 기억 그림이 있는지 본다.
        /// flag와 _pictures를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public bool Has(string flag) => _pictures.Find(flag) != null;

        /// <summary>
        /// 조각의 기억 그림을 조각 크기에서부터 펼치기 시작한다. 그림이 있는 조각에만 부른다.
        /// flag와 _pictures를 사용하며, IsOpen과 펼쳐진 정도, 그림을 바꾼다.
        /// </summary>
        public void Open(string flag)
        {
            _image.texture = _pictures.Find(flag).Frames;
            _image.enabled = true;
            _open = 0f;
            _time = 0f;
            _closing = false;
            IsOpen = true;
            ShowFrame();
        }

        /// <summary>
        /// 그림을 바로 숨긴다.
        /// 입력값은 없으며, IsOpen과 그림이 보이는지를 바꾼다.
        /// </summary>
        public void Hide()
        {
            IsOpen = false;
            _image.enabled = false;
        }

        /// <summary>
        /// 그림을 조각 크기로 줄이기 시작한다. 다 줄어들면 IsOpen이 거짓이 된다.
        /// 입력값은 없으며, _closing을 바꾼다.
        /// </summary>
        public void Close() => _closing = true;

        /// <summary>
        /// 그림을 펼쳐진 정도에 맞는 자리와 크기에 놓는다.
        /// 조각이 있는 캔버스 자리 from과 조각의 지름 fromSize, 눈 가운데의 캔버스 자리 center를 사용하며, 그림의 자리와 배율을 바꾼다.
        /// </summary>
        public void Place(Vector2 from, float fromSize, Vector2 center)
        {
            RectTransform rect = _image.rectTransform;
            rect.anchoredPosition = Vector2.Lerp(from, center, Openness);
            rect.localScale = Vector3.one * Mathf.Lerp(fromSize / rect.rect.width, 1f, Openness);
        }

        /// <summary>
        /// 지난 시간에 맞는 그림 칸을 보인다. 칸 수는 그림의 가로를 세로로 나눈 값이다.
        /// _time과 _framesPerSecond를 사용하며, 그림에서 보이는 부분을 바꾼다.
        /// </summary>
        private void ShowFrame()
        {
            int count = _image.texture.width / _image.texture.height;
            int frame = Mathf.FloorToInt(_time * _framesPerSecond) % count;
            _image.uvRect = new Rect((float)frame / count, 0f, 1f / count, 1f);
        }
    }
}
