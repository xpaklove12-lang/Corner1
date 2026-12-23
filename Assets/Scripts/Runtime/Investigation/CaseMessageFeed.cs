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
        private readonly List<(string contact, string[] lines, Action<string, float> receive, Action complete)> _queue = new();
        private int _nextLine;
        private float _due;

        /// <summary>contact가 보낸 text를 한 묶음으로 예약하고 각 줄을 receive로 전달한 뒤 complete를 호출한다.</summary>
        internal void Enqueue(string contact, string text, Action<string, float> receive, Action complete)
        {
            if (_queue.Count == 0) _due = Time.unscaledTime + _firstDelay;
            _queue.Add((contact, text.Split('\n'), receive, complete));
        }

        /// <summary>현재 contact의 메시지를 log에 끝까지 표시하고 아직 전달하지 않은 줄만 대기 없이 수신한다.</summary>
        internal void Reveal(string contact, CaseChatLog log)
        {
            int index = _queue.FindIndex(item => item.contact == contact);
            if (index < 0) return;
            var message = _queue[index];
            int first = index == 0 ? _nextLine : 0;
            log.FinishTyping();
            if (first == 0) PlayChime();
            for (int i = first; i < message.lines.Length; i++) message.receive(message.lines[i], 0f);
            Complete(index);
        }

        /// <summary>수신을 마친 index의 메시지를 제거하고 다음 줄의 대기 상태를 정한 뒤 완료 동작을 한 번 실행한다.</summary>
        private void Complete(int index)
        {
            var message = _queue[index];
            _queue.RemoveAt(index);
            if (index == 0)
            {
                _nextLine = 0;
                _due = Time.unscaledTime + _interval;
            }
            message.complete();
        }

        /// <summary>입력 안내 label 끝의 점 세 개를 설정한 간격으로 하나씩 표시한다.</summary>
        internal void AnimateDots(TMP_Text label)
        {
            int dots = Mathf.FloorToInt(Time.unscaledTime / _dotSeconds) % 3 + 1;
            label.maxVisibleCharacters = label.text.Length - 3 + dots;
        }

        void LateUpdate()
        {
            if (_queue.Count == 0 || Time.unscaledTime < _due) return;
            var message = _queue[0];
            if (_nextLine == message.lines.Length)
            {
                Complete(0);
                return;
            }
            string line = message.lines[_nextLine++];
            float duration = line.Length * _perCharacter;
            _due = Time.unscaledTime + duration + (_nextLine < message.lines.Length ? _interval : 0f);
            message.receive(line, duration);
            PlayChime();
        }

        /// <summary>전체 음량과 효과음 설정을 적용해 메시지 수신음을 한 번 재생한다.</summary>
        private void PlayChime()
        {
            _chime.PlayOneShot(_chime.clip, SoundVolume.Get(SoundChannel.Master) * SoundVolume.Get(SoundChannel.Effects));
        }
    }
}
