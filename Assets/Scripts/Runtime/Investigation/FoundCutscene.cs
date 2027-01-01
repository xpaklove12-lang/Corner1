using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

using static EyeMaze.FacilityEquipment;

namespace EyeMaze
{
    /// <summary>
    /// 지도에서 수사관을 보낸 뒤 보고가 올 때 화면을 덮고 재생하는 짧은 캠코더 영상. 시신을 찾은 장면과 헛걸음 장면이 같이 쓴다.
    /// 화면을 어둡게 한 뒤 고른 장소의 영상을 보이고, 끝나거나 Esc(패드 B)를 누르고 있으면 다시 밝아지며 닫힌다. 건너뛸 수 있는 동안 아이콘을 표시한다.
    /// 장면 동안에는 방에 깔린 소리를 가라앉히고 그 장소의 현장 소리를 낸다.
    /// </summary>
    // 장면에 가려진 방과 컴퓨터보다 먼저 실행해 그쪽의 마우스와 키 입력을 막는다.
    [DefaultExecutionOrder(-100)]
    public class FoundCutscene : MonoBehaviour
    {
        private enum Phase { Idle, Darken, Lead, Show, Tail, Return }

        /// <summary>지도의 장소 번호와 그곳에서 수색하는 영상의 짝</summary>
        [Serializable]
        private sealed class Place
        {
            [Tooltip("지도의 장소 번호(예: B7)")]
            [SerializeField] private string _block;
            // 장소마다 재생할 동영상을 연결하는 칸
            [Tooltip("이 장소에서 재생할 영상. 소리가 없는 파일이며 앞뒤의 검은 화면은 들어 있지 않다")]
            [SerializeField] private VideoClip _video;
            [Tooltip("이 장소의 장면과 함께 들리는 소리. 앞의 검은 화면이 시작될 때 한 번 튼다")]
            [SerializeField] private SoundCue _sound;
            // 장소마다 앞쪽 검은 화면의 길이를 따로 두는 칸
            [Tooltip("이 장소의 앞쪽 검은 화면이 이어지는 시간(초). 그곳에 들어가는 소리가 잦아드는 때까지이며, 소리 파일의 앞부분 길이와 같아야 한다. 0이면 아래의 공통 시간을 쓴다")]
            [SerializeField, Min(0f)] private float _lead;
            // 영상 속 글자의 자리를 연결하는 칸
            [Tooltip("이 영상 속 딱지와 표지판의 글자 자리. 글자가 나오지 않는 영상이면 비워 둔다")]
            [SerializeField] private VideoLetterTrack _letters;

            internal string Block => _block;
            internal VideoClip Video => _video;
            internal SoundCue Sound => _sound;
            internal float Lead => _lead;
            internal VideoLetterTrack Letters => _letters;
        }

        [Header("연결")]
        [Tooltip("장면을 보일 그림 칸. 재생할 때만 보인다")]
        [SerializeField] private RawImage _screen;
        // 고른 장소의 영상을 트는 재생기
        [Tooltip("장소의 영상을 트는 재생기. 영상은 재생할 때 넣으므로 비워 둔다")]
        [SerializeField] private VideoPlayer _player;
        // 글자를 뺀 영상에 지금 언어의 글자를 얹는 것
        [Tooltip("영상 속 딱지와 표지판에 지금 언어의 글자를 얹는 것")]
        [SerializeField] private VideoLetters _letters;
        [Tooltip("장면 전체의 진하기를 바꾸는 묶음")]
        [SerializeField] private CanvasGroup _group;

        [Header("영상")]
        [Tooltip("장소마다 재생할 영상과 소리. 여기에 없는 장소는 화면이 잠깐 어두워졌다 돌아온다")]
        [SerializeField] private Place[] _places;

        [Header("재단 회수기")]
        [SerializeField] private Shader _recoveryShader;
        [SerializeField, Min(.1f)] private float _scanSeconds = 3.6f;
        [SerializeField] private bool _contact;
        private Material _feed;

