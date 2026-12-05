using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 시작 독백의 정한 소리를 내라고 한 순간부터 검은 여백의 그림 투명도를 정한 시각마다 바꿔, 그 소리와 같은 순간에 그림이 움직여 보이게 한다.
    /// 소리마다 그림, 시각, 투명도, 바뀌는 시간을 Inspector에서 정한다. 시각은 소리와 같은 실제 시간으로 센다.
    /// </summary>
    public class MonologueVignettes : MonoBehaviour
    {
        /// <summary>정한 시각에 그림 하나의 투명도를 바꾸는 칸</summary>
        [Serializable]
        public class Beat
        {
            [Tooltip("투명도를 바꿀 그림")]
            [SerializeField] private Graphic _target;
            [Tooltip("소리를 내라고 한 뒤 몇 초에 바꾸기 시작하는지. 소리 칸의 기다림 시간을 더한 값으로 적는다")]
            [SerializeField, Min(0f)] private float _time;
            [Tooltip("바꿀 투명도(0이면 안 보임, 1이면 그림 색 그대로)")]
            [SerializeField, Range(0f, 1f)] private float _alpha = 1f;
            [Tooltip("지금 투명도에서 목표 투명도까지 바뀌는 시간(초). 0이면 바로 바뀐다")]
            [SerializeField, Min(0f)] private float _fadeSeconds;

            public Graphic Target => _target;
            public float Time => _time;
            public float Alpha => _alpha;
            public float FadeSeconds => _fadeSeconds;
        }

        /// <summary>독백 소리 하나에 붙는 연출 하나</summary>
        [Serializable]
        public class Vignette
        {
            [Tooltip("Inspector에서 알아보기 위한 이름")]
            [SerializeField] private string _label;
            [Tooltip("이 씬에서만 쓴다. 비우면 모든 씬에서 쓴다")]
            [SerializeField] private string _sceneName;
            [Tooltip("이 소리를 내라고 한 순간 시작한다. 글 중간에 소리를 내는 줄도 소리와 맞는다")]
            [SerializeField] private SoundCue _cue;
            [Tooltip("시각 순서와 상관없이 적어도 된다. 시작할 때 시각 순으로 처리한다")]
            [SerializeField] private List<Beat> _beats = new List<Beat>();

            public string SceneName => _sceneName;
            public SoundCue Cue => _cue;
            public List<Beat> Beats => _beats;
        }

        /// <summary>진행 중인 연출 하나의 시작 시각과 다음에 처리할 칸</summary>
        private class Running
        {
            public List<Beat> Beats;
            public float StartAt;
            public int Next;
        }

        [Header("연출")]
        [SerializeField] private List<Vignette> _vignettes = new List<Vignette>();

        private readonly List<Running> _running = new List<Running>();

        void Awake()
        {
            HideAll();
        }

        void OnEnable()
        {
            SoundPlayer.CueRequested += OnCueRequested;
        }

        void OnDisable()
        {
            SoundPlayer.CueRequested -= OnCueRequested;
            _running.Clear();
        }

        void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _running.Count - 1; i >= 0; i--)
            {
                Running r = _running[i];
                float elapsed = now - r.StartAt;
                while (r.Next < r.Beats.Count && r.Beats[r.Next].Time <= elapsed)
                {
                    Beat b = r.Beats[r.Next++];
                    if (b.Target != null) b.Target.CrossFadeAlpha(b.Alpha, b.FadeSeconds, true);
                }
                if (r.Next >= r.Beats.Count) _running.RemoveAt(i);
            }
        }

        /// <summary>
        /// 모든 연출의 그림을 안 보이게 한다.
        /// _vignettes의 그림을 사용하며, 각 그림의 CanvasRenderer 투명도를 0으로 바꾼다.
        /// </summary>
        private void HideAll()
        {
            foreach (Vignette v in _vignettes)
                foreach (Beat b in v.Beats)
                    if (b.Target != null) b.Target.canvasRenderer.SetAlpha(0f);
        }

        /// <summary>
        /// 소리를 내라고 하면 그 소리와 지금 씬에 맞는 연출을 시작한다.
        /// cue와 지금 씬 이름을 사용하며, _running에 연출을 더한다.
        /// </summary>
        private void OnCueRequested(SoundCue cue)
        {
            string scene = SceneManager.GetActiveScene().name;
            foreach (Vignette v in _vignettes)
            {
                if (v.Cue != cue) continue;
                if (!string.IsNullOrEmpty(v.SceneName) && v.SceneName != scene) continue;
                // 같은 시각의 칸은 적은 순서를 지키도록 안정 정렬을 쓴다.
                List<Beat> beats = v.Beats.OrderBy(b => b.Time).ToList();
                _running.Add(new Running { Beats = beats, StartAt = Time.unscaledTime, Next = 0 });
            }
        }
    }
}
