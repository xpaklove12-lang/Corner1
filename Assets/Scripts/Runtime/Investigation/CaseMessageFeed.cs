using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>창을 최소화해도 내부망에서 도착하는 메시지를 한 줄씩 원래 대화에 전달한다.</summary>
    public sealed class CaseMessageFeed : MonoBehaviour
    {
        [Header("메시지 수신")]
        [SerializeField, Min(0f)] private float _firstDelay = .55f;
        [SerializeField, Min(.1f)] private float _interval = .38f;
        [SerializeField, Min(0f)] private float _perCharacter = .026f;
        // 첫 연락이 사진 소리와 겹치지 않게 쉬는 시간 추가
        [Tooltip("기다리던 첫 연락이 도착할 수 있게 된 뒤 첫 줄이 오기까지 쉬는 시간(초). 사진이 나타나는 소리와 알림이 겹치지 않게 한다")]
        [SerializeField, Min(0f)] private float _calmDelay = 1.2f;
        private readonly List<(string contact, string[] lines, Action<string, float> receive, Action complete, Func<bool> canStart)> _queue = new();
        private int _nextLine;
        private float _due;

        [Header("판독 중 수신")]
        [SerializeField] private OptographerStation _station;
        private bool _quiet;
        /// <summary>판독 화면으로 넘어가거나 판독하는 동안이라 소리와 알림 창 없이 받는지 알려 준다</summary>
        internal bool Quiet => _station.Reading;

        /// <summary>contact의 text를 예약하고 canStart가 허용할 때부터 각 줄을 receive로 전달한 뒤 complete를 호출한다.</summary>
        internal void Enqueue(string contact, string text, Action<string, float> receive, Action complete, Func<bool> canStart)
        {
            // 대기 중인 첫 연락 때문에 출동 보고가 멈추지 않게 한다.
            int waiting = canStart == null ? _queue.FindIndex(_nextLine > 0 ? 1 : 0, item => item.canStart != null) : -1;
            if (_queue.Count == 0 || waiting == 0) _due = Time.unscaledTime + _firstDelay;
            _queue.Insert(waiting < 0 ? _queue.Count : waiting, (contact, text.Split('\n'), receive, complete, canStart));
        }

        /// <summary>현재 contact의 메시지를 log에 끝까지 표시하고 아직 전달하지 않은 줄만 대기 없이 수신한다.</summary>
        internal void Reveal(string contact, CaseChatLog log)
        {
            int index = _queue.FindIndex(item => item.contact == contact);
            if (index < 0) return;
            log.FinishTyping();
            if (index > 0 || _nextLine == 0) PlayChime();
            Deliver(index);
        }

        /// <summary>순서 index의 메시지에서 아직 전달하지 않은 줄을 기다림 없이 모두 전달하고 수신을 마친다.</summary>
        private void Deliver(int index)
        {
            var message = _queue[index];
            for (int i = index == 0 ? _nextLine : 0; i < message.lines.Length; i++) message.receive(message.lines[i], 0f);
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

        void LateUpdate()
        {
            // 판독 화면으로 넘어가기 시작하면 울리던 수신음을 줄여 끊는다.
            if (Quiet && !_quiet) GameSound.Stop(SoundCue.ChatArrive);
            _quiet = Quiet;
            if (_queue.Count == 0) return;
            var message = _queue[0];
            if (_nextLine == 0 && message.canStart != null && !message.canStart())
            {
                // 도착할 수 있게 된 때부터 쉬는 시간을 센다.
                _due = Mathf.Max(_due, Time.unscaledTime + _calmDelay);
                return;
            }
            if (!_quiet && Time.unscaledTime < _due) return;
            // 판독하는 동안에는 오고 있던 글을 소리 없이 끝까지 받아 둔다.
            if (_quiet)
            {
                Deliver(0);
                return;
            }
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

        /// <summary>메시지 수신음을 한 번 낸다. 크기는 소리 설정의 신호 음량과 전체·효과음 음량을 따른다.</summary>
        private void PlayChime()
        {
            // 수신음은 소리 설정의 메신저 도착 신호로 낸다.
            GameSound.Play(SoundCue.ChatArrive);
        }
    }
}