        [Header("시간 (초)")]
        [Tooltip("장면 전에 화면이 어두워지는 시간")]
        [SerializeField, Min(0.01f)] private float _darkenSeconds = 1.2f;
        // 화면보다 소리가 먼저 사라지게 하는 시간
        [Tooltip("화면이 어두워지는 동안 방에 깔린 소리가 다 사라지는 시간")]
        [SerializeField, Min(0f)] private float _silenceSeconds = 0.9f;
        [Tooltip("장면 앞의 검은 화면이 이어지는 시간. 장소에 따로 정한 시간이 있으면 그 값을 쓴다")]
        [SerializeField, Min(0f)] private float _leadSeconds = 0.9f;
        [Tooltip("장면 뒤의 검은 화면이 이어지는 시간")]
        [SerializeField, Min(0f)] private float _tailSeconds = 0.8f;
        [Tooltip("장면이 끝나거나 건너뛴 뒤 화면이 다시 밝아지는 시간")]
        [SerializeField, Min(0.01f)] private float _returnSeconds = 0.6f;
        [Tooltip("건너뛰려면 Esc나 패드 B를 누르고 있어야 하는 시간")]
        [SerializeField, Min(0.1f)] private float _skipHoldSeconds = 1f;

        [Header("건너뛰기 안내")]
        [SerializeField] private SkipIndicator _hint;

        private Phase _phase;
        // 지금 재생하는 장소. 장소에 맞는 영상이 없으면 비어 있다.
        private Place _place;
        // 지금 단계에 들어온 뒤 지난 시간과 밝아지기 시작할 때의 진하기
        private float _time;
        // 게임 창을 벗어나 있는지 기억하는 값 추가
        private bool _away;
        // 건너뛰기를 끝까지 눌렀는지 기억하는 값 추가. 어두워지는 도중이면 다 어두워진 뒤에 건너뛴다.
        private bool _skipped;
        // 화면이 다 가려진 때를 알릴 곳 추가
        private Action _covered;
        private float _returnFrom;
        // 옵션 창이 열려 영상과 현장 소리를 멈춰 둔 상태인지
        private bool _paused;
        // 게임 창을 벗어난 시간
        private readonly AwayTime _awayTime = new AwayTime();

        /// <summary>화면이 어두워지기 시작한 뒤 다시 다 밝아질 때까지 참이다</summary>
        public bool IsPlaying => _phase != Phase.Idle;

        void Awake()
        {
            if (_recoveryShader != null)
            {
                _feed = new Material(_recoveryShader);
                _feed.SetFloat("_Contact", _contact ? 1f : 0f);
                _screen.material = _feed;
            }
            // 영상이 장면의 시간보다 늦거나 빠르면 재생기가 그 시간에 맞춘다.
            _player.timeReference = VideoTimeReference.ExternalTime;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
        }

        void OnDestroy()
        {
            if (_feed != null) Destroy(_feed);
        }

        private bool HasFeed => _feed != null || _place != null;

        void Update()
        {
            if (_phase == Phase.Idle) return;
            // 게임 창을 벗어난 동안에는 소리가 멈춰 있으므로 그 시간을 장면에 더하지 않는다.
            float dt = _awayTime.DeltaTime();
            bool options = OptionsWindow.BlocksInput;
            // 게임 창을 벗어난 동안에도 장면을 멈춰 둔다. 볼 영상이 없는 장소는 멈추지 않고 보고까지 이어 간다.
            bool hold = options || (_away && HasFeed);
            // 장면이 덮고 있는 동안 뒤의 방과 컴퓨터가 반응하지 않게 매 프레임 입력을 막는다.
            if (!options) OptionsWindow.ConsumeEscape();
            if (hold != _paused)
            {
                // 옵션 창이 뜨는 동안에는 영상과 소리가 흘렀으므로 그 시간만 더하고, 닫힌 순간의 시간은 더하지 않는다.
                if (hold) _time += dt;
                Hold(hold);
                return;
            }
            if (hold) return;
            _time += dt;
            if (HasFeed && _phase != Phase.Return && _hint.ReadHold(dt, _skipHoldSeconds)) _skipped = true;
            if (_skipped && _phase != Phase.Darken && _phase != Phase.Return)
            {
                StopSound();
                Enter(Phase.Return);
            }
            switch (_phase)
            {
                case Phase.Darken:
                    // 눈에 보이는 밝기가 고르게 바뀌게 한다.
                    _group.alpha = 1f - Mathf.GammaToLinearSpace(Mathf.SmoothStep(1f, 0f, _time / _darkenSeconds));
                    if (_time >= _darkenSeconds) Enter(_skipped ? Phase.Return : Phase.Lead);
                    break;
                case Phase.Lead:
                    if (_time >= PlayingLead()) Enter(HasFeed ? Phase.Show : Phase.Return);
                    break;
                case Phase.Show:
                    if (_feed != null)
                    {
                        _feed.SetFloat("_Progress", Mathf.Clamp01(_time / _scanSeconds));
                        if (_time >= _scanSeconds) Enter(Phase.Tail);
                        break;
                    }
                    ShowVideo();
                    // 장소마다 영상 길이가 달라 그 장소의 영상이 끝날 때까지 보인다.
                    if (_time >= _place.Video.length) Enter(Phase.Tail);
                    break;
                case Phase.Tail:
                    if (_time >= _tailSeconds) Enter(Phase.Return);
                    break;
                case Phase.Return:
                    // 밝아질 때도 눈에 보이는 밝기가 고르게 바뀌게 한다.
                    _group.alpha = 1f - Mathf.GammaToLinearSpace(Mathf.SmoothStep(Mathf.LinearToGammaSpace(1f - _returnFrom), 1f, _time / _returnSeconds));
                    if (_time >= _returnSeconds) Stop();
                    break;
            }
        }

