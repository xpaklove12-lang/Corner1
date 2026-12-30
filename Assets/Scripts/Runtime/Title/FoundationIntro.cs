using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>새 게임에서 제목 화면의 전환 그림에 추격 장면을 비추고, 발소리부터 노크까지 한 녹음에 맞춰 재생한다.</summary>
    [Serializable]
    internal sealed class FoundationIntro
    {
        private static readonly int _secondsId = Shader.PropertyToID("_Seconds");
        private static readonly int _holdId = Shader.PropertyToID("_Hold");

        [Header("새 게임 추격 장면")]
        [SerializeField] private Shader _shader;
        [SerializeField] private AudioSource _sound;
        [Tooltip("장면과 효과음을 함께 재생할 속도")]
        [SerializeField, Range(0.5f, 2f)] private float _speed = 1f;
        [Tooltip("Esc나 패드 B를 눌러 건너뛰는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _holdSeconds = 1f;

        private Material _material;
        private Material _previousMaterial;
        private bool _cursorVisible;
        private float _elapsed;
        private float _held;
        private float _volume;
        private float _pitch;

        internal bool IsPlaying => _material != null;

        /// <summary>전환 그림과 커서 상태를 보관하고 효과음 설정에 맞춰 추격을 시작한다. overlay에 셰이더를 적용했으면 참을 반환한다.</summary>
        internal bool TryPlay(Image overlay)
        {
            if (_shader == null || !_shader.isSupported || _sound == null || _sound.clip == null) return false;

            _elapsed = _held = 0f;
            _previousMaterial = overlay.material;
            _cursorVisible = Cursor.visible;
            Cursor.visible = false;
            _material = new Material(_shader);
            overlay.material = _material;
            overlay.color = Color.white;

            _volume = _sound.volume;
            _pitch = _sound.pitch;
            _sound.volume = _volume * SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Effects);
            _sound.pitch = _speed;
            _sound.Play();
            return true;
        }

        /// <summary>효과음 위치와 누른 시간을 그림에 전달한다. 실제 경과 시간과 건너뛰기 입력을 사용해 재생이 끝났으면 참을 반환한다.</summary>
        internal bool Advance()
        {
            float dt = Time.unscaledDeltaTime;
            _held = GameInputManager.SkipHeld ? _held + dt : 0f;
            _elapsed = _sound.isPlaying && _sound.time > 0f ? _sound.time : _elapsed + dt * _speed;
            _material.SetFloat(_secondsId, _elapsed);
            _material.SetFloat(_holdId, Mathf.Clamp01(_held / _holdSeconds));
            return _elapsed >= _sound.clip.length || _held >= _holdSeconds;
        }

        /// <summary>재생 중인 효과음을 끄고 시작 전 커서와 소리 설정을 복구한다. overlay를 원래 재질의 검은 전환 화면으로 되돌린다.</summary>
        internal void Stop(Image overlay)
        {
            if (!IsPlaying) return;
            _sound.Stop();
            _sound.volume = _volume;
            _sound.pitch = _pitch;
            Cursor.visible = _cursorVisible;
            overlay.material = _previousMaterial;
            overlay.color = Color.black;
            UnityEngine.Object.Destroy(_material);
            _material = null;
        }
    }
}
