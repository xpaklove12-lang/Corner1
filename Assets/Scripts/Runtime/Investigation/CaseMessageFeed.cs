using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>창을 최소화해도 내부망에서 도착하는 메시지를 한 줄씩 원래 대화에 전달한다.</summary>
    public sealed class CaseMessageFeed : MonoBehaviour
    {
        [Header("메시지 수신")]
        [SerializeField] private AudioSource _chime;
        [SerializeField, Min(.1f)] private float _firstDelay = .7f;
        [SerializeField, Min(.1f)] private float _interval = .78f;
        [SerializeField, Min(0f)] private float _perCharacter = .043f;
        private readonly Queue<(string text, Action<string> receive, Action complete)> _queue = new();
        private float _due;

        /// <summary>text를 발신 단위로 나눠 대기열에 넣는다. 각 줄을 receive로 전달하고 마지막에 complete를 호출한다.</summary>
        internal void Enqueue(string text, Action<string> receive, Action complete = null)
        {
            if (_queue.Count == 0) _due = Time.unscaledTime + _firstDelay;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                _queue.Enqueue((lines[i], receive, i == lines.Length - 1 ? complete : null));
        }

        void Update()
        {
            if (_queue.Count == 0 || Time.unscaledTime < _due) return;
            var message = _queue.Dequeue();
            _due = Time.unscaledTime + _interval + message.text.Length * _perCharacter;
            message.receive(message.text);
            _chime.PlayOneShot(_chime.clip, SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Effects));
            message.complete?.Invoke();
        }
    }
}