        // 게임은 뒤에서도 흐르므로 창을 벗어났는지 따로 받아 장면만 멈춘다.
        void OnApplicationFocus(bool focused) => _away = !focused;

        void OnApplicationPause(bool paused)
        {
            _awayTime.SetPaused(paused);
            // 게임 창을 벗어나면 영상이 멈추므로 돌아왔을 때 다시 튼다.
            if (!paused && _phase == Phase.Show && !_paused && _place != null) _player.Play();
        }

        void OnDisable()
        {
            if (_phase == Phase.Idle) return;
            // 장면 도중 씬을 나가도 현장 소리가 다음 화면까지 이어지지 않게 한다.
            StopSound();
            GameSound.HushLoops(1f, _returnSeconds);
        }

        /// <summary>설비 정보가 없는 장소 block의 장면을 재생하고 화면이 다 가려지면 covered를 한 번 부른다.</summary>
        public void Play(string block, Action covered = null) => PlayRoom(block, None, covered);

        /// <summary>방의 설비 equipment에 각 항목 x, y, z, w가 있는지 회수기 영상에 전달할 네 값으로 반환한다.</summary>
        private static Vector4 Channels(FacilityEquipment equipment, FacilityEquipment x, FacilityEquipment y,
            FacilityEquipment z, FacilityEquipment w) => new Vector4(
                (equipment & x) != None ? 1f : 0f, (equipment & y) != None ? 1f : 0f,
                (equipment & z) != None ? 1f : 0f, (equipment & w) != None ? 1f : 0f);

        /// <summary>
        /// 장소 block의 설비 equipment로 회수기 화면을 준비하거나 장소별 영상을 불러와 재생한다.
        /// 아래 UI의 입력을 막고 화면이 다 가려지면 covered를 한 번 부른다.
        /// </summary>
        internal void PlayRoom(string block, FacilityEquipment equipment, Action covered = null)
        {
            _place = _feed == null ? Array.Find(_places, p => p.Block == block) : null;
            _covered = covered;
            _skipped = false;
            // 화면이 어두워지는 동안 영상을 미리 불러온다. 영상이 없는 장소는 짧아서 건너뛰기 안내도 띄우지 않는다.
            if (_feed != null)
            {
                _feed.SetFloat("_Column", block[0] - 'A');
                _feed.SetFloat("_Row", block[1] - '1');
                _feed.SetVector("_Observation", Channels(equipment, Window, ThreeSeats, AcrossStairs, WaterSupply));
                _feed.SetVector("_Reservoir", Channels(equipment, Pool, Bridge, SubmergedSteps, EmergencyLight));
                _feed.SetVector("_Security", Channels(equipment, MultipleScreens, SingleScreen, ReadingFeed, Live));
                _feed.SetVector("_Barrier", Channels(equipment, MeshDoor, GlassDoor, ColdStorage, Tanks));
                _feed.SetVector("_Archive", Channels(equipment, Archive, ThreeStacks, FreightLift, ExitSign));
                _feed.SetVector("_Placement", Channels(equipment, BlockedBridge, RightTanks, LeftExit, ClosedStairs));
                _feed.SetFloat("_StairPipe", (equipment & LandingWindow) != 0 ? 1f : 0f);
                _feed.SetFloat("_ThirdFloor", (equipment & ThirdFloorLanding) != 0 ? 1f : 0f);
                _feed.SetFloat("_Progress", 0f);
                _hint.Show();
            }
            else if (_place != null)
            {
                _player.clip = _place.Video;
                _letters.Load(_place.Letters);
                _player.Prepare();
                _hint.Show();
            }
            else _hint.gameObject.SetActive(false);
            _paused = false;
            _awayTime.Clear();
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            // 뒤에 가려진 단추나 글 칸이 선택된 채 남아 Enter와 글자를 받지 않게 선택을 푼다.
            EventSystem.current.SetSelectedGameObject(null);
            Enter(Phase.Darken);
        }

