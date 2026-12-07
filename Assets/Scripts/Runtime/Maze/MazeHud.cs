using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 미로를 걷는 동안 화면 가장자리에 지금 알아낼 것과 모은 기억을 보인다.
    /// </summary>
    public class MazeHud : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("비우면 씬에서 찾는다")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("문 화면이 열린 동안에는 숨긴다. 비우면 씬에서 찾는다")]
        [SerializeField] private DoorScreen _doorScreen;
        [SerializeField] private CanvasGroup _group;

        [Header("지금 알아낼 것")]
        [Tooltip("끄면 제목, 질문, 문 색 점을 숨긴다. 목표 문의 맥동은 남는다")]
        [SerializeField] private bool _showGoal = true;
        [SerializeField] private GameObject _goalRoot;
        [SerializeField] private TMP_Text _goalTitle;
        [SerializeField] private TMP_Text _goalText;
        [Tooltip("질문 앞의 문 색 점")]
        [SerializeField] private Graphic _goalDot;
        [Tooltip("목표 문이 밝아졌다 어두워지는 한 번의 시간(초)")]
        [SerializeField, Min(0.1f)] private float _pulseSeconds = 1.8f;
        [Tooltip("목표 문이 가장 어두울 때의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _pulseMinAlpha = 0.25f;

        [Header("모은 기억")]
        [SerializeField] private GameObject _bagRoot;
        [SerializeField] private TMP_Text _bagTitle;
        [SerializeField] private TMP_Text _bagKey;
        [SerializeField] private KeyGraphic[] _orbs = new KeyGraphic[0];
        [Tooltip("평소 구슬의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _orbAlpha = 0.75f;
        [Tooltip("새 구슬이 크고 진하게 보였다가 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _newSeconds = 1.2f;
        [SerializeField, Min(1f)] private float _newScale = 1.8f;
        [Tooltip("먹은 자리에서 빛이 날아오는 연출. 비우면 건너뛴다")]
        [SerializeField] private OrbArrival _arrival;
        [Tooltip("구슬이 박힐 때 제목이 커지는 배율")]
        [SerializeField, Min(1f)] private float _titleScale = 1.3f;
        [Tooltip("구슬이 박힐 때 제목의 색")]
        [SerializeField] private Color _titleGlowColor = Color.white;

        private readonly HashSet<string> _known = new HashSet<string>();
        private string _newFlag;
        private Vector2 _pickScreen;
        private bool _launchPending;
        private float _newT;
        private MazeGate _pulsing;
        private Color _titleColor;

        void Awake()
        {
            _titleColor = _bagTitle.color;
            // 씬 오브젝트는 프리팹에 저장할 수 없으므로 연결 없이 놓아도 동작하게 찾는다.
            if (_director == null) _director = FindFirstObjectByType<EyeMazeDirector>();
            if (_doorScreen == null) _doorScreen = FindFirstObjectByType<DoorScreen>(FindObjectsInactive.Include);
        }

        void OnDisable() => Pulse(null);

        void Update()
        {
            WatchPickup();
            bool show = CanShow();
            _group.alpha = show ? 1f : 0f;
            if (!show)
            {
                Pulse(null);
                // 파티클은 CanvasGroup으로 숨지 않으므로 따로 지운다.
                if (_arrival != null) _arrival.Hide();
                return;
            }
            RefreshGoal();
            RefreshBag();
        }

        /// <summary>
        /// 걷는 중이라 HUD를 보일 때인지 판단한다.
        /// 디렉터의 모드와 연출 상태, 문 화면 상태를 사용하며, 보일 때면 true를 반환한다.
        /// </summary>
        private bool CanShow()
        {
            return _director.AcceptInput && _director.MazeStage && _director.CurrentMode == EyeMazeDirector.Mode.Gaze
                && !_doorScreen.IsOpen && !_director.Judge.IsReading && !_director.Judge.MessageHoldsMaze
                && !_director.Keys.View.Pending && !_director.Judge.AbyssPulling && !_director.Fragments.IsPuzzleOpen
                && !_director.Gates.IsRevealing && !_director.Combine.IsCombining && !_director.Inquiry.Conclusion.Active
                && !ModalInput.Blocks(Modal.Encounter);
        }

        /// <summary>
        /// 다음에 열 문의 질문을 보인다. 남은 문이 없으면 숨긴다.
        /// 디렉터의 다음 문과 화면 문구를 사용하며, 목표 글, 점 색, 표시, 문의 맥동을 바꾼다.
        /// </summary>
        private void RefreshGoal()
        {
            MazeGate gate = _director.Inquiry.NextGate(out string question);
            Pulse(gate);
            bool show = _showGoal && !string.IsNullOrEmpty(question);
            if (_goalRoot.activeSelf != show) _goalRoot.SetActive(show);
            if (!show) return;
            if (_goalDot.color != gate.LockedColor) _goalDot.color = gate.LockedColor;
            SetText(_goalTitle, Strings.Get("ui.hud_goal"));
            SetText(_goalText, _director.Client.Personalize(question));
        }

        /// <summary>
        /// 목표 문만 천천히 맥동하게 하고 앞서 맥동하던 문은 되돌린다.
        /// gate(없으면 null)와 시간, 맥동 설정값을 사용하며, 문의 투명도 배율과 _pulsing을 바꾼다.
        /// </summary>
        private void Pulse(MazeGate gate)
        {
            if (_pulsing != null && _pulsing != gate) _pulsing.PulseAlpha = 1f;
            _pulsing = gate;
            if (gate == null) return;
            float wave = 0.5f + 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f / _pulseSeconds);
            gate.PulseAlpha = Mathf.Lerp(_pulseMinAlpha, 1f, wave);
        }

        /// <summary>
        /// HUD가 숨어 있는 동안에도 새로 얻은 단서를 알아채고 먹은 자리를 기억한다.
        /// 단서 목록, 파편 위치, 주 카메라를 사용하며, _known, _newFlag, _pickScreen, _launchPending을 바꾼다.
        /// </summary>
        private void WatchPickup()
        {
            if (!_director.MazeStage || _director.CurrentMode != EyeMazeDirector.Mode.Gaze) return;
            IReadOnlyList<string> clues = _director.Inventory.Clues();
            foreach (string flag in clues)
            {
                if (_known.Contains(flag)) continue;
                _newFlag = flag;
                _newT = 0f;
                _launchPending = false;
                if (_arrival != null) _arrival.Cancel();
                // 미로가 다시 만들어지기 전의 자리를 써야 하므로 얻은 순간에 저장한다.
                foreach (MemoryFragment fragment in _director.Fragments.All)
                {
                    if (fragment.Flag != flag) continue;
                    _pickScreen = Camera.main.WorldToScreenPoint(fragment.transform.position);
                    _launchPending = true;
                    break;
                }
                if (!_launchPending) _newT = _newSeconds;
            }
            _known.Clear();
            _known.UnionWith(clues);
        }

        /// <summary>
        /// 가진 파편 수만큼 구슬을 보인다. 새 구슬은 빛이 닿은 뒤 생기고 제목과 함께 잠깐 키운다. 파편이 없으면 숨긴다.
        /// 단서 목록, 새 단서, _newT를 사용하며, 구슬 모습과 글을 바꾼다.
        /// </summary>
        private void RefreshBag()
        {
            ClueInventory inventory = _director.Inventory;
            int count = Mathf.Min(inventory.Clues().Count, _orbs.Length);
            _newT = Mathf.Max(0f, _newT - Time.deltaTime);

            if (_bagRoot.activeSelf != count > 0) _bagRoot.SetActive(count > 0);
            if (count == 0)
            {
                if (_arrival != null) _arrival.Cancel();
                return;
            }
            SetText(_bagTitle, Strings.Get("ui.hud_bag", ("count", inventory.Clues().Count)));
            SetText(_bagKey, Strings.Get("ui.hud_bag_key"));
            for (int i = 0; i < _orbs.Length; i++)
            {
                bool show = i < count;
                KeyGraphic orb = _orbs[i];
                if (orb.transform.parent.gameObject.activeSelf != show) orb.transform.parent.gameObject.SetActive(show);
                if (!show) continue;
                string flag = inventory.Clues()[i];
                orb.Seed = KeyGraphic.SeedOf(flag);
                orb.Broken = inventory.NeedsCombining(flag);
                orb.Portion = inventory.CluePortion(flag);
                bool isNew = flag == _newFlag;
                Color color = inventory.ClueColor(flag);
                if (isNew && _launchPending)
                {
                    _launchPending = false;
                    if (_arrival != null) _arrival.Begin(_pickScreen, orb.rectTransform, color);
                    else _newT = _newSeconds;
                }
                float glow = isNew ? NewPulse() : 0f;
                color.a *= Mathf.Lerp(_orbAlpha, 1f, glow);
                // 새 구슬은 갑자기 나타나지 않고 서서히 진해진다.
                if (isNew && _newT > 0f) color.a *= Mathf.Clamp01((1f - _newT / _newSeconds) * 3f);
                // 빛이 닿기 전에는 칸을 비워 둔다.
                if (isNew && _arrival != null && _arrival.IsFlying) color.a = 0f;
                if (orb.color != color) orb.color = color;
                orb.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _newScale, glow);
            }
            if (_arrival != null && _arrival.Tick(Time.deltaTime)) _newT = _newSeconds;

            float titleGlow = NewPulse();
            _bagTitle.color = Color.Lerp(_titleColor, _titleGlowColor, titleGlow);
            _bagTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _titleScale, titleGlow);
        }

        /// <summary>
        /// 새 구슬 강조의 세기를 서서히 커졌다 가라앉는 곡선으로 계산한다.
        /// _newT와 _newSeconds를 사용하며, 0에서 1 사이 값을 반환한다.
        /// </summary>
        private float NewPulse() => Mathf.Sin(_newT / _newSeconds * Mathf.PI);

        /// <summary>
        /// 글이 바뀔 때만 넣는다.
        /// label과 value를 사용하며, label의 글을 바꾼다.
        /// </summary>
        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
