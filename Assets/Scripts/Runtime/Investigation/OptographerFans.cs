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

        [Header("냉각 팬 소리")]
        [SerializeField, Range(.1f, 1f), Tooltip("팬이 막 돌기 시작할 때와 멈추기 직전의 소리 높낮이 배율. 제 빠르기에서는 1입니다.")] private float _slowPitch = .45f;
        [SerializeField, Min(.1f), Tooltip("팬이 느릴 때 소리가 작아지는 정도. 1이면 빠르기에 비례하고, 클수록 느릴 때 더 작습니다.")] private float _loudnessCurve = 1.6f;

        /// <summary>장비 사용 여부 powered와 경과 시간 deltaTime에 따라 속도를 바꾸고 두 팬의 로컬 회전과 팬 소리의 크기, 높낮이에 반영한다.</summary>
        internal void Advance(bool powered, float deltaTime)
        {
            if (!powered && _speed == 0f) return;
            float duration = powered ? _spinUpSeconds : _coastSeconds;
            _speed = Mathf.MoveTowards(_speed, powered ? 1f : 0f, deltaTime / duration);
            float degreesPerRpm = 360f / 60f * deltaTime * _speed;
            if (_wing1) _wing1.Rotate(Vector3.forward, _wing1Rpm * degreesPerRpm, Space.Self);
            if (_wing2) _wing2.Rotate(Vector3.forward, _wing2Rpm * degreesPerRpm, Space.Self);
            InvestigationAmbience.Fan(Mathf.Pow(_speed, _loudnessCurve), Mathf.Lerp(_slowPitch, 1f, _speed));
        }

        /// <summary>회전 갱신이 멈출 때 남아 있는 팬 소리를 끈다. 입력값은 없으며 깔리는 소리를 바꾼다.</summary>
        internal void Silence() => InvestigationAmbience.Fan(0f, 1f);
    }
}
