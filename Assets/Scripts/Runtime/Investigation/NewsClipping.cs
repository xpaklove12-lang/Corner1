using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>다른 기사가 큰 자리를 차지한 신문 한 면의 구석에 작게 실린 기사. 작은 사진을 누르면 그 기사만 오려 낸 쪽지로 커지고, 쪽지 밖을 누르면 다시 면 전체를 보인다.</summary>
    public sealed class NewsClipping : MonoBehaviour
    {
        [Header("면")]
        [Tooltip("면의 구석에 실린 작은 사진")]
        [SerializeField] private Button _small;

        [Header("쪽지")]
        [Tooltip("면을 덮는 그늘과 오려 낸 쪽지의 묶음")]
        [SerializeField] private GameObject _clip;
        [Tooltip("쪽지 밖을 눌러 닫는 단추")]
        [SerializeField] private Button _close;

        /// <summary>쪽지를 펴거나 닫으면 알린다.</summary>
        internal event Action Changed;

        /// <summary>쪽지를 펴서 읽는 중인지</summary>
        internal bool Open => _clip.activeSelf;

        void Awake()
        {
            _clip.SetActive(false);
            _small.onClick.AddListener(() => Turn(true));
            _close.onClick.AddListener(() => Turn(false));
        }

        /// <summary>이 면을 shown에 따라 켜거나 끈다. 끌 때는 펴 둔 쪽지를 닫아 다음에 면 전체부터 보이게 한다.</summary>
        internal void Show(bool shown)
        {
            if (!shown) _clip.SetActive(false);
            gameObject.SetActive(shown);
        }

        /// <summary>얼굴을 대조하는 동안처럼 쪽지를 닫으면 안 될 때 usable을 거짓으로 받아 닫는 단추를 막는다.</summary>
        internal void AllowClose(bool usable) => _close.interactable = usable;

        /// <summary>open에 따라 쪽지를 펴거나 닫고 종이 소리와 함께 알린다.</summary>
        private void Turn(bool open)
        {
            _clip.SetActive(open);
            GameSound.Play(SoundCue.PhotoTurn);
            Changed?.Invoke();
        }
    }
}
