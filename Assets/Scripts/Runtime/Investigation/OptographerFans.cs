using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>옵토그래퍼 기판에 달린 두 냉각 팬을 각자의 허브 축으로 구동한다.</summary>
    [Serializable]
    internal sealed class OptographerFans
    {
        [Header("냉각 팬")]
        [SerializeField] private Transform _wing1;
        [SerializeField] private Transform _wing2;
        [SerializeField, Tooltip("분당 회전 수. 음수는 역회전합니다.")] private float _wing1Rpm = 96f;
        [SerializeField, Tooltip("분당 회전 수. 음수는 역회전합니다.")] private float _wing2Rpm = 72f;
        [SerializeField, Min(.01f)] private float _spinUpSeconds = .65f;
        [SerializeField, Min(.01f)] private float _coastSeconds = 1.5f;
        private float _speed;

        /// <summary>장비 사용 여부 powered와 경과 시간 deltaTime에 따라 속도를 바꾸고 두 팬의 로컬 회전에 반영한다.</summary>
        internal void Advance(bool powered, float deltaTime)
        {
            if (!powered && _speed == 0f) return;
            float duration = powered ? _spinUpSeconds : _coastSeconds;
            _speed = Mathf.MoveTowards(_speed, powered ? 1f : 0f, deltaTime / duration);
            float degreesPerRpm = 360f / 60f * deltaTime * _speed;
            if (_wing1) _wing1.Rotate(Vector3.forward, _wing1Rpm * degreesPerRpm, Space.Self);
            if (_wing2) _wing2.Rotate(Vector3.forward, _wing2Rpm * degreesPerRpm, Space.Self);
        }
    }
}
