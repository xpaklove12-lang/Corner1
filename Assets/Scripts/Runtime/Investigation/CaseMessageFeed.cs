using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>창을 최소화해도 내부망에서 도착하는 메시지를 한 줄씩 원래 대화에 전달한다.</summary>
    public sealed class CaseMessageFeed : MonoBehaviour
    {
        /// <summary>예약한 연락 하나와 지금까지 전달한 줄의 수</summary>
        private sealed class Message
        {
            internal string Contact { get; set; }
            internal string[] Lines { get; set; }
            internal Action<string, float> Receive { get; set; }
            internal Action Complete { get; set; }
            internal Func<bool> CanStart { get; set; }
            internal Func<bool> CanContinue { get; set; }
            /// <summary>다음에 전달할 줄의 순서</summary>
            internal int Next { get; set; }
            internal bool Done => Next == Lines.Length;
            /// <summary>첫 줄이나 그다음 줄을 아직 전달할 수 없는지</summary>
            internal bool Blocked
            {
                get
                {
                    Func<bool> allowed = Next == 0 ? CanStart : CanContinue;
                    return allowed != null && !allowed();
                }
            }
        }

        [Header("메시지 수신")]
        [SerializeField, Min(0f)] private float _firstDelay = .55f;
        [SerializeField, Min(.1f)] private float _interval = .38f;
        [SerializeField, Min(0f)] private float _perCharacter = .026f;
        // 첫 연락이 사진 소리와 겹치지 않게 쉬는 시간 추가
        [Tooltip("기다리던 연락이 도착할 수 있게 되거나 알림으로 온 대화를 연 뒤 다음 줄이 오기까지 쉬는 시간(초). 사진이 나타나는 소리와 알림이 겹치지 않게 한다")]
        [SerializeField, Min(0f)] private float _calmDelay = 1.2f;
        private readonly List<Message> _queue = new();
        private float _due;

        [Header("판독 중 수신")]
        [SerializeField] private OptographerStation _station;
        private bool _quiet;
        /// <summary>판독 화면으로 넘어가거나 판독하는 동안이라 소리와 알림 창 없이 받는지 알려 준다</summary>
        internal bool Quiet => _station.Reading;

        /// <summary>contact의 text를 예약한다. canStart가 허용할 때 첫 줄을, canContinue가 허용하는 동안 나머지 줄을 receive로 전달한 뒤 complete를 호출한다. 두 조건은 없으면 늘 허용한다.</summary>
        internal void Enqueue(string contact, string text, Action<string, float> receive, Action complete, Func<bool> canStart, Func<bool> canContinue)
        {
            if (_queue.Count == 0) _due = Time.unscaledTime + _firstDelay;
            _queue.Add(new Message
            {
                Contact = contact, Lines = text.Split('\n'), Receive = receive, Complete = complete, CanStart = canStart, CanContinue = canContinue
            });
        }

        /// <summary>현재 contact의 메시지를 log에 끝까지 표시하고 아직 전달하지 않은 줄만 대기 없이 수신한다.</summary>
        internal void Reveal(string contact, CaseChatLog log)
        {
            int index = _queue.FindIndex(item => item.Contact == contact);
            if (index < 0) return;
            log.FinishTyping();
            if (index > 0 || _queue[index].Next == 0) PlayChime();
            Deliver(index);
        }

        /// <summary>순서 index의 메시지에서 아직 전달하지 않은 줄을 기다림 없이 모두 전달하고 수신을 마친다.</summary>
        private void Deliver(int index)
        {
            Message message = _queue[index];
            while (!message.Done) message.Receive(message.Lines[message.Next++], 0f);
            Complete(index);
        }

        /// <summary>수신을 마친 index의 메시지를 제거하고 다음 줄의 대기 상태를 정한 뒤 완료 동작을 한 번 실행한다.</summary>
        private void Complete(int index)
        {
            Message message = _queue[index];
            _queue.RemoveAt(index);
            if (index == 0) _due = Time.unscaledTime + _interval;
            message.Complete();
        }

        void LateUpdate()
        {
            // 판독 화면으로 넘어가기 시작하면 울리던 수신음을 줄여 끊는다.
            if (Quiet && !_quiet) GameSound.Stop(SoundCue.ChatArrive);
            _quiet = Quiet;
            if (_queue.Count == 0) return;
            if (_queue[0].Blocked && !SkipBlocked()) return;
            Message message = _queue[0];
            if (!_quiet && Time.unscaledTime < _due) return;
            // 판독하는 동안에는 오고 있던 글을 소리 없이 끝까지 받아 둔다.
            if (_quiet)
            {
                while (!message.Done && !message.Blocked) message.Receive(message.Lines[message.Next++], 0f);
                if (message.Done && !message.Blocked) Complete(0);
                return;
            }
            if (message.Done)
            {
                Complete(0);
                return;
            }
            string line = message.Lines[message.Next++];
            float duration = line.Length * _perCharacter;
            _due = Time.unscaledTime + duration + (message.Done ? 0f : _interval);
            message.Receive(line, duration);
            PlayChime();
        }

        /// <summary>맨 앞의 연락이 기다리는 동안 전달할 수 있는 다른 연락을 _queue의 맨 앞으로 옮기고 참을 반환한다. 없으면 기다리던 연락이 쉬었다 이어지게 _due를 미룬다.</summary>
        private bool SkipBlocked()
        {
            int ready = _queue.FindIndex(item => !item.Blocked);
            if (ready < 0)
            {
                // 전달할 수 있게 된 때부터 쉬는 시간을 센다.
                if (!_queue[0].Done) _due = Mathf.Max(_due, Time.unscaledTime + _calmDelay);
                return false;
            }
            Message message = _queue[ready];
            _queue.RemoveAt(ready);
            _queue.Insert(0, message);
            _due = Time.unscaledTime + _firstDelay;
            return true;
        }

        /// <summary>메시지 수신음을 한 번 낸다. 크기는 소리 설정의 신호 음량과 전체·효과음 음량을 따른다.</summary>
        private void PlayChime()
        {
            // 수신음은 소리 설정의 메신저 도착 신호로 낸다.
            GameSound.Play(SoundCue.ChatArrive);
        }
    }
}
