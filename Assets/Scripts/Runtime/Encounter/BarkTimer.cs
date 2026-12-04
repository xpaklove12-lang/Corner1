namespace EyeMaze
{
    /// <summary>
    /// 미로를 움직이는 동안 대화 칸의 한마디가 머무는 시간을 잰다. 글자 수에 비례해 머물고, 다 지나면 지울 때라고 알린다.
    /// </summary>
    public class BarkTimer
    {
        private readonly float _baseSeconds;
        private readonly float _secondsPerChar;
        private float _t;
        private string _text;

        /// <summary>
        /// 시계를 만든다.
        /// baseSeconds(기본으로 머무는 시간)와 secondsPerChar(글자 하나마다 더 머무는 시간)를 사용한다.
        /// </summary>
        public BarkTimer(float baseSeconds, float secondsPerChar)
        {
            _baseSeconds = baseSeconds;
            _secondsPerChar = secondsPerChar;
        }

        /// <summary>
        /// 새 글이 떴을 때 시간을 처음부터 잰다.
        /// text를 사용하며, 재는 글과 남은 시간을 바꾼다.
        /// </summary>
        public void Start(string text)
        {
            _text = text;
            _t = _baseSeconds + _secondsPerChar * text.Length;
        }

        /// <summary>
        /// 떠 있는 글에 한 줄이 더해졌을 때 그 줄 길이만큼 시간을 늘린다.
        /// text(더한 뒤의 글 전체)와 line(더한 줄)을 사용하며, 재는 글과 남은 시간을 바꾼다.
        /// </summary>
        public void Extend(string text, string line)
        {
            _text = text;
            _t += _secondsPerChar * line.Length;
        }

        /// <summary>
        /// 재던 시간을 버린다.
        /// 입력값은 없으며, 재는 글과 남은 시간을 비운다.
        /// </summary>
        public void Stop()
        {
            _t = 0f;
            _text = null;
        }

        /// <summary>
        /// 남은 시간을 줄인다. 대화 칸 글이 바뀌었으면 그 글로 처음부터 다시 잰다.
        /// message(지금 대화 칸 글)와 dt를 사용하며, 시간이 다 지났으면 재는 글을 비우고 true를 반환한다.
        /// </summary>
        public bool Tick(string message, float dt)
        {
            if (message != _text) Start(message);
            _t -= dt;
            if (_t > 0f) return false;
            _text = null;
            return true;
        }
    }
}
