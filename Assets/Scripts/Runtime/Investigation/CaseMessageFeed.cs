using System;
using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>창을 최소화해도 내부망에서 도착하는 메시지를 한 줄씩 원래 대화에 전달한다.</summary>
    public sealed class CaseMessageFeed : MonoBehaviour
    {
        [Header("메시지 수신")]
        [SerializeField] private AudioSource _chime;
        [SerializeField, Min(0f)] private float _firstDelay = .55f;
        [SerializeField, Min(.1f)] private float _interval = .38f;
        [SerializeField, Min(0f)] private float _perCharacter = .026f;
        [SerializeField, Min(.05f)] private float _dotSeconds = .18f;
        private readonly Queue<(string text, Action<string, float> receive, Action complete)> _queue = new();
        private float _due;
        private bool _revealing;

        /// <summary>text를 줄별로 예약해 receive에 본문과 표시 시간을 전달하고 마지막 글자가 나타나면 complete를 호출한다.</summary>
        internal void Enqueue(string text, Action<string, float> receive, Action complete = null)
        {
            if (_queue.Count == 0) _due = Time.unscaledTime + _firstDelay;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                _queue.Enqueue((lines[i], receive, i == lines.Length - 1 ? complete : null));
        }

        /// <summary>입력 안내 label 끝의 점 세 개를 설정한 간격으로 하나씩 표시한다.</summary>
        internal void AnimateDots(TMP_Text label)
        {
            int dots = Mathf.FloorToInt(Time.unscaledTime / _dotSeconds) % 3 + 1;
            label.maxVisibleCharacters = label.text.Length - 3 + dots;
        }

        void Update()
        {
            if (_queue.Count == 0 || Time.unscaledTime < _due) return;
            if (_revealing)
            {
                _revealing = false;
                _due = Time.unscaledTime + _interval;
                _queue.Dequeue().complete?.Invoke();
                return;
            }
            var message = _queue.Peek();
            float duration = message.text.Length * _perCharacter;
            _due = Time.unscaledTime + duration;
            _revealing = true;
            message.receive(message.text, duration);
            _chime.PlayOneShot(_chime.clip, SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Effects));
        }
    }
}