        /// <summary>
        /// 단계 next로 넘어가고 지난 시간을 처음으로 되돌린다.
        /// 영상은 장면을 보이는 단계에서 틀고 뒤쪽 검은 화면에서 숨긴다. 도중에 건너뛰면 보이던 화면이 멈춘 채 옅어진다.
        /// 방에 깔린 소리는 어두워질 때 가라앉히고 밝아질 때 되돌리며, 현장 소리는 앞쪽 검은 화면에서 시작한다.
        /// </summary>
        private void Enter(Phase next)
        {
            _phase = next;
            _time = 0f;
            if (next != Phase.Darken)
            {
                // 화면이 다 어두워진 뒤에만 이 단계로 오므로 시계가 넘어가는 모습이 보이지 않는다.
                _covered?.Invoke();
                _covered = null;
            }
            if (next == Phase.Darken) GameSound.HushLoops(0f, _silenceSeconds);
            else if (next == Phase.Lead)
            {
                // 소리 파일에 앞쪽 검은 화면의 시간이 들어 있어 여기서 시작해야 영상과 맞는다.
                if (_feed != null) GameSound.Play(SoundCue.ScopeReset);
                else if (_place != null) GameSound.Play(_place.Sound);
            }
            else if (next == Phase.Show && _feed != null) _screen.enabled = true;
            else if (next == Phase.Show)
            {
                _player.externalReferenceTime = 0;
                _player.Play();
            }
            else if (next == Phase.Tail) _screen.enabled = false;
            else if (next == Phase.Return)
            {
                if (_place != null) _player.Pause();
                _hint.gameObject.SetActive(false);
                _returnFrom = _group.alpha;
                GameSound.HushLoops(1f, _returnSeconds);
            }
        }

        /// <summary>
        /// 옵션 창이 장면을 멈춘 동안 영상과 현장 소리를 그 자리에 멈춰 두고, 닫히면 잇는다.
        /// hold와 _place, _phase를 사용하며, _paused와 영상, 소리의 재생 상태를 바꾼다.
        /// </summary>
        private void Hold(bool hold)
        {
            _paused = hold;
            if (_place != null) GameSound.Hold(_place.Sound, hold);
            if (_phase != Phase.Show || _place == null) return;
            if (hold) _player.Pause();
            else _player.Play();
        }

        /// <summary>
        /// 재생 중인 현장 소리를 줄여 끊는다.
        /// _place를 사용하며, 소리의 재생 상태를 바꾼다.
        /// </summary>
        private void StopSound()
        {
            if (_place != null) GameSound.Stop(_place.Sound);
        }

        /// <summary>
        /// 재생을 끝내고 아래 UI의 입력을 다시 허용한다.
        /// _screen과 _group을 사용해 화면을 숨기고 _player가 불러온 영상을 내려놓으며, _phase를 쉬는 단계로 바꾼다.
        /// </summary>
        private void Stop()
        {
            _phase = Phase.Idle;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _screen.enabled = false;
            if (_place != null) _player.Stop();
        }

        /// <summary>
        /// 지금 재생하는 장소의 앞쪽 검은 화면이 이어지는 시간을 돌려준다.
        /// _place에 시간이 적혀 있으면 그 값을, 없으면 _leadSeconds를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private float PlayingLead()
        {
            return _place != null && _place.Lead > 0f ? _place.Lead : _leadSeconds;
        }

        /// <summary>
        /// 영상을 장면의 시간에 맞추고, 첫 장이 준비되면 화면에 보인다.
        /// _time과 _player를 사용하며, _screen의 그림과 켜짐 상태를 바꾼다.
        /// </summary>
        private void ShowVideo()
        {
            _player.externalReferenceTime = _time;
            // 첫 장이 나오기 전에 켜면 빈 그림이 보이므로 그때까지는 검은 화면을 둔다.
            bool lettered = _place.Letters != null;
            if (_screen.enabled || (lettered ? !_letters.Ready : _player.frame < 0)) return;
            _screen.texture = lettered ? _letters.Picture : _player.texture;
            _screen.enabled = true;
        }

    }
}
