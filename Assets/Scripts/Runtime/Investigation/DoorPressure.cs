using System;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>증거를 제출하는 동안 강연수의 연락과 문밖의 소리를 차례로 낸다. 다 보내 갈수록 화면을 어둡게 하고, 캄캄한 동안 체포하는 소리를 낸 뒤 한서진의 연락이 오면 다시 밝힌다.</summary>
    public sealed class DoorPressure : MonoBehaviour
    {
        // 프레임이 길어도 소리와 정적을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        private enum Phase { None, Coming, Walking, Knocking, Silent, Arrest, Visited, Reported, Brightening }

        [Header("강연수의 연락")]
        [SerializeField] private CaseMessenger _messenger;
        private ArchiveCase _case;

        [Header("가라앉는 방 소리")]
        [Tooltip("사진을 이만큼 보내면 깔리던 소리가 가라앉는다. 1.5이면 둘째 사진을 절반 보냈을 때다")]
        [SerializeField, Min(0f)] private float _hushAfter = 1.3f;
        [Tooltip("가라앉은 뒤 깔리는 소리의 크기 배율")]
        [SerializeField, Range(0f, 1f)] private float _hushLevel = 0.2f;
        [SerializeField, Min(0f)] private float _hushSeconds = 4f;

        [Header("문밖의 소리")]
        [Tooltip("사진을 이만큼 보내면 문 앞으로 오기 시작한다. 1.5이면 둘째 사진을 절반 보냈을 때다")]
        [SerializeField, Min(0f)] private float _comeAfter = 1.3f;
        [Tooltip("문 앞으로 오기 시작한 뒤 발소리가 들리기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _comingDelay = 1f;
        [Tooltip("발소리가 들리기 시작해 첫 노크가 나기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _walkSeconds = 7.5f;
        [Tooltip("노크가 시작되고 다음 노크까지의 시간(초)")]
        [SerializeField, Min(0.5f)] private float _knockGap = 3f;
        [Tooltip("거친 두드림이 시작되고 다음 두드림까지의 시간(초)")]
        [SerializeField, Min(0.5f)] private float _poundGap = 2.6f;
        [Tooltip("첫 노크의 크기 배율. 두드릴 때마다 아래 값만큼 커진다")]
        [SerializeField, Range(0f, 1f)] private float _knockLevel = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _knockRise = 0.1f;
        [Tooltip("첫 거친 두드림의 크기 배율. 두드릴 때마다 아래 값만큼 커진다")]
        [SerializeField, Range(0f, 1f)] private float _poundLevel = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _poundRise = 0.08f;

        [Header("다 보낸 뒤")]
        [SerializeField] private DayTransition _transition;
        [Tooltip("마지막 사진을 이 비율만큼 보내면 화면이 어두워지기 시작하고, 다 보내면 캄캄해진다")]
        [SerializeField, Range(0f, 1f)] private float _darkenFrom;
        [Tooltip("두드림이 끊긴 뒤 사이렌이 들리기까지의 정적(초)")]
        [SerializeField, Min(0f)] private float _silentSeconds = 2f;
        [Tooltip("사이렌이 들리기 시작해 조용한 노크가 나기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _arrestSeconds = 14.5f;
        [Tooltip("조용한 노크 뒤 한서진의 연락을 예약하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _visitSeconds = 1.5f;
        [Tooltip("한서진의 연락을 예약한 뒤 화면이 밝아지기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _reportSeconds = 1.6f;
        [SerializeField, Min(0.01f)] private float _brightSeconds = 2f;
        private Phase _phase;
        private float _left;
        // 지금까지 보낸 사진의 수. 보내는 중인 사진은 보낸 비율만큼 더한다.
        private float _sent;
        private int _knocks;
        private int _pounds;
        private Action _complete;

        /// <summary>연락할 말이 담긴 archive와, 한서진이 문을 두드린 뒤 실행할 complete를 받아 처음 상태로 둔다.</summary>
        internal void Begin(ArchiveCase archive, Action complete)
        {
            _case = archive;
            _complete = complete;
            _phase = Phase.None;
            _knocks = _pounds = 0;
            _sent = -1f;
        }

        /// <summary>보내는 중인 비율까지 더한 사진의 수 sent를 받아, 그 사이에 때가 된 연락을 보내고 방 소리를 가라앉히고 문 앞으로 오기 시작한다. sent를 _sent에 저장한다.</summary>
        internal void NoteSent(float sent)
        {
            foreach (ArchiveCase.PressLine line in _case.PressLines)
                if (Reached(line.After)) _messenger.Press(line.Text);
            if (Reached(_hushAfter)) GameSound.HushLoops(_hushLevel, _hushSeconds);
            if (Reached(_comeAfter)) Enter(Phase.Coming, _comingDelay);
            _sent = sent;

            bool Reached(float after) => after > _sent && after <= sent;
        }

        /// <summary>마지막 사진을 보낸 비율 progress에 맞춰 화면을 점점 어둡게 한다.</summary>
        internal void Darken(float progress) => _transition.Shade(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_darkenFrom, 1f, progress)));

        /// <summary>모든 사진을 다 보내면 두드리는 소리와 깔리던 소리를 바로 끊고 정적을 재기 시작한다.</summary>
        internal void Release()
        {
            GameSound.Cut(SoundCue.DoorSteps);
            GameSound.Cut(SoundCue.DoorKnock);
            GameSound.Cut(SoundCue.DoorPound);
            GameSound.HushLoops(0f, 0f);
            Enter(Phase.Silent, _silentSeconds);
        }

        /// <summary>창 표시와 무관하게 지금 단계의 남은 시간을 줄이고, 다 지나면 다음 소리나 단계로 넘긴다.</summary>
        internal void Tick()
        {
            if (_phase == Phase.None) return;
            _left -= Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (_phase == Phase.Brightening) _transition.Shade(Mathf.Clamp01(_left / _brightSeconds));
            if (_left > 0f) return;
            switch (_phase)
            {
                case Phase.Coming:
                    GameSound.Play(SoundCue.DoorSteps);
                    Enter(Phase.Walking, _walkSeconds);
                    break;
                case Phase.Walking:
                case Phase.Knocking:
                    Knock();
                    break;
                case Phase.Silent:
                    _messenger.DimPartner();
                    GameSound.Play(SoundCue.DoorArrest);
                    Enter(Phase.Arrest, _arrestSeconds);
                    break;
                case Phase.Arrest:
                    GameSound.Play(SoundCue.DoorKnockSoft);
                    Enter(Phase.Visited, _visitSeconds);
                    break;
                case Phase.Visited:
                    _complete();
                    Enter(Phase.Reported, _reportSeconds);
                    break;
                case Phase.Reported:
                    Enter(Phase.Brightening, _brightSeconds);
                    break;
                case Phase.Brightening:
                    _phase = Phase.None;
                    break;
            }
        }

        /// <summary>문을 한 차례 두드리고 다음에는 더 크게 두드리게 한다. 노크할 때의 말을 다 보내면 거칠게 두드린다. 두드린 횟수와 단계의 남은 시간을 바꾼다.</summary>
        private void Knock()
        {
            bool pounding = _knocks >= _case.KnockLines.Length;
            if (pounding) Strike(SoundCue.DoorPound, _poundLevel + _poundRise * _pounds, _case.PoundLines, _pounds++);
            else Strike(SoundCue.DoorKnock, _knockLevel + _knockRise * _knocks, _case.KnockLines, _knocks++);
            Enter(Phase.Knocking, pounding ? _poundGap : _knockGap);
        }

        /// <summary>소리 cue를 크기 level로 내고, 말 lines에서 count번째를 메신저로 보낸다. 말이 모자라면 마지막 말을 되풀이한다.</summary>
        private void Strike(SoundCue cue, float level, LocalizedString[] lines, int count)
        {
            GameSound.Play(cue, Mathf.Min(1f, level));
            _messenger.Press(lines[Mathf.Min(count, lines.Length - 1)]);
        }

        /// <summary>단계를 phase로 바꾸고 그 단계의 남은 시간을 seconds로 정한다.</summary>
        private void Enter(Phase phase, float seconds)
        {
            _phase = phase;
            _left = seconds;
        }
    }
}
