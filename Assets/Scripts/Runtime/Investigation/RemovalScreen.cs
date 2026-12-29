using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EyeMaze
{
    /// <summary>수사기록철을 가져가는 영상을 보이고, 빈 겉장에 제목과 사건 번호를 지금 언어로 얹는다.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class RemovalScreen : MonoBehaviour
    {
        [Header("영상")]
        [Tooltip("글자를 뺀 겉장 영상을 트는 재생기")]
        [SerializeField] private VideoPlayer _player;
        [Tooltip("영상에 글자를 얹는 것")]
        [SerializeField] private VideoLetters _letters;

        [Header("겉장 글자")]
        [Tooltip("겉장에 얹을 글자를 놓은 판")]
        [SerializeField] private PictureSheet _label;
        [Tooltip("판에서 사건 번호를 적는 글자")]
        [SerializeField] private PictureText _caseNumber;
        [Tooltip("장마다 글자 판이 놓이는 자리")]
        [SerializeField] private VideoLetterTrack _track;

        private RawImage _image;

        /// <summary>장면의 길이(초)</summary>
        internal float Length => (float)_player.clip.length;

        void Awake()
        {
            _image = GetComponent<RawImage>();
            _image.enabled = false;
            // 영상이 장면의 시간보다 늦거나 빠르면 재생기가 그 시간에 맞춘다.
            _player.timeReference = VideoTimeReference.ExternalTime;
        }

        /// <summary>
        /// 겉장에 얹을 글자를 지금 언어로 준비하고 영상을 미리 불러온다. 사건 번호 number를 _caseNumber에 적고 _label의 글자를 모두 합친다.
        /// 합친 글자는 _letters가 _track의 자리에 얹는다.
        /// </summary>
        internal void Write(string number)
        {
            _caseNumber.Write(number);
            _label.Print();
            _letters.Load(_track);
            _player.Prepare();
        }

        /// <summary>영상을 처음부터 튼다. _player의 재생 상태를 바꾼다.</summary>
        internal void Play()
        {
            _player.externalReferenceTime = 0;
            _player.Play();
        }

        /// <summary>장면을 멈추거나 잇는다. hold가 참이면 _player를 그 장에 멈춘다.</summary>
        internal void Hold(bool hold)
        {
            if (hold) _player.Pause();
            else _player.Play();
        }

        /// <summary>
        /// 장면의 time초를 light의 밝기로 보인다. light는 0이면 검고 1이면 영상 그대로다.
        /// 첫 장이 나오기 전에는 빈 그림이 보이지 않게 _image를 켜지 않는다.
        /// </summary>
        internal void Show(float time, float light)
        {
            _player.externalReferenceTime = time;
            _image.color = new Color(light, light, light, 1f);
            if (_image.enabled || !_letters.Ready) return;
            _image.texture = _letters.Picture;
            _image.enabled = true;
        }

        /// <summary>장면을 화면에서 감추고 영상을 내려놓는다. _image의 표시와 _player의 재생 상태를 바꾼다.</summary>
        internal void Hide()
        {
            _image.enabled = false;
            _player.Stop();
        }
    }
}
