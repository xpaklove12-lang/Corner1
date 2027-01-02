using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>얻은 까마귀의 단서 그림이 열린 폴더의 빈자리로 작아지며 날아가 들어가고, 그 위에 단서의 이름이 찍히게 하는 그림</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class PhotoDrop : MonoBehaviour
    {
        [Header("움직임")]
        [Tooltip("폴더 창이 열리는 동안 누른 자리에서 그림이 떠오르고 날아가기까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float _waitSeconds = 0.6f;
        [Tooltip("빈자리까지 날아가는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _seconds = 0.9f;
        [Tooltip("날아가기 시작할 때의 크기. 빈자리의 크기가 1이다")]
        [SerializeField, Min(1f)] private float _startScale = 1.8f;
        [Tooltip("그림이 들어가고 이름이 찍히기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _nameDelay = 0.35f;
        [Tooltip("이름이 커졌다가 제 크기로 찍히는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _nameSeconds = 0.22f;
        [Tooltip("이름이 찍히기 시작할 때의 크기. 제 크기가 1이다")]
        [SerializeField, Min(1f)] private float _nameScale = 2.2f;
        [Tooltip("이름까지 찍힌 단서를 폴더에서 보이는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.6f;
        private Vector3 _from;
        private RectTransform _slot;
        private TMP_Text _name;
        private Action _landed;
        private Action _finished;
        private float _elapsed;

        private RawImage Picture => GetComponent<RawImage>();

        void Update()
        {
            _elapsed += PauseClock.DeltaTime;
            if (Picture.enabled) Move();
            float arrival = _waitSeconds + _seconds;
            if (Picture.enabled && _elapsed >= arrival)
            {
                Picture.enabled = false;
                GameSound.Play(SoundCue.PhotoTurn);
                _landed();
            }
            float stamp = arrival + _nameDelay;
            if (_elapsed >= stamp) Stamp((_elapsed - stamp) / _nameSeconds);
            if (_elapsed < stamp + _nameSeconds + _holdSeconds) return;
            gameObject.SetActive(false);
            _finished();
        }

        /// <summary>눈 사진 shot에서 얻은 단서 그림을 월드 좌표 from에서 폴더의 빈자리 slot까지 날려 보내기 시작한다. 들어가면 landed를 실행한 뒤 숨겨 둔 이름 name을 찍고, 다 보이면 finished를 실행한다.</summary>
        internal void Fly(CaseDay.Shot shot, Vector3 from, RectTransform slot, TMP_Text name, Action landed, Action finished)
        {
            shot.PrintClue(Picture);
            Picture.enabled = true;
            _from = from;
            _slot = slot;
            _name = name;
            _name.enabled = false;
            _landed = landed;
            _finished = finished;
            _elapsed = 0f;
            ((RectTransform)transform).sizeDelta = slot.rect.size;
            Move();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        /// <summary>_elapsed에 맞춰 누른 자리에서 그림을 키우고, 이어서 빈자리까지 옮기며 줄인다.</summary>
        private void Move()
        {
            float risen = Mathf.SmoothStep(0f, 1f, _elapsed / _waitSeconds);
            float moved = Mathf.SmoothStep(0f, 1f, (_elapsed - _waitSeconds) / _seconds);
            transform.position = Vector3.Lerp(_from, _slot.TransformPoint(_slot.rect.center), moved);
            transform.localScale = Vector3.one * (risen * Mathf.Lerp(_startScale, 1f, moved));
        }

        /// <summary>단서의 이름을 찍힌 정도 pressed에 맞춰 큰 글자에서 제 크기로 줄인다. 처음 보일 때 소리를 낸다.</summary>
        private void Stamp(float pressed)
        {
            if (!_name.enabled)
            {
                _name.enabled = true;
                GameSound.Play(SoundCue.PhotoAlign);
            }
            _name.transform.localScale = Vector3.one * Mathf.Lerp(_nameScale, 1f, pressed);
        }
    }
}
