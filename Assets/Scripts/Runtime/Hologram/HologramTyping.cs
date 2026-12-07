using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace EyeMaze
{
    // 줄 넘김과 저장 누름을 글자 쓰기와 나누는 누름 종류 추가
    /// <summary>기록 쓰기 누름 한 번이 한 일</summary>
    public enum RecordPress
    {
        /// <summary>누르지 않았다</summary>
        None,
        /// <summary>글자를 썼다</summary>
        Letters,
        /// <summary>글자 없이 줄만 넘겼다</summary>
        LineBreak,
        /// <summary>끝 글자까지 쓴 기록을 저장했다</summary>
        Save,
    }

    /// <summary>
    /// 상담 기록을 쓰는 입력을 읽는다. 새로 누른 키와 사람 칸이 아닌 곳을 새로 누른 클릭만 한 번에 정한 글자 수를 쓴다.
    /// 누른 채로 있으면 더 써지지 않고, 앞에 받은 누름에서 정한 간격 안의 누름은 받지 않는다. 줄 끝에서는 한 번 눌러 줄을 넘기고, 끝 글자 뒤에는 한 번 눌러 저장한다.
    /// </summary>
    public class HologramTyping
    {
        private readonly int _charsPerPress;
        // 연타를 조금 늦추는 누름 사이 최소 간격과 마지막으로 받은 누름 시각 추가
        private readonly float _minPressSeconds;
        private float _lastPressAt = float.NegativeInfinity;
        // 줄 끝에 닿은 뒤 다음 누름을 받기까지의 기다림과 받기 시작하는 시각 추가
        private readonly float _returnWaitSeconds;
        private float _returnReadyAt = float.NegativeInfinity;
        // 너무 빨리 들어온 누름 하나를 잡아 두는 시간 여유, 그 끝 시각, 타자 소리의 가장 작은 크기 추가
        private const float HELD_GRACE_SECONDS = 0.1f;
        private float _heldUntil = float.NegativeInfinity;
        private readonly float _minTypeVolume;

        /// <summary>
        /// 한 번 누를 때 써지는 글자 수, 누름 사이 최소 간격, 줄 끝에서의 기다림, 타자 소리의 가장 작은 크기를 받아 만든다.
        /// charsPerPress, minPressSeconds, returnWaitSeconds, minTypeVolume을 사용하며, 같은 값을 필드에 담는다.
        /// </summary>
        public HologramTyping(int charsPerPress, float minPressSeconds, float returnWaitSeconds, float minTypeVolume)
        {
            _minTypeVolume = minTypeVolume;
            _returnWaitSeconds = returnWaitSeconds;
            _charsPerPress = charsPerPress;
            _minPressSeconds = minPressSeconds;
        }

        // 줄 끝 기다림이 지났는지 묻는 프로퍼티 추가
        public bool ReturnReady => Time.unscaledTime >= Mathf.Max(_returnReadyAt, _lastPressAt + _minPressSeconds);

        /// <summary>
        /// 이번 프레임에 새로 누른 쓰기 입력이 있으면 기록을 한 번 누른 만큼 진행하고 그에 맞는 소리를 한 번 낸다.
        /// 최소 간격보다 빨리 들어온 누름은 하나만 잡아 두었다가 간격이 되면 쓴다. 타자 소리는 앞 타자 소리를 끊고 조금씩 다른 크기로 낸다.
        /// 줄 끝과 끝 글자 뒤에서는 정한 시간이 지난 뒤의 누름 한 번으로 줄을 넘기거나 저장 누름을 돌려준다. 그 전의 누름은 소리 없이 넘긴다. 저장 자체는 부른 쪽이 한다.
        /// profile, 키보드, 마우스, overTab(마우스가 사람 칸 위인지)을 사용하며, 쓴 글자 수를 바꾸고 이번 누름이 한 일을 반환한다.
        /// </summary>
        public RecordPress Read(HologramProfile profile, bool overTab)
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool press = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.wasPressedThisFrame || !TypingKey(key.keyCode)) continue;
                    press = true;
                }
            }
            // 검은 띠 클릭은 쓰기로 받지 않도록 16:9 칸 안인지 확인 추가
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !overTab && CameraAspectFit.InFrame(mouse.position.ReadValue())) press = true;
            // 앞에 받은 누름에서 정한 간격 안에 또 누르면 받지 않도록 추가
            float now = Time.unscaledTime;
            bool tooSoon = now - _lastPressAt < _minPressSeconds;
            // 줄 끝과 끝 글자 뒤에서는 잠시 기다린 뒤의 누름만 받는다.
            if (HologramRecordText.WaitingForReturn(profile))
            {
                // 줄 끝에서는 잡아 둔 누름을 버림
                _heldUntil = float.NegativeInfinity;
                if (!press || tooSoon || !ReturnReady) return RecordPress.None;
                _lastPressAt = now;
                if (HologramRecordText.TypedAll(profile))
                {
                    // 남은 타자 소리를 끊고 저장 소리를 냄
                    GameSound.Cut(SoundCue.RecordType);
                    GameSound.Cut(SoundCue.RecordReturn);
                    GameSound.Play(SoundCue.RecordSave);
                    return RecordPress.Save;
                }
                HologramRecordText.Type(profile, _charsPerPress);
                if (HologramRecordText.WaitingForReturn(profile)) _returnReadyAt = now + _returnWaitSeconds;
                GameSound.Play(SoundCue.RecordReturn);
                return RecordPress.LineBreak;
            }
            // 빨리 들어온 누름 하나를 간격이 될 때까지 잡아 두도록 추가. 쓰지 못한 채 오래된 것은 버린다.
            if (press) _heldUntil = now + _minPressSeconds + HELD_GRACE_SECONDS;
            if (now > _heldUntil || tooSoon) return RecordPress.None;
            _heldUntil = float.NegativeInfinity;
            _lastPressAt = now;
            HologramRecordText.Type(profile, _charsPerPress);
            // 이번 누름으로 줄 끝에 닿았으면 연달아 치던 누름이 바로 넘기지 않게 한다.
            if (HologramRecordText.WaitingForReturn(profile)) _returnReadyAt = now + _returnWaitSeconds;
            // 앞 타자 소리의 떼는 딸깍이 박자에 끼지 않게 끊고, 크기를 조금씩 달리해 냄
            GameSound.Cut(SoundCue.RecordType);
            // 줄 넘김 소리도 같은 타자 소리라 함께 끊음
            GameSound.Cut(SoundCue.RecordReturn);
            GameSound.Play(SoundCue.RecordType, Random.Range(_minTypeVolume, 1f));
            return RecordPress.Letters;
        }

        /// <summary>
        /// 키가 쓰기로 치는 키인지 확인한다. 닫는 키, 사람 고르는 키, 보조 키는 치지 않는다.
        /// key를 사용하며, 쓰기로 치면 true를 반환한다.
        /// </summary>
        private static bool TypingKey(Key key)
        {
            switch (key)
            {
                case Key.Escape:
                case Key.LeftArrow:
                case Key.RightArrow:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return false;
                default:
                    return true;
            }
        }
    }
}
