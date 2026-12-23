using System;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 맞은 이름을 입력했을 때의 짧은 장면. 주변이 어두워지고 눈 아래에 적힌 이름이 동공 속으로 들어가면, 이름을 들은 눈이 열리며 주인의 마지막 순간이 눈 안의 시야와 목소리, 눈 아래의 글로 나온다.
    /// 동공이 크게 열린 채 멎으면 초록 불이 들어와 이름이 맞았다고 알리고, 주변이 다시 밝아진다. 누르면 남은 장면을 건너뛴다.
    /// 어두운 정도와 다가가는 정도, 눈의 불빛은 판독기에 알려 주고, 동공과 글은 직접 움직인다.
    /// </summary>
    public class NameFoundMoment : MonoBehaviour
    {
        /// <summary>장면이 어디까지 왔는지</summary>
        private enum Step { None, Hush, Name, Sink, Hear, Last, Still, Confirm, Leave }

        /// <summary>감정 하나의 동공 움직임. 크기는 원래 동공이 1이고, 시선은 홍채 반지름이 1이다</summary>
        [Serializable]
        private class Motion
        {
            [Tooltip("마지막 순간이 시작될 때의 동공 크기")]
            [SerializeField, Range(0.3f, 2.2f)] private float _fromSize = 0.6f;
            [Tooltip("마지막 순간이 끝날 때의 동공 크기")]
            [SerializeField, Range(0.3f, 2.2f)] private float _toSize = 0.6f;
            [Tooltip("동공 크기가 떨리는 폭")]
            [SerializeField, Range(0f, 0.3f)] private float _tremble = 0.05f;
            [Tooltip("1초에 떨리는 횟수")]
            [SerializeField, Min(0f)] private float _trembleRate = 9f;
            [Tooltip("시선이 가운데에서 벗어나는 거리")]
            [SerializeField, Range(0f, 0.3f)] private float _look;
            [Tooltip("1초에 시선이 바뀌는 횟수. 0이면 한곳만 본다")]
            [SerializeField, Min(0f)] private float _lookRate;
            [Tooltip("켜면 시선이 여기저기로 튀고, 끄면 좌우로 천천히 흔들린다")]
            [SerializeField] private bool _darts;

            public float FromSize => _fromSize;
            public float ToSize => _toSize;
            public float Tremble => _tremble;
            public float TrembleRate => _trembleRate;
            public float Look => _look;
            public float LookRate => _lookRate;
            public bool Darts => _darts;
        }

        [Header("연결")]
        [Tooltip("이 장면이 나오는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("눈 아래에 나오는 상황 글")]
        [SerializeField] private TMP_Text _sceneLine;
        [Tooltip("눈 안에서 떠오르는 마음의 소리. 부모의 가운데가 눈의 가운데다")]
        [SerializeField] private TMP_Text _thoughtLine;
        [Tooltip("눈 아래에 적혔다가 동공으로 들어가는 주인 이름.")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("눈 안에 펼쳐지는 죽기 직전의 시야. 시야 그림이 있는 눈에서만 나온다")]
        [SerializeField] private LastSight _sight;
        [Tooltip("동공이 움직이는 기계눈 재질 (EyePupil)")]
        [SerializeField] private Material _pupilMaterial;

        [Header("시간 (초)")]
        [Tooltip("주변이 어두워지며 눈으로 다가가는 시간")]
        [SerializeField, Min(0.05f)] private float _hushSeconds = 0.7f;
        [Tooltip("이름이 한 글자 적히는 간격")]
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.16f;
        [Tooltip("이름이 다 적히고 눈으로 들어가기까지의 시간")]
        [SerializeField, Min(0f)] private float _nameRestSeconds = 0.4f;
        [Tooltip("이름이 동공 속으로 들어가는 시간")]
        [SerializeField, Min(0.05f)] private float _sinkSeconds = 0.8f;
        [Tooltip("이름을 들은 듯 동공이 오므라들고 머무는 시간")]
        [SerializeField, Min(0.05f)] private float _hearSeconds = 0.45f;
        [Tooltip("오므라든 동공이 열리는 시간. 마음의 소리도 이때부터 떠오른다")]
        [SerializeField, Min(0.05f)] private float _openSeconds = 0.7f;
        [Tooltip("열린 동공이 감정대로 움직이기까지의 시간")]
        [SerializeField, Min(0.05f)] private float _calmSeconds = 0.8f;
        [Tooltip("상황 글과 마음의 소리가 나와 있는 시간")]
        [SerializeField, Min(0.1f)] private float _lastSeconds = 4.8f;
        [Tooltip("마음의 소리가 나오고 상황 글이 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _sceneDelay = 1.5f;
        [Tooltip("상황 글이 나타나는 시간")]
        [SerializeField, Min(0.05f)] private float _textSeconds = 0.5f;
        [Tooltip("상황 글이 여러 줄인 마지막 순간(죽기 전 기억)에서 한 줄이 머무는 시간. 줄은 같은 자리에서 하나씩 바뀌어 나오고, 줄이 다 나온 뒤에 마음의 소리가 나온다")]
        [SerializeField, Min(0.05f)] private float _sceneLineSeconds = 2.5f;
        [Tooltip("동공이 열린 뒤 죽기 직전의 시야가 눈을 가득 채우기까지의 시간. 그동안 눈으로 끝까지 다가간다")]
        [SerializeField, Min(0.05f)] private float _sightOpenSeconds = 0.9f;
        [Tooltip("마지막 순간이 끝나고 시야가 깜깜해지는 시간. 그 뒤 어둠이 열린 동공으로 줄어든다")]
        [SerializeField, Min(0.05f)] private float _sightFadeSeconds = 0.9f;
        [Tooltip("동공이 열리며 불빛과 글이 꺼지는 시간")]
        [SerializeField, Min(0.05f)] private float _stillSeconds = 1.3f;
        [Tooltip("초록 불이 들어오고 이름이 맞았다는 글이 나와 있는 시간")]
        [SerializeField, Min(0.05f)] private float _confirmSeconds = 1.1f;
        [Tooltip("글이 사라지며 주변이 밝아지고 눈에서 물러나는 시간")]
        [SerializeField, Min(0.05f)] private float _leaveSeconds = 0.7f;

        [Header("마음의 소리")]
        [Tooltip("목소리가 눈 가운데에서 떠올라 다 드러나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _emergeSeconds = 1f;
        [Tooltip("떠 있는 동안 위아래로 출렁이는 폭")]
        [SerializeField, Min(0f)] private float _bob = 3f;
        [Tooltip("떠 있는 동안 진하기가 일렁이는 폭")]
        [SerializeField, Range(0f, 1f)] private float _shimmer = 0.15f;
        [Tooltip("목소리가 잘 보이도록 낮추는 홍채 불빛의 비율. 1이면 낮추지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _voiceFire = 0.35f;

        [Tooltip("목소리가 떠 있는 동안 죽기 직전의 시야의 밝기. 1이면 어두워지지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _voiceSight = 0.3f;

        [Header("화면")]
        [Tooltip("눈으로 다가가는 정도. 1이면 미로로 들어갈 때만큼 다가간다. 죽기 직전의 시야가 펼쳐진 동안에는 1까지 다가간다")]
        [SerializeField, Range(0f, 1f)] private float _zoom = 0.7f;
        [Tooltip("눈 둘레의 기계를 가리는 어둠의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _shade = 0.93f;
        [Tooltip("홍채에 일렁이는 불빛의 색")]
        [SerializeField] private Color _fireColor = new Color(1f, 0.42f, 0.1f);
        [Tooltip("불빛이 약해질 때의 비율. 1이면 일렁이지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _fireLow = 0.35f;
        [Tooltip("불빛이 일렁이는 빠르기")]
        [SerializeField, Min(0f)] private float _fireRate = 3.2f;

        [Header("동공")]
        [Tooltip("이름을 들었을 때 오므라든 크기")]
        [SerializeField, Range(0.3f, 1f)] private float _hearSize = 0.45f;
        [Tooltip("마음의 소리가 나오며 열릴 때의 크기")]
        [SerializeField, Range(0.5f, 2.2f)] private float _openSize = 1.6f;
        [Tooltip("다 들어갔을 때 이름의 크기 (처음 크기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _sunkScale = 0.2f;
        [Tooltip("멎은 뒤의 크기. 이름을 찾은 눈은 그 뒤로도 이 크기다")]
        [SerializeField, Range(1f, 2.5f)] private float _stillSize = 2.1f;
        [Tooltip("시선이 옮겨 가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lookSeconds = 0.06f;
        [Tooltip("한곳만 볼 때 보는 쪽")]
        [SerializeField] private Vector2 _waitDirection = new Vector2(0.8f, 0.6f);
        [SerializeField] private Motion _endure = new Motion();
        [SerializeField] private Motion _wait = new Motion();
        [SerializeField] private Motion _fear = new Motion();
        [SerializeField] private Motion _longing = new Motion();

        [Header("소리")]
        [Tooltip("주변이 어두워질 때")]
        [SerializeField] private SoundCue _hushSound = SoundCue.DeadSwitch;
        [Tooltip("이름을 들은 듯 동공이 오므라들 때")]
        [SerializeField] private SoundCue _hearSound = SoundCue.EyeTwitch;
        [Tooltip("초록 불이 들어올 때")]
        [SerializeField] private SoundCue _confirmSound = SoundCue.RecordSave;

        private Step _step = Step.None;
        // 지금 단계가 시작된 뒤의 시간
        private float _time;
        // 마지막 순간 상황 글의 줄들과 그 수, 지금 보이는 줄
        private string[] _sceneLines = new string[0];
        private int _sceneLineCount = 1;
        private int _shownSceneLine = -1;
        private EyeSocket _eye;
        private string _owner = "";
        // 이름 없이 죽기 전 기억만 보이는 장면인지와, 이번 장면에서 죽기 전 기억을 보일지
        private bool _memoryOnly;
        private bool _showsMemory = true;
        // 이름을 입력한 클릭으로 바로 건너뛰지 않도록 기억하는 시작 프레임
        private int _startFrame;
        private float _size = 1f;
        private Vector2 _look;
        private Vector2 _lookVelocity;
        private float _dark;
        private float _near;
        private float _fire;
        // 단계가 바뀔 때의 동공 크기와 어두운 정도, 다가간 정도
        private float _sizeFrom = 1f;
        private float _darkFrom;
        private float _nearFrom;
        // 이름이 적히는 자리. 눈의 가운데가 원점이다.
        private Vector2 _nameHome;

        void Start()
        {
            _nameHome = _nameLine.rectTransform.anchoredPosition;
            HideLines();
            // 미로에 다녀온 뒤에도 이름을 찾은 눈은 멎은 모습 그대로 둔다.
            for (int i = 0; i < _reader.SocketCount; i++)
                if (EyeReaderProgress.OwnerOf(i).Length > 0) Settle(_reader.SocketAt(i));
        }

        void Update()
        {
            if (_step == Step.None) return;
            if (_step < Step.Confirm && SkipPressed()) Skip();
            _time += Time.deltaTime;
            switch (_step)
            {
                case Step.Hush: TickHush(); break;
                case Step.Name: TickName(); break;
                case Step.Sink: TickSink(); break;
                case Step.Hear: TickHear(); break;
                case Step.Last: TickLast(); break;
                case Step.Still: TickStill(); break;
                case Step.Confirm: TickConfirm(); break;
                case Step.Leave: TickLeave(); break;
            }
            if (_step == Step.None) return;
            _look = Vector2.SmoothDamp(_look, LookTarget(), ref _lookVelocity, _lookSeconds, Mathf.Infinity, Time.deltaTime);
            Color glow = _fireColor;
            glow.a = _fire;
            _eye.ShowPupil(_pupilMaterial, _size, _look, glow);
            _reader.SetRevealLook(_near, _dark, _step >= Step.Confirm);
        }

        /// <summary>
        /// 이름을 찾은 순간의 장면을 시작한다.
        /// eye(이름을 찾은 눈), owner(주인의 원래 이름), showsMemory(죽기 전 기억도 보일지)를 사용하며, 장면의 상태와 눈 아래의 글을 바꾼다.
        /// </summary>
        public void Begin(EyeSocket eye, string owner, bool showsMemory)
        {
            _memoryOnly = false;
            _showsMemory = showsMemory;
            Open(eye, owner);
        }

        /// <summary>
        /// 이름을 맞히기 전에 죽기 전 기억만 보이는 장면을 시작한다. 이름과 초록 불은 나오지 않고, 끝나면 동공이 원래 크기로 돌아온다.
        /// eye(기억을 볼 눈)를 사용하며, 장면의 상태와 눈 아래의 글을 바꾼다.
        /// </summary>
        public void BeginMemory(EyeSocket eye)
        {
            _memoryOnly = true;
            _showsMemory = true;
            Open(eye, "");
        }

        /// <summary>
        /// 장면을 처음 상태로 두고 주변을 어둡게 하기 시작한다.
        /// eye와 owner(이름 없는 장면이면 빈 글)를 사용하며, 장면의 상태와 눈 아래의 글, 시야 그림을 바꾼다.
        /// </summary>
        private void Open(EyeSocket eye, string owner)
        {
            _eye = eye;
            _owner = owner;
            _startFrame = Time.frameCount;
            _size = 1f;
            _look = Vector2.zero;
            _lookVelocity = Vector2.zero;
            _dark = 0f;
            _near = 0f;
            _fire = 0f;
            _sceneLine.text = Strings.Scene(eye.LastScene);
            _sceneLines = _sceneLine.text.Split('\n');
            _sceneLineCount = Mathf.Max(1, _sceneLines.Length);
            _shownSceneLine = -1;
            _thoughtLine.text = Strings.Scene(eye.LastThought);
            _sight.Prepare(_showsMemory ? eye.LastViews : new Texture2D[0]);
            HideLines();
            GameSound.Play(_hushSound);
            Enter(Step.Hush);
        }

        /// <summary>
        /// 다음 단계로 넘어간다.
        /// step과 지금의 동공 크기, 어두운 정도, 다가간 정도를 사용하며, _step과 _time, 단계가 바뀔 때의 값들을 바꾼다.
        /// </summary>
        private void Enter(Step step)
        {
            _step = step;
            _time = 0f;
            _sizeFrom = _size;
            _darkFrom = _dark;
            _nearFrom = _near;
        }

        /// <summary>
        /// 주변을 어둡게 하며 눈으로 다가간다.
        /// _time과 _hushSeconds, _memoryOnly를 사용하며, 어두운 정도와 다가간 정도를 바꾸고 끝나면 이름을 적거나, 이름이 없는 장면이면 바로 동공을 오므린다.
        /// </summary>
        private void TickHush()
        {
            float part = Mathf.Clamp01(_time / _hushSeconds);
            _dark = _shade * part;
            _near = _zoom * part;
            if (part < 1f) return;
            if (_memoryOnly)
            {
                GameSound.Play(_hearSound);
                Enter(Step.Hear);
                return;
            }
            _nameLine.text = Strings.Name(_owner);
            _nameLine.maxVisibleCharacters = 0;
            _nameLine.alpha = 1f;
            PlaceName(0f);
            Enter(Step.Name);
        }

        /// <summary>
        /// 눈 아래에 주인의 이름을 한 글자씩 적고, 다 적으면 잠시 머문 뒤 눈으로 들여보낸다.
        /// _time과 _letterSeconds, _nameRestSeconds를 사용하며, 이름 글에 보이는 글자 수와 장면의 단계를 바꾼다.
        /// </summary>
        private void TickName()
        {
            int length = Strings.Name(_owner).Length;
            _nameLine.maxVisibleCharacters = Mathf.Min(length, Mathf.FloorToInt(_time / _letterSeconds));
            if (_time >= length * _letterSeconds + _nameRestSeconds) Enter(Step.Sink);
        }

        /// <summary>
        /// 이름을 동공 속으로 빨려 들게 한다. 갈수록 빨라지고 작아지며, 동공에 닿을 즈음 사라진다.
        /// _time과 _sinkSeconds를 사용하며, 이름 글의 자리와 크기, 진하기를 바꾸고 끝나면 눈이 이름을 듣는다.
        /// </summary>
        private void TickSink()
        {
            float part = Mathf.Clamp01(_time / _sinkSeconds);
            PlaceName(part * part);
            _nameLine.alpha = 1f - Mathf.InverseLerp(0.75f, 1f, part);
            if (part < 1f) return;
            GameSound.Play(_hearSound);
            Enter(Step.Hear);
        }

        /// <summary>
        /// 이름 글을 적히는 자리와 눈 가운데 사이에 둔다.
        /// 들어간 정도 sunk(0~1)와 _nameHome, _sunkScale을 사용하며, 이름 글의 자리와 크기를 바꾼다.
        /// </summary>
        private void PlaceName(float sunk)
        {
            _nameLine.rectTransform.anchoredPosition = Vector2.Lerp(_nameHome, Vector2.zero, sunk);
            _nameLine.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _sunkScale, sunk);
        }

        /// <summary>
        /// 이름을 들은 듯 동공을 빠르게 오므린다.
        /// _time과 _hearSeconds, _hearSize, _showsMemory를 사용하며, 동공 크기를 바꾸고 끝나면 죽기 전 기억으로, 기억을 이미 봤으면 동공이 멎는 단계로 넘어간다.
        /// </summary>
        private void TickHear()
        {
            float part = Mathf.Clamp01(_time / _hearSeconds);
            // 앞쪽에서 거의 다 오므라들고 나머지 시간은 멈춰 있다.
            _size = Mathf.Lerp(_sizeFrom, _hearSize, 1f - Mathf.Pow(1f - part, 5f));
            if (part >= 1f) Enter(_showsMemory ? Step.Last : Step.Still);
        }

        /// <summary>
        /// 오므라든 동공을 열며 눈 안에서 마음의 소리를 띄우고, 이어 눈 아래에 상황 글을 보인다. 시야가 있는 눈은 동공에서 시야가 먼저 펼쳐진다. 홍채에는 불빛이 일렁이고, 다 열린 동공은 감정대로 움직인다.
        /// _time과 글이 나오는 시간들, 눈의 감정을 사용하며, 불빛과 글의 진하기, 목소리의 자리, 동공 크기를 바꾸고 끝나면 다음 단계로 넘어간다.
        /// </summary>
        private void TickLast()
        {
            Motion motion = MotionOf(_eye.Feeling);
            float part = Mathf.Clamp01(_time / LastDuration);
            float flicker = Mathf.Lerp(_fireLow, 1f, Mathf.PerlinNoise(_time * _fireRate, 0.37f));
            float emerge = Mathf.SmoothStep(0f, 1f, (_time - VoiceStart) / _emergeSeconds);
            _fire = flicker * Mathf.Clamp01(_time / _textSeconds) * Mathf.Lerp(1f, _voiceFire, emerge);
            if (ShowsLinesFirst) RevealSceneLines();
            else _sceneLine.alpha = Mathf.Clamp01((_time - _sceneDelay) / _textSeconds);
            PlaceVoice(emerge);
            float target = Mathf.Lerp(motion.FromSize, motion.ToSize, Mathf.SmoothStep(0f, 1f, part));
            float tremble = motion.Tremble * _eye.FeelingStrength * (Mathf.PerlinNoise(_time * motion.TrembleRate, 7.1f) * 2f - 1f);
            float opened = Mathf.Lerp(_sizeFrom, _openSize, Mathf.SmoothStep(0f, 1f, _time / _openSeconds));
            float calm = Mathf.SmoothStep(0f, 1f, (_time - _openSeconds) / _calmSeconds);
            _size = Mathf.Lerp(opened, target + tremble, calm);
            if (_sight.HasViews && _time >= _openSeconds) ShowSight(emerge);
            if (part >= 1f) Enter(Step.Still);
        }

        /// <summary>
        /// 죽기 직전의 시야를 동공에서부터 펼치며 눈으로 끝까지 다가간다. 줄이 바뀔 때마다 눈을 감았다 뜨듯 어두워졌다 밝아지고, 마음의 소리가 떠오르면 어두워진다.
        /// 목소리가 나온 정도 emerge(0~1)와 _time, 시야의 시간과 밝기 설정을 사용하며, 시야 그림과 다가간 정도, 둘레의 어둠을 바꾼다.
        /// </summary>
        private void ShowSight(float emerge)
        {
            float open = Mathf.SmoothStep(0f, 1f, (_time - _openSeconds) / _sightOpenSeconds);
            _near = Mathf.Lerp(_zoom, 1f, open);
            _dark = Mathf.Lerp(_shade, 1f, open);
            int line = SceneLineAt(_time);
            // 첫 그림은 펼쳐지며 이미 보이므로 글과 함께 다시 밝아지지 않는다.
            float light = line == 0 && _time < LinesStart + _textSeconds ? 1f : SceneLineAlpha(line);
            _sight.Show(open, line, light * Mathf.Lerp(1f, _voiceSight, emerge), _size);
        }

        /// <summary>상황 글이 나오기 시작하는 때. 시야가 있는 눈은 시야가 다 펼쳐진 뒤다</summary>
        private float LinesStart => _sight.HasViews ? _openSeconds + _sightOpenSeconds : 0f;

        /// <summary>상황 글을 다 보인 뒤에 마음의 소리를 띄울지. 줄이 여럿이거나 시야가 있는 눈이다</summary>
        private bool ShowsLinesFirst => _sceneLineCount > 1 || _sight.HasViews;

        /// <summary>마음의 소리가 떠오르기 시작하는 때. 상황 글을 먼저 보이는 눈이면 줄이 다 나온 뒤다</summary>
        private float VoiceStart => ShowsLinesFirst ? LinesStart + _sceneLineCount * _sceneLineSeconds : 0f;

        /// <summary>상황 글과 마음의 소리가 나와 있는 시간. 상황 글을 먼저 보이는 눈이면 줄이 나오는 만큼 길어진다</summary>
        private float LastDuration => ShowsLinesFirst ? VoiceStart + Mathf.Max(_textSeconds, _lastSeconds - _sceneDelay) : _lastSeconds;

        /// <summary>
        /// 여러 줄인 상황 글을 같은 자리에서 한 줄씩 바꿔 보인다. 줄마다 나타났다가 다음 줄이 나오기 전에 사라지고, 마지막 줄은 남는다. 글 칸의 높이가 한 줄이라 화면 밖으로 나가지 않는다.
        /// _time, _sceneLines, _sceneLineSeconds, _textSeconds를 사용하며, 상황 글의 내용과 진하기, _shownSceneLine을 바꾼다.
        /// </summary>
        private void RevealSceneLines()
        {
            int line = SceneLineAt(_time);
            if (line != _shownSceneLine)
            {
                _shownSceneLine = line;
                _sceneLine.text = _sceneLines[line];
            }
            _sceneLine.alpha = SceneLineAlpha(line);
        }

        /// <summary>
        /// 그때 보일 상황 글의 줄 번호를 구한다.
        /// time(마지막 순간이 시작된 뒤의 시간)과 LinesStart, _sceneLineSeconds를 사용하며, 0부터 세는 줄 번호를 반환한다.
        /// </summary>
        private int SceneLineAt(float time) => Mathf.Clamp(Mathf.FloorToInt((time - LinesStart) / _sceneLineSeconds), 0, _sceneLineCount - 1);

        /// <summary>
        /// 여러 줄인 상황 글에서 그 줄의 지금 진하기를 구한다. 마지막 줄은 사라지지 않는다.
        /// line과 _time, LinesStart, _sceneLineSeconds, _textSeconds를 사용하며, 0~1을 반환한다.
        /// </summary>
        private float SceneLineAlpha(int line)
        {
            float start = LinesStart + line * _sceneLineSeconds;
            float alpha = Mathf.Clamp01((_time - start) / _textSeconds);
            if (line < _sceneLineCount - 1) alpha = Mathf.Min(alpha, Mathf.Clamp01((start + _sceneLineSeconds - _time) / _textSeconds));
            return alpha;
        }

        /// <summary>
        /// 마음의 소리를 눈 가운데에서 떠오르게 하고, 다 나온 뒤에는 천천히 출렁이게 한다.
        /// 나온 정도 emerge(0~1)와 _time, 움직임 설정을 사용하며, 목소리 글의 자리와 크기, 진하기를 바꾼다.
        /// </summary>
        private void PlaceVoice(float emerge)
        {
            _thoughtLine.rectTransform.anchoredPosition = new Vector2(0f, _bob * Mathf.Sin(_time * 1.3f) * emerge);
            _thoughtLine.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, emerge);
            _thoughtLine.alpha = emerge * (1f - _shimmer * (0.5f + 0.5f * Mathf.Sin(_time * 2f)));
        }

        /// <summary>
        /// 동공을 천천히 크게 열어 멎게 하고(이름이 없는 장면이면 원래 크기로 돌리고), 불빛과 글을 끈다. 시야가 펼쳐져 있으면 먼저 깜깜해지고, 그 어둠이 열린 동공으로 줄어들며 조금 물러난다.
        /// _time과 _stillSeconds, _stillSize, _sightFadeSeconds를 사용하며, 동공 크기와 불빛, 글의 진하기, 시야, 다가간 정도를 바꾸고 끝나면 이름이 맞았다고 알리거나, 이름이 없는 장면이면 눈에서 물러난다.
        /// </summary>
        private void TickStill()
        {
            float fade = _sight.HasViews ? _sightFadeSeconds : 0f;
            float part = Mathf.Clamp01((_time - fade) / _stillSeconds);
            float opened = Mathf.SmoothStep(0f, 1f, part);
            _size = Mathf.Lerp(_sizeFrom, RestSize, opened);
            _fire = Mathf.Min(_fire, 1f - part);
            // 글은 동공이 다 열리기 전에 먼저 사라진다. 시야가 있으면 시야와 함께 사라진다.
            float text = 1f - Mathf.Clamp01(_sight.HasViews ? _time / fade : part * 1.6f);
            if (_sight.HasViews)
            {
                _near = Mathf.Lerp(_nearFrom, _zoom, opened);
                _dark = Mathf.Lerp(_darkFrom, _shade, opened);
                _sight.Show(1f - opened, _sceneLineCount - 1, _voiceSight * text, _size);
            }
            _sceneLine.alpha = Mathf.Min(_sceneLine.alpha, text);
            _thoughtLine.alpha = Mathf.Min(_thoughtLine.alpha, text);
            if (part < 1f) return;
            _sight.Hide();
            EndStill();
        }

        /// <summary>장면이 끝났을 때의 동공 크기. 이름을 찾은 눈은 열린 채 멎고, 이름을 모르는 눈은 원래 크기다</summary>
        private float RestSize => _memoryOnly ? 1f : _stillSize;

        /// <summary>
        /// 이름을 찾은 장면이면 초록 불로 알리고, 죽기 전 기억만 보이는 장면이면 바로 눈에서 물러나기 시작한다.
        /// _memoryOnly를 사용하며, 장면의 단계를 바꾼다.
        /// </summary>
        private void EndStill()
        {
            if (_memoryOnly) Enter(Step.Leave);
            else BeginConfirm();
        }

        /// <summary>
        /// 초록 불을 켜 이름이 맞았다고 알린다.
        /// _confirmSound를 사용하며, 장면의 단계를 바꾼다.
        /// </summary>
        private void BeginConfirm()
        {
            GameSound.Play(_confirmSound);
            Enter(Step.Confirm);
        }

        /// <summary>
        /// 초록 불을 잠시 보이고, 끝나면 눈에서 물러나기 시작한다.
        /// _time과 _confirmSeconds를 사용하며, 장면의 단계를 바꾼다.
        /// </summary>
        private void TickConfirm()
        {
            if (_time >= _confirmSeconds) Enter(Step.Leave);
        }

        /// <summary>
        /// 주변을 밝히며 눈에서 물러난다.
        /// _time과 _leaveSeconds를 사용하며, 어두운 정도와 다가간 정도를 바꾸고 끝나면 판독기를 다시 쓸 수 있게 한다.
        /// </summary>
        private void TickLeave()
        {
            float part = Mathf.Clamp01(_time / _leaveSeconds);
            _dark = Mathf.Lerp(_darkFrom, 0f, part);
            _near = Mathf.Lerp(_nearFrom, 0f, part);
            if (part < 1f) return;
            _step = Step.None;
            _eye.ShowPupil(_pupilMaterial, RestSize, Vector2.zero, Color.clear);
            _reader.EndReveal();
        }

        /// <summary>
        /// 남은 장면을 건너뛰고 동공이 멎은 모습에서 이름이 맞았다고 알린다. 이름이 없는 장면이면 바로 물러난다.
        /// RestSize를 사용하며, 동공 크기와 불빛, 글을 바꾸고 다음 단계로 넘어간다.
        /// </summary>
        private void Skip()
        {
            _size = RestSize;
            _fire = 0f;
            HideLines();
            EndStill();
        }

        /// <summary>
        /// 그 눈을 동공이 크게 열린 채 멎은 모습으로 둔다.
        /// eye와 _stillSize를 사용하며, 그 눈의 동공을 바꾼다.
        /// </summary>
        private void Settle(EyeSocket eye) => eye.ShowPupil(_pupilMaterial, _stillSize, Vector2.zero, Color.clear);

        /// <summary>
        /// 지금 시선이 향할 자리를 구한다. 마지막 순간이 아니거나 동공이 열리는 중이면 가운데다.
        /// _time과 눈의 감정을 사용하며, 홍채 반지름이 1인 자리를 반환한다.
        /// </summary>
        private Vector2 LookTarget()
        {
            if (_step != Step.Last || _time < _openSeconds) return Vector2.zero;
            Motion motion = MotionOf(_eye.Feeling);
            float distance = motion.Look * _eye.FeelingStrength;
            if (motion.LookRate <= 0f) return _waitDirection.normalized * distance;
            if (!motion.Darts) return new Vector2(Mathf.Sin(_time * motion.LookRate * 2f * Mathf.PI), 0f) * distance;
            // 정해진 간격마다 다른 쪽을 보도록, 몇 번째 간격인지로 방향을 고른다.
            float angle = Mathf.Floor(_time * motion.LookRate) * 2.4f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        /// <summary>
        /// 감정에 맞는 동공 움직임을 고른다.
        /// feeling을 사용하며, 그 감정의 움직임을 반환한다.
        /// </summary>
        private Motion MotionOf(EyeFeeling feeling)
        {
            switch (feeling)
            {
                case EyeFeeling.Wait: return _wait;
                case EyeFeeling.Fear: return _fear;
                case EyeFeeling.Longing: return _longing;
                default: return _endure;
            }
        }

        /// <summary>
        /// 눈 아래의 글과 눈 안의 목소리, 시야를 모두 감춘다.
        /// 입력값은 없으며, 상황 글과 마음의 소리, 이름 글의 진하기와 시야가 보이는지를 바꾼다.
        /// </summary>
        private void HideLines()
        {
            _sceneLine.alpha = 0f;
            _thoughtLine.alpha = 0f;
            _nameLine.alpha = 0f;
            _sight.Hide();
        }

        /// <summary>
        /// 장면을 건너뛰는 입력을 이번 프레임에 눌렀는지 본다. 이름을 입력한 프레임이거나 다른 창이 열려 있으면 받지 않는다.
        /// 마우스, 키보드, 패드 입력을 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private bool SkipPressed()
        {
            if (Time.frameCount == _startFrame || ModalInput.Blocks(Modal.Encounter | Modal.Call)) return false;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonSouth.wasPressedThisFrame)
                   || AdvanceClick.PressedThisFrame();
        }
    }
}
