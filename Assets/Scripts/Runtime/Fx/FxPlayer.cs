using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 렌더러 기능이 한 번에 그릴 화면 효과 하나와 그 재질, 이번 프레임의 양.
    /// </summary>
    public readonly struct FxScreenStep
    {
        public FxScreenEffect Effect { get; }
        public Material Material { get; }
        public float Amount { get; }
        public float Time { get; }
        /// <summary>중심이 있는 효과의 중심 화면 위치</summary>
        public Vector2 Point { get; }
        /// <summary>0 가림 없음, 1 요소 안, 2 요소 밖</summary>
        public int MaskMode { get; }
        /// <summary>UI 요소의 가림판 사각형(화면 비율). MaskRenderers가 없을 때 쓴다</summary>
        public Rect MaskRect { get; }
        /// <summary>그림 요소의 가림판에 실루엣을 그릴 Renderer들</summary>
        public List<Renderer> MaskRenderers { get; }

        /// <summary>
        /// 그릴 효과와 값을 묶는다.
        /// effect, material, amount, time, point, maskMode, maskRect, maskRenderers를 사용하며, 각 값을 정한다.
        /// </summary>
        public FxScreenStep(FxScreenEffect effect, Material material, float amount, float time, Vector2 point, int maskMode, Rect maskRect, List<Renderer> maskRenderers)
        {
            Effect = effect;
            Material = material;
            Amount = amount;
            Time = time;
            Point = point;
            MaskMode = maskMode;
            MaskRect = maskRect;
            MaskRenderers = maskRenderers;
        }
    }

    /// <summary>
    /// 연출 효과를 실제로 재생하는 오브젝트. GameFx가 처음 쓰일 때 만들고 씬이 바뀌어도 남긴다.
    /// 재생 중인 효과의 세기를 실제 시간으로 계산하고, 메인 카메라를 그리기 직전에 카메라 효과를 얹었다가 그린 뒤 되돌리며,
    /// 렌더러 기능에 이번 프레임에 그릴 화면 효과를 넘긴다.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class FxPlayer : MonoBehaviour
    {
        private const float MIN_AMOUNT = 0.0001f;
        private const float PREVIEW_HOLD_SECONDS = 1f;
        private const float LINGER_START_SECONDS = 10f;

        private static FxPlayer _instance;

        [Header("재생")]
        private readonly List<FxPlaying> _plays = new List<FxPlaying>();
        // 이번 틀에 시각이 된 Reset과 소리. 예정 시각 순서로 치려고 모은다.
        private readonly List<DueEvent> _due = new List<DueEvent>();
        // 게임 Reset이 푼 지속 효과와 그 Reset이 걸린 줄. 그 줄을 미리 볼 때 풀리는 모습을 다시 보이는 데 쓴다.
        private readonly Dictionary<FxEffect, string> _releasedByReset = new Dictionary<FxEffect, string>();
        private readonly Dictionary<FxScreenEffect, Material> _materials = new Dictionary<FxScreenEffect, Material>();
        private FxCueTable _table;
        private readonly List<FxElementState> _elements = new List<FxElementState>();
        private bool _previewHold;
        private int _hideThroughFrame = -1;

        [Header("카메라")]
        private Camera _posedCamera;
        private Vector3 _savedPosition;
        private Quaternion _savedRotation;
        private float _savedSize;
        private float _savedFov;

        /// <summary>재생기. 없으면 만든다</summary>
        public static FxPlayer Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("연출 재생 (FxPlayer)");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<FxPlayer>();
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        /// <summary>편집기 미리보기 항목이 남아 있는지. 끝 모습을 남긴 지속 효과와 페이드도 멈추기 전까지 남는다. 앞 줄에서 옮긴 사본과 꺼 둔 효과는 세지 않는다</summary>
        public bool PreviewHolding
        {
            get
            {
                foreach (FxPlaying play in _plays)
                {
                    // 앞 줄에서 옮긴 사본은 게임에도 같은 모습이 남아 있고 꺼 둔 효과는 보이지 않으므로, 이 줄 미리보기를 붙잡지 않게 함
                    if (play.Preview && play.Effect.Enabled && !(play.Lingering && play.ReleasedAt < 0f)) return true;
                }
                return false;
            }
        }

        /// <summary>편집기 미리보기 한 번이 아직 끝나지 않았는지. 끝 모습을 남기는 효과는 끝 모습에 닿으면 끝난 것으로 본다</summary>
        public bool PreviewRunning
        {
            get
            {
                foreach (FxPlaying play in _plays)
                {
                    // 앞 줄에서 옮긴 사본은 이 줄의 Reset이 풀어 돌아가는 동안만 이 줄 미리보기의 길이에 넣는다.
                    // 꺼 둔 효과는 보이지 않으므로 반복을 기다리게 하지 않는다.
                    if (play.Preview && play.Effect.Enabled && !play.Ended && !play.Held && !(play.Lingering && play.ReleasedAt < 0f)) return true;
                }
                return false;
            }
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
            RenderPipelineManager.endContextRendering += OnEndContext;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            RenderPipelineManager.endContextRendering -= OnEndContext;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreCamera();
            RestoreElements();
        }

        void LateUpdate()
        {
            // 지난 프레임에 그리기가 없어 되돌리지 못한 요소가 있으면 먼저 되돌려 원래 값이 쌓이지 않게 한다.
            RestoreElements();
            bool previewing = _previewHold;
            foreach (FxPlaying play in _plays)
            {
                FxEffect effect = play.Effect;
                if (!effect.Enabled || effect.Target != FxTarget.Element || !Visible(play, previewing) || play.Time < effect.Start || ShootingShot) continue;
                Transform target = FxElement.Find(effect.ElementPath);
                if (target == null) continue;
                if (effect is FxCameraEffect move)
                {
                    StateFor(target).AddMove(move, play.Envelope * move.Intensity, play.Time, FxElement.PointToWorld(target, effect.ElementPoint));
                }
                else if (effect is FxScreenEffect screen && screen.ElementByAlpha)
                {
                    StateFor(target).MultiplyAlpha(1f - Mathf.Clamp01(screen.Amount(play.Envelope)));
                }
            }
            foreach (FxElementState state in _elements) state.Apply();
        }

        void OnDestroy()
        {
            foreach (Material material in _materials.Values)
            {
                if (material != null) Destroy(material);
            }
            _materials.Clear();
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            FireDueEvents(now);
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                FxPlaying play = _plays[i];
                play.Time = PlayTime(play, now);
                if (play.Ended) continue;
                // 소리 상자의 소리는 FireDueEvents가 시각 순서로 내고, 여기서는 다 낸 뒤 소리 길이가 지난 상자를 뺀다.
                if (play.Effect is FxSoundEffect sound && !sound.UsesEnvelope)
                {
                    if (SoundDone(play, sound, now)) RemoveAt(i);
                    continue;
                }
                // Reset은 FireDueEvents가 시작 시각 순서로 처리한다.
                if (play.Effect is FxReset) continue;
                // 미리보기에는 다음 줄이 오지 않으므로 Return을 켠 "다음 줄까지" 효과는 끝 모습을 잠깐 보여 준 뒤 내보낸다.
                if (play.Preview && play.Effect.UntilNextLine && !play.Effect.Persists && play.ReleasedAt < 0f)
                {
                    play.ReleasedAt = play.Effect.ReachedAt + PREVIEW_HOLD_SECONDS;
                }
                // 지속 효과는 끝 모습을 잠깐 보여 준 뒤 미리보기 한 번이 끝난 것으로 보되, 멈추기 전까지 그 모습을 남긴다.
                if (play.Preview && play.Effect.Persists && play.ReleasedAt < 0f) play.Held = play.Time >= play.Effect.ReachedAt + PREVIEW_HOLD_SECONDS;
                float outSeconds = play.HasOverride ? play.OutSeconds : play.Effect.EaseOut;
                if (!play.Effect.IsFinished(play.Time, play.ReleasedAt, outSeconds))
                {
                    play.Envelope = play.HasOverride
                        ? play.Effect.Envelope(play.Time, play.ReleasedAt, play.OutSeconds, play.OutEase, play.OutCurve)
                        : play.Effect.Envelope(play.Time, play.ReleasedAt);
                    continue;
                }
                // 끝난 모습을 다음 줄까지 남기는 효과는 지우지 않고 마지막 모습으로 둔다. 미리보기에서는 멈추기 전까지 남긴다.
                if (play.Effect.KeepsEndUntilNextLine && play.ReleasedAt < 0f)
                {
                    play.Ended = true;
                    play.Envelope = 0f;
                    continue;
                }
                RemoveAt(i);
            }
            UpdateMusicDuck();
        }

        /// <summary>
        /// 소리 상자가 할 일을 다 마쳤는지 본다. 낼 소리를 다 내고 마지막 소리부터 상자 길이가 지났거나, 다음 줄이 떠 남은 효과음을 내지 않게 됐으면 마친 것이다.
        /// play, sound, now를 사용하며, 마쳤으면 true를 반환한다.
        /// </summary>
        private static bool SoundDone(FxPlaying play, FxSoundEffect sound, float now)
        {
            if (SoundReleased(play, sound)) return true;
            if (sound.TryGetShot(play.Shots, play.Matched, out _, out _)) return false;
            return SoundTime(play, now) >= play.LastShotAt + sound.Duration;
        }

        /// <summary>
        /// 재생 중인 "대사 동안 음악 줄이기" 상자들의 세기로 음악 음량 배율을 구해 매 프레임 소리 재생기에 넣는다. 여럿이면 가장 많이 줄인 값을 쓴다.
        /// 재생 목록을 사용하며, 소리 재생기의 음악 줄이기 배율을 바꾼다.
        /// </summary>
        private void UpdateMusicDuck()
        {
            float game = 1f;
            float preview = 1f;
            foreach (FxPlaying play in _plays)
            {
                if (!(play.Effect is FxMusic music) || !music.UsesEnvelope || !music.Enabled) continue;
                float duck = music.DuckMultiplier(play.Envelope);
                if (play.Preview) preview = Mathf.Min(preview, duck);
                else game = Mathf.Min(game, duck);
            }
            GameSound.SetMusicDuck(game, preview);
        }

        /// <summary>
        /// 효과음 상자가 "효과에 맞추기"로 고른 같은 줄의 효과를 찾는다.
        /// effect(상자)와 effects(같은 줄의 효과 목록)를 사용하며, 찾으면 그 효과를, 맞추기가 꺼졌거나 없으면 null을 반환한다.
        /// </summary>
        private static FxEffect MatchedEffect(FxEffect effect, IReadOnlyList<FxEffect> effects)
        {
            // 맞출 효과를 찾는 규칙은 효과음 상자 한 곳에 두어 시간 줄 표시와 재생이 같은 효과를 고르게 함
            return effect is FxSfx sfx ? sfx.FindMatched(effects) : null;
        }

        /// <summary>
        /// 장면 바로 가기로 닿은 줄 앞의 지속 화면 효과를 다시 건다. 앞 줄을 실제로 지나왔을 때처럼 다 걸린 모습부터 보이고, 닿은 줄의 효과 아래에 쌓인다.
        /// keepLine(닿은 줄)과 lingering(남아 있어야 할 효과와 그 효과를 건 줄)을 사용하며, 닿은 줄 밖의 지속 화면 효과를 지우고 다시 더한다.
        /// </summary>
        public void RestoreLingering(string keepLine, IReadOnlyList<KeyValuePair<FxEffect, string>> lingering)
        {
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                FxPlaying play = _plays[i];
                if (play.Preview || play.Line == keepLine || !play.Effect.Persists || play.Effect is FxSoundEffect) continue;
                RemoveAt(i);
            }
            int insertAt = _plays.Count;
            for (int i = 0; i < _plays.Count; i++)
            {
                if (_plays[i].Preview || _plays[i].Line != keepLine) continue;
                insertAt = i;
                break;
            }
            foreach (KeyValuePair<FxEffect, string> item in lingering)
            {
                FxCue cue = Table() != null ? Table().Find(item.Value) : null;
                FxEffect matched = cue != null ? MatchedEffect(item.Key, cue.Effects) : null;
                _plays.Insert(insertAt++, new FxPlaying(item.Key, Time.unscaledTime - item.Key.ReachedAt - LINGER_START_SECONDS, false) { Line = item.Value, Matched = matched });
            }
        }

        /// <summary>
        /// 줄 글에 붙은 연출의 켜진 효과들을 지금부터 재생한다.
        /// line과 연출 표를 사용하며, 재생 목록에 더한다.
        /// </summary>
        public void PlayLine(string line)
        {
            // 같은 줄이 다시 뜨거나 적용으로 효과가 바뀌면, 효과 객체가 달라져도 그 줄의 앞 재생과 예약이 남지 않게 줄 글로 지움
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                if (!_plays[i].Preview && _plays[i].Line == line) RemoveAt(i);
            }
            FxCue cue = Table() != null ? Table().Find(line) : null;
            if (cue == null) return;
            foreach (FxEffect effect in cue.Effects)
            {
                if (effect == null || !effect.Enabled) continue;
                _plays.Add(new FxPlaying(effect, Time.unscaledTime, false) { Line = line, Matched = MatchedEffect(effect, cue.Effects) });
            }
        }

        /// <summary>
        /// 줄이나 순간 하나가 건 재생 항목을 모두 지운다. 중간에 끊긴 게임 순간의 연출을 멈출 때 쓴다.
        /// 그 줄의 소리 상자가 이미 낸 소리도 상자마다 정한 잦아드는 시간으로 끈다.
        /// line(줄 글이나 순간 열쇠)을 사용하며, 미리보기가 아닌 그 줄의 항목을 지우고 그 상자들의 게임 쪽 소리를 끈다.
        /// </summary>
        public void StopLine(string line)
        {
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                if (_plays[i].Preview || _plays[i].Line != line) continue;
                // 상자가 낸 소리는 재생 목록에 남지 않으므로 지우기 전에 소리 재생기에서 그 상자 소리를 끈다.
                if (_plays[i].Effect is FxSoundEffect) GameSound.StopBoxSoundsOf(_plays[i].Effect, false);
                RemoveAt(i);
            }
        }

        /// <summary>
        /// 줄이나 순간에 붙인 켜진 게임 이어가기 상자의 시각을 찾는다. 상자가 여럿이면 가장 늦은 시각을 쓴다.
        /// line(줄 글이나 순간 열쇠)과 연출 표를 사용하며, 기다릴 초를 반환한다. 상자가 없으면 0이다.
        /// </summary>
        public float HoldSecondsFor(string line)
        {
            FxCue cue = Table() != null ? Table().Find(line) : null;
            if (cue == null) return 0f;
            float hold = 0f;
            foreach (FxEffect effect in cue.Effects)
            {
                if (effect is FxHold box && box.Enabled) hold = Mathf.Max(hold, box.Start);
            }
            return hold;
        }

        /// <summary>
        /// 다음 줄이 뜬 것을 재생 중인 줄 효과에 알린다. "다음 줄까지" 효과는 지금부터 나가고, 끝난 모습을 남기던 효과는 지운다.
        /// keepLine(화면에 남은 줄, 없으면 null)을 사용하며, 그 줄이 건 효과는 두고 나머지의 내보낸 시각을 정하거나 항목을 지운다.
        /// </summary>
        public void ReleaseLine(string keepLine)
        {
            float now = Time.unscaledTime;
            // 다음 줄이 뜨면 앞 줄의 Reset이 푼 기록은 그 줄의 미리보기에만 쓰므로 지운다. 화면에 남은 줄의 기록은 둔다.
            ForgetResetsExcept(keepLine);
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                FxPlaying play = _plays[i];
                if (play.Preview) continue;
                // 상황 창만 닫혀 대화 칸에 남은 줄의 효과는 그대로 둔다.
                if (keepLine != null && play.Line == keepLine) continue;
                if (play.Ended)
                {
                    RemoveAt(i);
                    continue;
                }
                // 지속 효과는 다음 줄이 떠도 남고 Reset이 풀 때만 돌아간다.
                if (play.Effect.Persists || play.Effect is FxReset) continue;
                if (play.ReleasedAt < 0f) play.ReleasedAt = PlayTime(play, now);
            }
        }

        /// <summary>
        /// 편집기 미리보기로 효과들을 처음부터 재생한다. 꺼 둔 효과도 넣어 두고 그릴 때 건너뛰어, 재생 중에 켜면 바로 보인다.
        /// 미리보기가 도는 동안 그 줄의 효과는 지우지 않고 숨겨, 미리보기를 멈추면 그 줄의 효과가 다시 보인다.
        /// effects를 사용하며, 앞 미리보기를 지우고 재생 목록에 더한 뒤 _previewHold를 켠다.
        /// </summary>
        public void PlayPreview(IReadOnlyList<FxEffect> effects)
        {
            PlayPreview(effects, 0f, GameFx.CurrentLine);
        }

        /// <summary>
        /// 편집기 미리보기를 정한 시각부터 재생한다. 그 시각만큼 앞에서 시작한 것으로 두어 그 순간의 모습부터 보인다.
        /// effects, startAt(초), line(미리 보는 줄)을 사용하며, 앞 미리보기를 지우고 재생 목록에 더한 뒤 _previewHold를 켠다.
        /// </summary>
        public void PlayPreview(IReadOnlyList<FxEffect> effects, float startAt, string line)
        {
            StopPreview();
            // 반복 미리보기의 쉬는 틈에도 그 줄의 효과가 끼어들지 않도록 멈출 때까지 숨긴다.
            _previewHold = true;
            bool hasReset = false;
            bool hasSound = false;
            foreach (FxEffect effect in effects)
            {
                if (effect == null || !effect.Enabled) continue;
                if (effect is FxReset) hasReset = true;
                if (effect is FxSoundEffect || (effect is FxReset reset && reset.StopsSounds)) hasSound = true;
            }
            // 앞 줄에서 지속 중인 화면 효과를 이 줄 효과보다 먼저 넣어, 게임에서 이 줄이 뜰 때와 같은 화면 위에 같은 순서로 겹쳐 보이게 함
            CopyLingeringToPreview(line, hasReset, Mathf.Max(startAt, 0f));
            foreach (FxEffect effect in effects)
            {
                if (effect == null) continue;
                FxPlaying play = new FxPlaying(effect, Time.unscaledTime - Mathf.Max(startAt, 0f), true) { Matched = MatchedEffect(effect, effects) };
                if (effect is FxSoundEffect oneShot && oneShot.IsOneShot) SkipShotsBefore(play, oneShot, startAt);
                _plays.Add(play);
            }
            // 소리 상자나 소리를 끄는 Reset이 있으면 그 줄에 원래 붙은 소리를 가리고, 지금 깔린 음악과 환경음은 미리보기 쪽으로 이어 틀어 그 위에서 어떻게 들리는지 듣게 한다.
            if (hasSound) GameSound.BeginPreviewSounds(true, Mathf.Max(startAt, 0f));
        }

        /// <summary>
        /// 시작 시각이 된 Reset과 소리 상자의 소리를 예정 시각이 이른 것부터 차례로 친다. 같은 시각이면 Reset을 먼저 친다.
        /// Reset이 화면 효과를 푸는 일은 실제 시간으로, 소리 상자를 풀고 소리를 끄는 일과 소리 내기는 소리 시계로 센다. 게임 쪽 소리 일은 편집기 멈춤 동안 치지 않고 풀린 뒤에 친다.
        /// 미리보기를 뒤 시점부터 돌리거나 한 틀에 여럿이 닿아도 실제 순서대로 푼다. 두 일을 다 친 Reset은 재생 목록에서 뺀다.
        /// now(지금 실제 시각)와 재생 목록을 사용하며, 풀 대상의 내보낸 시각, 소리 재생기의 소리, 소리 상자가 낸 횟수를 바꾼다.
        /// </summary>
        private void FireDueEvents(float now)
        {
            _due.Clear();
            foreach (FxPlaying play in _plays)
            {
                bool soundRuns = play.Preview || !PauseClock.Paused;
                if (play.Effect is FxReset reset)
                {
                    float late = now - play.StartTime - reset.Start;
                    if (!play.ResetFired && late >= 0f) _due.Add(new DueEvent(play, DueEvent.RESET, late, 0f, 1f));
                    float soundLate = SoundTime(play, now) - reset.Start;
                    if (soundRuns && !play.SoundStopped && soundLate >= 0f) _due.Add(new DueEvent(play, DueEvent.RESET_SOUND, soundLate, 0f, 1f));
                    continue;
                }
                if (!soundRuns || !(play.Effect is FxSoundEffect sound) || sound.UsesEnvelope || SoundReleased(play, sound)) continue;
                float time = SoundTime(play, now);
                for (int shot = play.Shots; sound.TryGetShot(shot, play.Matched, out float at, out float volumeScale) && time >= at; shot++)
                {
                    _due.Add(new DueEvent(play, shot, time - at, at, volumeScale));
                }
            }
            if (_due.Count == 0) return;
            _due.Sort((a, b) => a.LateKey != b.LateKey ? b.LateKey.CompareTo(a.LateKey) : a.Shot.CompareTo(b.Shot));
            foreach (DueEvent due in _due)
            {
                FxPlaying play = due.Play;
                if (due.Shot == DueEvent.RESET)
                {
                    // 눈 아이콘으로 꺼 둔 Reset은 풀지 않고 빠진다.
                    if (play.Effect.Enabled) FireReset((FxReset)play.Effect, play.Preview, play.StartTime + play.Effect.Start, play.Line, false);
                    play.ResetFired = true;
                    continue;
                }
                if (due.Shot == DueEvent.RESET_SOUND)
                {
                    FxReset reset = (FxReset)play.Effect;
                    if (reset.Enabled)
                    {
                        FireReset(reset, play.Preview, SoundStart(play) + reset.Start, play.Line, true);
                        // 소리 상자가 낸 소리는 재생 목록에 남지 않으므로 소리 재생기에서 끈다.
                        if (reset.StopsSounds) GameSound.StopBoxSounds(reset.UseOwnTiming ? -1f : reset.EaseOut, play.Preview, due.Late);
                    }
                    play.SoundStopped = true;
                    continue;
                }
                FxSoundEffect sound = (FxSoundEffect)play.Effect;
                // 꺼 둔 상자와, 미리보기 소리가 게임 소리를 가리는 동안 게임 쪽의 한 번 나는 소리는 내지 않고 넘긴다. 소리 없는 미리보기는 게임 소리를 그대로 둔다.
                if (sound.Enabled && (play.Preview || !GameSound.GameSoundsHidden || !sound.IsOneShot)) sound.Fire(play.Preview, due.VolumeScale, due.Late);
                play.Shots = due.Shot + 1;
                play.LastShotAt = due.At;
            }
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                if (_plays[i].Effect is FxReset && _plays[i].ResetFired && _plays[i].SoundStopped) RemoveAt(i);
            }
        }

        /// <summary>
        /// 게임 쪽에서 아직 치지 않은 소리 일이 남은 상자인지 본다. 장면 가기가 도착 줄의 상자를 이미 친 것으로 셀지 정할 때 쓴다.
        /// effect(연출 표의 상자)와 재생 목록을 사용하며, 그 상자의 게임 재생이 아직 소리를 내거나 끄지 않았으면 true를 반환한다.
        /// </summary>
        public bool SoundPending(FxEffect effect)
        {
            foreach (FxPlaying play in _plays)
            {
                if (play.Preview || play.Effect != effect) continue;
                return play.Effect is FxReset ? !play.SoundStopped : play.Shots == 0;
            }
            return false;
        }

        /// <summary>
        /// 장면 가기로 빨리 넘긴 줄들에서 게임 쪽이 아직 치지 않은 소리 일을 이미 친 것으로 센다. 도착한 줄의 상자는 그대로 둔다.
        /// 도착 때 앞 줄들의 소리 상태를 한 번에 까는 쪽과 판정을 맞춰, 늦게 나는 앞 줄 음악이 도착 뒤에 덮어쓰지 않게 한다.
        /// keepLine(도착한 줄의 열쇠)과 재생 목록을 사용하며, 앞 줄의 소리 상자를 빼고 Reset의 소리 차례를 지난 것으로 바꾼다.
        /// </summary>
        public void FinishPendingSounds(string keepLine)
        {
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                FxPlaying play = _plays[i];
                if (play.Preview || play.Line == keepLine) continue;
                if (play.Effect is FxReset)
                {
                    play.SoundStopped = true;
                    if (play.ResetFired) RemoveAt(i);
                }
                else if (play.Effect is FxSoundEffect sound && !sound.UsesEnvelope) RemoveAt(i);
            }
        }

        /// <summary>
        /// 소리 상자의 시간을 구한다. 미리보기는 실제 시간으로, 게임 쪽은 편집기 멈춤 동안 서는 시계로 센다.
        /// play와 now(지금 실제 시각)를 사용하며, 효과 시작 기준 초를 반환한다.
        /// </summary>
        private static float SoundTime(FxPlaying play, float now)
        {
            return now - SoundStart(play);
        }

        /// <summary>
        /// 소리 시계로 셀 때의 효과 시작 시각을 실제 시각 기준으로 구한다. 게임 쪽은 편집기 멈춤이 길어진 만큼 이 시각도 늦춰진다.
        /// play를 사용하며, 실제 시각 기준 시작 시각을 반환한다.
        /// </summary>
        private static float SoundStart(FxPlaying play)
        {
            return play.Preview ? play.StartTime : play.ClockStart + (Time.unscaledTime - PauseClock.Now);
        }

        /// <summary>
        /// 효과의 지금 시간을 구한다. 소리 상자는 소리 시계로, 나머지 효과는 실제 시간으로 센다.
        /// play와 now(지금 실제 시각)를 사용하며, 효과 시작 기준 초를 반환한다.
        /// </summary>
        private static float PlayTime(FxPlaying play, float now)
        {
            return play.Effect is FxSoundEffect ? SoundTime(play, now) : now - play.StartTime;
        }

        /// <summary>
        /// 다음 줄이 떠서 남은 소리를 내지 않을 게임 쪽 효과음인지 본다. 음악과 환경음은 "이 줄부터"라 늦더라도 바꾸므로 해당하지 않는다.
        /// play와 sound를 사용하며, 내지 않을 것이면 true를 반환한다.
        /// </summary>
        private static bool SoundReleased(FxPlaying play, FxSoundEffect sound)
        {
            return !play.Preview && sound.IsOneShot && play.ReleasedAt >= 0f;
        }

        /// <summary>
        /// 미리보기를 뒤 시점부터 시작할 때, 그 시점보다 앞에 낼 효과음은 이미 지나간 것으로 센다. 시작하자마자 지난 소리가 몰아서 나지 않게 한다.
        /// play, sound, startAt(미리보기 시작 시점)을 사용하며, 낸 횟수와 마지막 시각을 바꾼다.
        /// </summary>
        private static void SkipShotsBefore(FxPlaying play, FxSoundEffect sound, float startAt)
        {
            while (sound.TryGetShot(play.Shots, play.Matched, out float at, out _) && at < startAt)
            {
                play.Shots++;
                play.LastShotAt = at;
            }
        }

        /// <summary>
        /// 앞 줄에서 걸려 지속 중인 효과를 미리보기 항목으로 복사해, 미리보기 중에도 게임에서 이 줄이 뜰 때와 같은 화면이 보이게 한다.
        /// Reset이 있으면 소리 상자와 이 줄의 Reset이 푼 효과까지 넣어 풀리는 모습이 보이게 하고, 없으면 다른 줄의 화면 효과만 넣는다.
        /// 사본은 줄이 뜬 때의 모습으로 보고 skipSeconds(뒤 시점부터 미리 볼 때 건너뛴 초)만큼 앞당겨 시작해, 그 사이 진행과 이 줄 Reset의 풀기 판정이 줄 시간에 맞는다.
        /// line(미리 보는 줄), withReset(이 줄에 Reset이 있는지), skipSeconds, 지금 재생 목록의 게임 항목을 사용하며, 앞 줄 사본 표시를 단 미리보기 항목을 더한다.
        /// </summary>
        private void CopyLingeringToPreview(string line, bool withReset, float skipSeconds)
        {
            int count = _plays.Count;
            for (int i = 0; i < count; i++)
            {
                FxPlaying play = _plays[i];
                if (play.Preview || play.Ended || !play.Effect.Persists) continue;
                // 앞 줄 Reset이 아직 푸는 중인 화면 효과는 남은 모습이 게임에 보이므로 옮기고, 이미 푼 소리 상자는 소리 미리보기를 따른다.
                if (play.ReleasedAt >= 0f && play.Effect is FxSoundEffect) continue;
                // 이 줄의 효과는 편집 사본이 대신 보이므로 Reset이 있어도 넣지 않는다. Reset이 없으면 소리 상자는 소리 미리보기가 이어 튼다.
                // 음악 줄이기 배율은 이어 튼 음악에 옮겨지지 않으므로 그 상자는 Reset이 없어도 넣는다.
                if (play.Line == line || (!withReset && play.Effect is FxSoundEffect lingering && !lingering.UsesEnvelope)) continue;
                // 소리 상자는 소리 시계로 센 시작 시각을 옮겨, 편집기 멈춤으로 늦춰진 만큼 미리보기도 같은 자리부터 이어진다.
                float start = (play.Effect is FxSoundEffect ? SoundStart(play) : play.StartTime) - skipSeconds;
                FxPlaying copy = new FxPlaying(play.Effect, start, true) { Lingering = true };
                if (play.ReleasedAt >= 0f)
                {
                    // 푸는 중인 효과는 풀린 시각과 Reset이 정한 나가는 시간을 그대로 옮긴다.
                    copy.ReleasedAt = play.ReleasedAt;
                    copy.HasOverride = play.HasOverride;
                    copy.OutSeconds = play.OutSeconds;
                    copy.OutEase = play.OutEase;
                    copy.OutCurve = play.OutCurve;
                }
                _plays.Add(copy);
            }
            if (!withReset) return;
            // 이 줄의 Reset이 이미 푼 효과도 걸린 모습부터 다시 보여, 반복할 때마다 풀리는 모습이 나온다. 다른 줄의 Reset이 푼 효과는 넣지 않는다.
            foreach (KeyValuePair<FxEffect, string> released in _releasedByReset)
            {
                if (released.Key == null || released.Value != line) continue;
                // 건너뛴 시간만큼 앞당겨, 뒤 시점부터 미리 봐도 이 줄의 Reset이 다시 푼다.
                _plays.Add(new FxPlaying(released.Key, Time.unscaledTime - skipSeconds - released.Key.ReachedAt - LINGER_START_SECONDS, true));
            }
        }

        /// <summary>
        /// Reset이 푼 기록 중 keepLine 줄의 Reset이 남긴 것만 두고 나머지를 지운다.
        /// keepLine(남길 줄, null이면 모두 지움)을 사용하며, _releasedByReset을 바꾼다.
        /// </summary>
        private void ForgetResetsExcept(string keepLine)
        {
            if (keepLine == null)
            {
                _releasedByReset.Clear();
                return;
            }
            List<FxEffect> stale = null;
            foreach (KeyValuePair<FxEffect, string> released in _releasedByReset)
            {
                if (released.Value == keepLine) continue;
                stale ??= new List<FxEffect>();
                stale.Add(released.Key);
            }
            if (stale == null) return;
            foreach (FxEffect effect in stale) _releasedByReset.Remove(effect);
        }

        /// <summary>
        /// 편집기 미리보기를 멈춘다. 숨겨 두었던 그 줄의 효과가 다시 보인다.
        /// 입력값은 없으며, 재생 목록에서 미리보기 항목을 지우고 _previewHold를 끈다.
        /// </summary>
        public void StopPreview()
        {
            _previewHold = false;
            GameSound.EndPreviewSounds();
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                if (_plays[i].Preview) RemoveAt(i);
            }
        }

        /// <summary>
        /// 이번 프레임이 다 그려진 뒤 게임 화면을 찍어 넘긴다. 편집기의 화면 고르기 판이 쓴다. 편집기에서는 게임 창이 보여야 찍힌다.
        /// done을 사용하며, 찍은 텍스처를 넘긴다. 텍스처는 받은 쪽이 지운다.
        /// </summary>
        public void CaptureScreen(Action<Texture2D> done)
        {
            StartCoroutine(CaptureAtEndOfFrame(done));
        }

        /// <summary>
        /// 프레임 끝까지 기다렸다가 화면을 찍는다.
        /// done을 사용하며, 찍은 텍스처를 넘긴다.
        /// </summary>
        private IEnumerator CaptureAtEndOfFrame(Action<Texture2D> done)
        {
            // 자리를 옮기는 효과를 뺀 화면이 한 번 그려진 다음 틀 끝에 찍는다. 정한 틀이 지나면 효과는 저절로 다시 걸린다.
            _hideThroughFrame = Time.frameCount + 1;
            yield return null;
            yield return new WaitForEndOfFrame();
            done?.Invoke(ScreenCapture.CaptureScreenshotAsTexture());
        }

        /// <summary>
        /// 화면 효과가 어느 합성 단계에 그려지는지 정한다. 재생과 편집기 안내가 같은 판정을 쓴다.
        /// screen과 그 효과의 요소를 사용하며, 화면 합성에 들어가면 true와 함께 UI까지 단계인지를 넘긴다. 요소 투명도로 걸거나 요소가 없으면 false다.
        /// </summary>
        public static bool TryGetStage(FxScreenEffect screen, out bool withUi)
        {
            withUi = false;
            bool element = screen.Target == FxTarget.Element;
            // 요소 대상 페이드는 셰이더 대신 요소 투명도로 건다.
            if (element && screen.ElementByAlpha) return false;
            Transform target = element ? FxElement.Find(screen.ElementPath) : null;
            if (element && target == null) return false;
            // UI 요소는 UI 카메라가 그린 뒤에야 가릴 수 있어 UI까지 단계에서 건다.
            withUi = screen.Layer == FxLayer.WithUI || (target != null && FxElement.IsUi(target));
            return true;
        }

        /// <summary>
        /// UI까지 효과를 따로 거는 UI 카메라가 있는지 본다. 없으면 모든 화면 효과가 게임 카메라에서 상자 순서대로 그려진다.
        /// 게임 카메라와 그 스택을 사용하며, UI 카메라가 있으면 true를 반환한다.
        /// </summary>
        public static bool HasUiStage()
        {
            Camera world = GameFx.WorldCamera();
            return world != null && UiCamera(world) != null;
        }

        /// <summary>
        /// 렌더러 기능이 이 카메라에 그릴 화면 효과를 모은다. 메인 카메라에는 "게임 화면만" 효과를, 메인 카메라 스택의 마지막 UI 카메라에는
        /// "UI까지" 효과를 준다. UI 카메라가 없으면 "UI까지" 효과도 메인 카메라에 준다.
        /// cam과 재생 목록을 사용하며, steps를 채우고 그릴 것이 있으면 true를 반환한다.
        /// </summary>
        public static bool TryGetScreenSteps(Camera cam, List<FxScreenStep> steps)
        {
            steps.Clear();
            if (_instance == null || _instance._plays.Count == 0) return false;
            Camera world = GameFx.WorldCamera();
            if (world == null) return false;
            Camera ui = UiCamera(world);
            bool isWorld = cam == world;
            bool isUi = ui != null && cam == ui;
            if (!isWorld && !isUi) return false;
            bool previewing = _instance._previewHold;
            foreach (FxPlaying play in _instance._plays)
            {
                if (!(play.Effect is FxScreenEffect screen) || !screen.Enabled || !Visible(play, previewing)) continue;
                // 시작 전에는 덮개를 거꾸로 쓰는 효과도 화면을 건드리지 않는다.
                if (play.Time < screen.Start) continue;
                if (!TryGetStage(screen, out bool wantsUi)) continue;
                Transform target = screen.Target == FxTarget.Element ? FxElement.Find(screen.ElementPath) : null;
                bool elementIsUi = target != null && FxElement.IsUi(target);
                bool here = isUi ? wantsUi : !wantsUi || ui == null;
                if (!here) continue;
                float amount = screen.Amount(play.Envelope);
                if (amount < MIN_AMOUNT) continue;
                Material material = _instance.MaterialFor(screen);
                if (material == null) continue;
                Vector2 point = screen.ScreenPoint;
                int maskMode = 0;
                Rect maskRect = default;
                List<Renderer> maskRenderers = null;
                if (target != null)
                {
                    point = FxElement.PointToViewport(target, screen.ElementPoint);
                    maskMode = screen.Area == FxArea.Inside ? 1 : 2;
                    if (elementIsUi)
                    {
                        if (!FxElement.TryGetViewportRect(target, out maskRect)) continue;
                    }
                    else
                    {
                        maskRenderers = new List<Renderer>();
                        FxElement.CollectRenderers(target, maskRenderers);
                        if (maskRenderers.Count == 0) continue;
                    }
                }
                steps.Add(new FxScreenStep(screen, material, amount, play.Time, point, maskMode, maskRect, maskRenderers));
            }
            return steps.Count > 0;
        }

        /// <summary>
        /// 메인 카메라를 그리기 직전에 재생 중인 카메라 효과를 모아 카메라에 얹는다. 원래 값은 기억해 두었다가 그린 뒤 되돌린다.
        /// context와 cam을 사용하며, 카메라의 자리, 회전, 크기 또는 시야각을 바꾼다.
        /// </summary>
        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != GameFx.WorldCamera()) return;
            FxCameraPose pose = FxCameraPose.Identity;
            bool previewing = _previewHold;
            foreach (FxPlaying play in _plays)
            {
                // 요소 대상 움직임은 요소에 걸리므로 카메라에는 얹지 않는다.
                if (!(play.Effect is FxCameraEffect move) || !move.Enabled || move.Target == FxTarget.Element || !Visible(play, previewing) || ShootingShot) continue;
                move.Apply(ref pose, play.Envelope * move.Intensity, play.Time, CameraPoint(move));
            }
            if (pose.IsIdentity) return;
            _posedCamera = cam;
            Transform t = cam.transform;
            _savedPosition = t.position;
            _savedRotation = t.rotation;
            _savedSize = cam.orthographicSize;
            _savedFov = cam.fieldOfView;
            if (cam.orthographic)
            {
                float height = _savedSize * 2f;
                t.position += t.right * (pose.Shift.x * height * cam.aspect) + t.up * (pose.Shift.y * height);
                cam.orthographicSize = _savedSize / Mathf.Max(pose.Zoom, 0.01f);
            }
            else
            {
                // 원근 카메라는 옮기는 대신 그만큼 고개를 돌려 화면에서 같은 비율만큼 움직이게 한다.
                float tanHalf = Mathf.Tan(_savedFov * 0.5f * Mathf.Deg2Rad);
                float yaw = Mathf.Atan(pose.Shift.x * 2f * tanHalf * cam.aspect) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan(pose.Shift.y * 2f * tanHalf) * Mathf.Rad2Deg;
                t.rotation *= Quaternion.Euler(pitch, yaw, 0f);
                cam.fieldOfView = 2f * Mathf.Atan(tanHalf / Mathf.Max(pose.Zoom, 0.01f)) * Mathf.Rad2Deg;
            }
            t.rotation *= Quaternion.Euler(0f, 0f, pose.Roll);
        }

        /// <summary>
        /// 카메라를 다 그린 뒤 얹었던 카메라 효과를 되돌린다.
        /// context와 cam을 사용하며, 카메라 값을 원래대로 바꾼다.
        /// </summary>
        private void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _posedCamera) RestoreCamera();
        }

        /// <summary>
        /// Reset이 시작 시각에 닿으면 풀 대상인 지속 효과들을 지금부터 돌아가게 한다. 미리보기 Reset은 미리보기 효과만, 게임 Reset은 게임 효과만 푼다.
        /// 소리 상자는 소리 시계로 세므로 sound가 참일 때만 소리 상자를, 거짓일 때는 나머지 효과를 푼다.
        /// reset, preview, firedAt(Reset이 시작하는 실제 시각 기준 시각), line(Reset이 걸린 줄), sound를 사용하며, 재생 목록의 내보낸 시각과 나가는 시간 바꿈 값, 푼 기록을 정한다.
        /// </summary>
        private void FireReset(FxReset reset, bool preview, float firedAt, string line, bool sound)
        {
            foreach (FxPlaying play in _plays)
            {
                if (play.Preview != preview || play.Ended || play.ReleasedAt >= 0f || !reset.Matches(play.Effect)) continue;
                if ((play.Effect is FxSoundEffect) != sound) continue;
                float start = sound ? SoundStart(play) : play.StartTime;
                // Reset보다 늦게 시작하는 효과는 Reset이 풀 대상이 아니다.
                if (firedAt < start + play.Effect.Start) continue;
                // 같은 줄의 효과는 미리보기에서 편집 사본이 대신 보이므로, 그 줄 Reset이 푼 기록에 남기지 않아 미리보기에 다시 살아나지 않게 함
                if (!preview && play.Line != line) _releasedByReset[play.Effect] = line;
                // 풀린 시각은 Reset의 시작 시각으로 둔다. 미리보기를 그 뒤 시점부터 돌려도 그 시점의 모습부터 보인다.
                play.ReleasedAt = Mathf.Max(firedAt - start, 0f);
                play.Held = false;
                if (reset.UseOwnTiming) continue;
                play.HasOverride = true;
                play.OutSeconds = reset.EaseOut;
                play.OutEase = reset.OutEase;
                play.OutCurve = reset.OutCurve;
            }
        }

        /// <summary>
        /// 씬이 통째로 바뀌면 남아 있던 지속 효과와 줄 효과를 모두 지운다. 앞 씬의 요소와 카메라에 걸던 효과라 새 씬에서 이어지지 않는다.
        /// scene은 쓰지 않으며, mode가 한 씬 불러오기일 때 재생 목록을 비우고 요소 값을 되돌린다.
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            GameFx.ForgetLine();
            _releasedByReset.Clear();
            RestoreElements();
            _previewHold = false;
            for (int i = _plays.Count - 1; i >= 0; i--) RemoveAt(i);
            // 앞 씬의 연출을 다 지운 뒤 새 씬의 시작 순간을 알려, 시작 순간의 연출이 함께 지워지지 않게 한다.
            GameFx.NoteSceneStart(scene.name);
        }

        /// <summary>
        /// 미리보기를 멈추기 전까지는 미리보기 항목만 보이게 한다.
        /// play와 previewing(미리보기를 멈추기 전인지)을 사용하며, 이번 프레임에 그릴 항목이면 true를 반환한다.
        /// </summary>
        private static bool Visible(FxPlaying play, bool previewing)
        {
            return !previewing || play.Preview;
        }

        /// <summary>
        /// 편집기가 화면을 찍는 틀인지 본다. 이 틀에는 요소와 카메라를 옮기는 효과만 빼, 사진 속 자리와 고를 때 재는 자리가 맞게 한다.
        /// 화면을 덮는 효과는 자리를 바꾸지 않아 빼지 않으므로 실제 화면이 깜빡이지 않는다.
        /// 찍기를 요청한 틀 번호를 사용하며, 찍는 틀이면 true를 반환한다.
        /// </summary>
        private bool ShootingShot => Time.frameCount <= _hideThroughFrame;

        /// <summary>
        /// 카메라 효과의 당길 곳을 구한다. 당길 곳을 요소에 붙인 줌은 그 요소 안 자리의 지금 화면 위치를 쓴다.
        /// move와 고른 요소를 사용하며, 화면 비율 위치를 반환한다.
        /// </summary>
        private static Vector2 CameraPoint(FxCameraEffect move)
        {
            if (move is FxZoom zoom && zoom.FollowElement)
            {
                Transform target = FxElement.Find(move.ElementPath);
                if (target != null) return FxElement.PointToViewport(target, move.ElementPoint);
            }
            return move.ScreenPoint;
        }

        /// <summary>
        /// 이번 프레임에 요소에 얹을 상태를 찾고, 없으면 지금 값을 원래 값으로 기억해 만든다.
        /// target을 사용하며, 그 요소의 상태를 반환하고 _elements에 더한다.
        /// </summary>
        private FxElementState StateFor(Transform target)
        {
            foreach (FxElementState state in _elements)
            {
                if (state.Target == target) return state;
            }
            FxElementState created = new FxElementState(target);
            _elements.Add(created);
            return created;
        }

        /// <summary>
        /// 이번 프레임에 요소에 얹었던 움직임과 투명도를 모두 되돌린다.
        /// 입력값은 없으며, 요소들을 원래 값으로 돌리고 _elements를 비운다.
        /// </summary>
        private void RestoreElements()
        {
            foreach (FxElementState state in _elements) state.Restore();
            _elements.Clear();
        }

        /// <summary>
        /// 게임 화면 그리기가 다 끝나면 요소에 얹었던 값을 되돌린다. 편집기의 씬 창 그리기가 먼저 끝나도 게임 화면에는 얹은 값이 보이도록 게임 카메라가 있을 때만 되돌린다.
        /// cameras를 사용하며, 요소들을 원래 값으로 돌린다.
        /// </summary>
        private void OnEndContext(ScriptableRenderContext context, List<Camera> cameras)
        {
            foreach (Camera cam in cameras)
            {
                if (cam.cameraType != CameraType.Game) continue;
                RestoreElements();
                return;
            }
        }

        /// <summary>
        /// 카메라 효과를 얹은 카메라가 있으면 기억해 둔 값으로 되돌린다.
        /// 기억해 둔 자리, 회전, 크기, 시야각을 사용하며, _posedCamera를 비운다.
        /// </summary>
        private void RestoreCamera()
        {
            if (_posedCamera == null) return;
            Transform t = _posedCamera.transform;
            t.position = _savedPosition;
            t.rotation = _savedRotation;
            _posedCamera.orthographicSize = _savedSize;
            _posedCamera.fieldOfView = _savedFov;
            _posedCamera = null;
        }

        /// <summary>
        /// 메인 카메라 스택에서 마지막으로 켜진 오버레이 카메라를 찾는다.
        /// world를 사용하며, 찾으면 그 카메라를, 없으면 null을 반환한다.
        /// </summary>
        private static Camera UiCamera(Camera world)
        {
            // 추가 데이터가 없는 카메라에 컴포넌트를 붙이지 않도록 있는지만 본다. 편집 모드의 편집기 안내에서도 불리기 때문이다.
            if (!world.TryGetComponent(out UniversalAdditionalCameraData data) || data.cameraStack == null) return null;
            for (int i = data.cameraStack.Count - 1; i >= 0; i--)
            {
                Camera overlay = data.cameraStack[i];
                if (overlay != null && overlay.isActiveAndEnabled) return overlay;
            }
            return null;
        }

        /// <summary>
        /// 화면 효과 하나의 재질을 찾거나 만든다. 같은 효과를 둘 쌓아도 값이 섞이지 않게 효과마다 따로 둔다.
        /// screen과 렌더러 기능에 등록된 셰이더를 사용하며, 재질을 반환한다. 셰이더가 없으면 null을 반환한다.
        /// </summary>
        private Material MaterialFor(FxScreenEffect screen)
        {
            if (_materials.TryGetValue(screen, out Material material) && material != null) return material;
            Shader shader = FxRendererFeature.GetShader(screen.ShaderKind);
            if (shader == null) return null;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _materials[screen] = material;
            return material;
        }

        /// <summary>
        /// 재생 목록의 한 항목을 지우고, 그 효과를 더 쓰는 항목이 없으면 재질도 지운다.
        /// index를 사용하며, _plays와 _materials를 바꾼다.
        /// </summary>
        private void RemoveAt(int index)
        {
            FxEffect effect = _plays[index].Effect;
            _plays.RemoveAt(index);
            if (!(effect is FxScreenEffect screen)) return;
            foreach (FxPlaying play in _plays)
            {
                if (play.Effect == effect) return;
            }
            if (_materials.TryGetValue(screen, out Material material))
            {
                if (material != null) Destroy(material);
                _materials.Remove(screen);
            }
        }

        /// <summary>
        /// 연출 표를 Resources에서 읽어 둔다.
        /// 입력값은 없으며, 연출 표를 반환한다. 없으면 null을 반환한다.
        /// </summary>
        private FxCueTable Table()
        {
            // 편집기에서 Play 중에 연출 표를 처음 만들 수도 있어, 없을 때는 다시 찾는다.
            if (_table == null) _table = Resources.Load<FxCueTable>(FxCueTable.RESOURCE_PATH);
            return _table;
        }

        /// <summary>
        /// 이번 틀에 시각이 된 Reset 하나나 소리 하나. 얼마나 늦었는지로 예정 시각 순서를 정한다.
        /// </summary>
        private readonly struct DueEvent
        {
            /// <summary>Reset의 효과 풀기와 소리 끄기. 소리보다 작은 값이라 같은 시각이면 먼저 친다</summary>
            public const int RESET = -2;
            public const int RESET_SOUND = -1;
            // 늦은 정도를 0.1밀리초 단위로 묶은 값. 시계가 달라 생기는 아주 작은 차이를 같은 시각으로 본다.
            private const float KEY_STEPS_PER_SECOND = 10000f;

            public FxPlaying Play { get; }
            /// <summary>소리 상자의 몇 번째 소리인지. Reset의 두 일은 RESET, RESET_SOUND다</summary>
            public int Shot { get; }
            public long LateKey { get; }
            /// <summary>예정 시각보다 늦은 초. 시간 줄 중간부터 미리보면 음악·환경음 바뀜을 지난 만큼 진행한 자리부터 잇는 데 쓴다</summary>
            public float Late { get; }
            public float At { get; }
            public float VolumeScale { get; }

            /// <summary>
            /// 칠 일 하나를 만든다.
            /// play, shot, late(예정 시각보다 늦은 초), at(효과 시작 기준 예정 시각), volumeScale을 사용하며, 각 값을 정한다.
            /// </summary>
            public DueEvent(FxPlaying play, int shot, float late, float at, float volumeScale)
            {
                Play = play;
                Shot = shot;
                LateKey = (long)Mathf.Round(late * KEY_STEPS_PER_SECOND);
                Late = late;
                At = at;
                VolumeScale = volumeScale;
            }
        }

        /// <summary>
        /// 재생 중인 효과 하나. 시작 시각, 다음 줄이 뜬 시각, 이번 프레임의 세기 곡선 값을 든다.
        /// </summary>
        private class FxPlaying
        {
            public FxEffect Effect { get; }
            public float StartTime { get; }
            public bool Preview { get; }
            /// <summary>이 효과를 건 줄의 열쇠. 미리보기는 빈 값이다</summary>
            public string Line { get; set; }
            public float ReleasedAt { get; set; } = -1f;
            public bool Ended { get; set; }
            /// <summary>미리보기에서 지속 효과가 끝 모습에 닿아 한 번의 재생이 끝난 것으로 보는지</summary>
            public bool Held { get; set; }
            /// <summary>앞 줄에서 걸려 지속 중인 효과를 미리보기로 옮긴 사본인지. 이 줄의 Reset이 풀기 전에는 미리보기 한 번의 끝 판정에 넣지 않는다</summary>
            public bool Lingering { get; set; }
            public float Time { get; set; }
            public float Envelope { get; set; }
            /// <summary>Reset이 자기 나가는 시간으로 풀었는지와 그 시간, 보간</summary>
            public bool HasOverride { get; set; }
            public float OutSeconds { get; set; }
            public FxEase OutEase { get; set; }
            public AnimationCurve OutCurve { get; set; }
            /// <summary>Reset이 효과를 풀었는지와 소리를 끄는 차례를 지났는지</summary>
            public bool ResetFired { get; set; }
            public bool SoundStopped { get; set; }
            /// <summary>소리 상자가 소리를 낸 횟수와 마지막으로 낸 효과 시작 기준 시각</summary>
            public int Shots { get; set; }
            public float LastShotAt { get; set; }
            /// <summary>편집기 멈춤 동안 서는 시계로 본 시작 시각. 게임 쪽 소리 상자가 쓴다</summary>
            public float ClockStart { get; }
            /// <summary>효과음 상자가 "효과에 맞추기"로 따르는 같은 줄의 효과</summary>
            public FxEffect Matched { get; set; }

            /// <summary>
            /// 재생할 효과와 시작 시각을 정한다.
            /// effect, startTime, preview를 사용하며, 각 값과 멈춤 시계 기준 시작 시각을 정한다.
            /// </summary>
            public FxPlaying(FxEffect effect, float startTime, bool preview)
            {
                Effect = effect;
                StartTime = startTime;
                Preview = preview;
                ClockStart = PauseClock.Now - (UnityEngine.Time.unscaledTime - startTime);
            }
        }
    }
}
