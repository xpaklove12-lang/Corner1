using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 명단을 검색하는 동안 줄이 슬롯처럼 쉴 새 없이 바뀌다가 위에서부터 한 줄씩 결과로 멈추는 연출.
    /// 도는 줄은 흐리게 칠해 아직 결과가 아님을 알리고, 결과가 없으면 모든 줄이 한꺼번에 꺼진다.
    /// </summary>
    [Serializable]
    public class EyeReaderSlots
    {
        [Tooltip("검색을 시작한 뒤 첫 줄이 멈추기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _spinSeconds = 1.2f;
        [Tooltip("도는 동안 줄의 사람이 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _spinInterval = 0.05f;
        [Tooltip("위에서부터 한 줄씩 멈추는 간격(초)")]
        [SerializeField, Min(0f)] private float _stopInterval = 0.14f;
        [Tooltip("마지막 줄이 멈춘 뒤 밝은 채로 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.25f;
        [Tooltip("도는 줄의 글자색")]
        [SerializeField] private Color _spinInk = new Color(0.86f, 0.89f, 0.9f, 0.3f);
        [Tooltip("막 멈춘 줄의 바탕")]
        [SerializeField] private Color _stopBack = new Color(1f, 1f, 1f, 0.16f);
        [Tooltip("막 멈춘 줄의 글자색")]
        [SerializeField] private Color _stopInk = Color.white;

        private EyeReaderRow[] _rows;
        // 도는 동안 줄에 나올 사람들. 결과인 사람은 미리 보이지 않게 뺀다.
        private readonly List<PassengerManifest.Passenger> _deck = new List<PassengerManifest.Passenger>();
        // 위에서부터 멈출 사람들
        private readonly List<PassengerManifest.Passenger> _results = new List<PassengerManifest.Passenger>();
        private int _next;
        private int _stopped;
        private float _time;
        private float _spinTimer;

        /// <summary>결과인 줄이 모두 멈췄는지</summary>
        public bool IsStopped => _time >= _spinSeconds + Mathf.Max(0, _results.Count - 1) * _stopInterval;

        /// <summary>
        /// 줄을 돌리기 시작한다.
        /// manifest(실종자 명단)와 rows(명단의 줄), results(결과인 사람의 명단 번호, 보일 사람이 없으면 빈 목록)를 사용하며, 도는 사람들과 멈출 사람들, 줄의 내용을 바꾼다.
        /// </summary>
        public void Begin(PassengerManifest manifest, EyeReaderRow[] rows, List<int> results)
        {
            _rows = rows;
            _results.Clear();
            foreach (int index in results) _results.Add(manifest.Passengers[index]);
            _deck.Clear();
            foreach (PassengerManifest.Passenger person in manifest.Passengers)
                if (!_results.Contains(person)) _deck.Insert(UnityEngine.Random.Range(0, _deck.Count + 1), person);
            _next = 0;
            _stopped = 0;
            _time = 0f;
            _spinTimer = 0f;
            Deal();
        }

        /// <summary>
        /// 줄을 한 프레임 돌리고, 때가 된 줄은 결과로 멈춘다. 첫 줄이 멈출 때 결과보다 남는 줄은 꺼진다.
        /// dt와 시간, 색 설정을 사용하며, 줄의 내용과 색을 바꾸고 머무는 시간까지 다 지났으면 true를 반환한다.
        /// </summary>
        public bool Tick(float dt)
        {
            _time += dt;
            _spinTimer += dt;
            while (_stopped < _results.Count && _time >= _spinSeconds + _stopped * _stopInterval)
            {
                _rows[_stopped].Show(_results[_stopped], "");
                _stopped++;
                GameSound.Play(SoundCue.Select);
            }
            if (_spinTimer >= _spinInterval)
            {
                _spinTimer = 0f;
                Deal();
            }
            for (int i = 0; i < _rows.Length; i++)
            {
                bool stopped = i < _stopped;
                _rows[i].Paint(stopped ? _stopBack : Color.clear, stopped ? _stopInk : _spinInk);
            }
            return IsStopped && (_results.Count == 0 || _time >= _spinSeconds + (_results.Count - 1) * _stopInterval + _holdSeconds);
        }

        /// <summary>
        /// 아직 멈추지 않은 줄에 다음 사람들을 놓는다. 첫 줄이 멈춘 뒤에는 결과보다 남는 줄을 비운다.
        /// _deck과 _next, _stopped를 사용하며, _next와 줄의 내용을 바꾼다.
        /// </summary>
        private void Deal()
        {
            int spinning = _time >= _spinSeconds ? _results.Count : _rows.Length;
            for (int i = _stopped; i < _rows.Length; i++)
                _rows[i].Show(i < spinning ? _deck[_next++ % _deck.Count] : null, "");
        }
    }
}
