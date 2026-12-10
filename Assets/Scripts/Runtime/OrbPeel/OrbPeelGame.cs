using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 겹 벗기기의 흐름. 겹마다 목표 점수가 있고, 손의 구슬을 눈 속에 박아 선택한 뒤 제출하면 시너지가 붙은 시도 점수가 스테이지 점수에 쌓인다.
    /// 시도를 다 쓴 뒤 스테이지 점수가 목표 이상이면 겹이 부서지고, 모자라면 라이프를 하나 잃고 시도를 더 받는다. 라이프를 모두 잃으면 게임 오버다.
    /// 화면은 OrbPeelView에 넘기고, 입력은 그 화면이 알리는 구슬 누름과 제출 신호로 받는다.
    /// </summary>
    public class OrbPeelGame : MonoBehaviour
    {
        // 겹을 받아 구슬을 누를 수 있는 중인지, 연출 중인지, 다 끝났는지
        private enum Phase { Playing, Busy, Done }
        // 겹을 깬 뒤 보상으로 고른 것
        private enum Reward { None, Hand, Select, Treasure }

        [Header("연결")]
        [SerializeField] private OrbPeelView _view;
        [Tooltip("공용 문구 표 (Data/Loc/UI.csv)")]
        [SerializeField] private TextAsset _stringsCsv;

        [Header("규칙")]
        [Tooltip("한 라운드의 겹(스테이지) 수. 화면의 원 선 수보다 클 수 없다. 겹은 안쪽 원부터 깨진다")]
        [SerializeField, Min(1)] private int _layerCount = 3;
        [Tooltip("라운드 수. 한 라운드의 겹을 모두 벗기면 유물을 고르고 다음 라운드가 이어진다. 마지막 라운드를 마치면 끝난다")]
        [SerializeField, Min(1)] private int _roundCount = 3;
        [Tooltip("라운드마다 목표 점수가 오르는 비율. 목표는 (1 + 라운드 번호 x 이 값)배가 된다. 첫 라운드는 1배다")]
        [SerializeField, Min(0f)] private float _roundTargetGrowth = 0.25f;
        [Tooltip("한 겹에서 점수를 낼 수 있는 시도 수")]
        [FormerlySerializedAs("_turnsPerLayer")]
        [SerializeField, Min(1)] private int _attemptsPerLayer = 3;
        [Tooltip("구슬에 적히는 가장 작은 숫자 (1~9)")]
        [SerializeField, Range(1, 9)] private int _minValue = 1;
        [Tooltip("구슬에 적히는 가장 큰 숫자 (1~9). 10 이상은 나오지 않는다")]
        [SerializeField, Range(1, 9)] private int _maxValue = 9;
        [Tooltip("처음 핸드(손에 드는 구슬 수). 구슬 칸 수보다 클 수 없다")]
        [SerializeField, Min(1)] private int _handSize = 5;
        [Tooltip("처음 선택(시도마다 손에서 새로 눈 속에 박을 수 있는 구슬 수). 핸드보다 작아야 고를 것이 생긴다")]
        [SerializeField, Min(1)] private int _maxBoard = 2;
        [Tooltip("겹을 깰 때마다 보상으로 핸드가 늘어나는 수")]
        [SerializeField, Min(1)] private int _handUpgrade = 1;
        [Tooltip("겹을 깰 때마다 보상으로 선택이 늘어나는 수")]
        [SerializeField, Min(1)] private int _selectUpgrade = 1;
        [Tooltip("한 겹에서 손의 구슬을 새로 뽑을 수 있는 횟수(리롤). 시도는 쓰지 않는다")]
        [SerializeField, Min(0)] private int _rerollsPerLayer = 2;
        [Tooltip("한 판의 라이프 수. 시도를 다 쓰고도 목표에 모자랄 때마다 하나씩 잃고, 모두 잃으면 게임 오버다")]
        [SerializeField, Min(1)] private int _maxLives = 3;
        [Tooltip("라이프를 잃을 때 그 겹에서 더 주는 시도 수")]
        [SerializeField, Min(1)] private int _attemptsOnFail = 1;
        [SerializeField] private OrbSynergyRules _rules = new OrbSynergyRules();

        [Header("목표 점수")]
        [Tooltip("스테이지마다 목표 점수를 정하는 비율(깨지는 순서대로, 안쪽 원부터). 목표는 구슬을 잘 골랐을 때 시도를 다 써서 얻는 점수에 이 비율을 곱한다. 클수록 어렵다")]
        [SerializeField] private float[] _targetRatios = { 0.6f, 0.75f, 0.9f };
        [Tooltip("목표 점수를 정할 때 해 보는 시험 판 수")]
        [SerializeField, Min(5)] private int _targetTrials = 40;

        [Header("확률과 보물")]
        [Tooltip("구슬의 감정과 숫자가 나올 기본 가중치")]
        [SerializeField] private OrbOddsSettings _oddsSettings = new OrbOddsSettings();
        [Tooltip("처음부터 가지고 시작하는 보물. 비워 두면 보물 없이 시작한다. 처음부터 다시 하면 이 목록으로 돌아간다")]
        [SerializeField] private List<OrbTreasure> _treasures = new List<OrbTreasure>();
        [Tooltip("한 라운드를 마치면 고를 수 있는 유물 후보. 이미 가진 유물은 나오지 않는다")]
        [SerializeField] private List<OrbTreasure> _treasurePool = new List<OrbTreasure>();
        [Tooltip("유물 창에 내놓는 유물 수")]
        [SerializeField, Range(1, 3)] private int _rewardTreasureCount = 3;

        private readonly List<string> _synergyLog = new List<string>();
        private readonly List<string> _tableLines = new List<string>();
        private readonly List<OrbCard> _hand = new List<OrbCard>();
        // 제출해 눈 속에 고정된 구슬과, 이번 시도에 새로 박은 구슬, 그 둘을 이은 눈 속 구슬 전체
        private readonly List<OrbCard> _pile = new List<OrbCard>();
        private readonly List<OrbCard> _selected = new List<OrbCard>();
        private readonly List<OrbCard> _inEye = new List<OrbCard>();
        // 제출할 때 점수를 보이는 단계(구슬마다 더하기, 보너스, 배수)
        private readonly List<OrbSynergyRules.Step> _steps = new List<OrbSynergyRules.Step>();
        // 손의 구슬을 넣어 본 계산에 쓰는 임시 목록
        private readonly List<OrbCard> _trial = new List<OrbCard>();
        private int[] _attemptScores = new int[0];
        // 가진 보물까지 반영한 확률과, 보물 없이 기본 가중치만 쓰는 확률(목표 점수를 정할 때 쓴다)
        private OrbOdds _odds;
        private OrbOdds _baseOdds;
        // 처음부터 가지고 시작하는 보물의 사본과 이번 보상 창에 나온 보물, 고른 보물 번호
        private List<OrbTreasure> _startTreasures;
        private readonly List<OrbTreasure> _offers = new List<OrbTreasure>();
        private int _offerPicked;
        private Phase _phase;
        private Reward _reward;
        private int _layer;
        private int _round;
        private int _target;
        private int _attemptIndex;
        private int _stageScore;
        // 이미 깬 겹들의 스테이지 점수 합
        private int _clearedScore;
        // 보상으로 늘어난 지금 핸드와 선택
        private int _handNow;
        private int _selectNow;
        // 지금 겹에서 남은 리롤 수
        private int _rerollsLeft;
        // 남은 라이프와 지금 겹에서 쓸 수 있는 시도 수(라이프를 잃으면 늘어난다)
        private int _lives;
        private int _attemptsNow;

        // 라이프를 잃은 뒤 다시 누를 수 있게 되기까지 잠시 멈추는 시간(초)
        private const float LIFE_LOST_PAUSE = 0.6f;
        // 목표 점수를 시험할 때 눈 속 구슬 수에 제한이 없음을 뜻하는 큰 수
        private const int NO_PILE_LIMIT = 99;

        // 지금 스테이지의 원 선 번호. 겹은 안쪽 원(번호가 큰 쪽)부터 깨진다.
        private int Ring => _layerCount - 1 - _layer;

        void Awake()
        {
            Strings.Load(_stringsCsv);
            _odds = new OrbOdds(_oddsSettings, _treasures);
            _baseOdds = new OrbOdds(_oddsSettings, new List<OrbTreasure>());
            _startTreasures = new List<OrbTreasure>(_treasures);
            _layerCount = Mathf.Min(_layerCount, _view.RingCount);
        }

        void Start()
        {
            _view.HandPicked += OnHandPicked;
            _view.BoardPicked += OnBoardPicked;
            _view.Submitted += OnSubmitted;
            _view.Rerolled += OnRerolled;
            _view.RewardHandPicked += OnRewardHand;
            _view.RewardSelectPicked += OnRewardSelect;
            _view.RewardTreasurePicked += OnRewardTreasure;
            _view.HandHovered += OnHandHovered;
            Restart();
        }

        void OnDestroy()
        {
            _view.HandPicked -= OnHandPicked;
            _view.BoardPicked -= OnBoardPicked;
            _view.Submitted -= OnSubmitted;
            _view.Rerolled -= OnRerolled;
            _view.RewardHandPicked -= OnRewardHand;
            _view.RewardSelectPicked -= OnRewardSelect;
            _view.RewardTreasurePicked -= OnRewardTreasure;
            _view.HandHovered -= OnHandHovered;
        }

        void OnValidate() => _maxValue = Mathf.Max(_maxValue, _minValue);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
        }

        /// <summary>
        /// 진행 중인 연출을 멈추고 점수와 핸드, 선택을 처음으로 되돌린 뒤 시작 유물을 고르고 첫 겹부터 다시 시작한다.
        /// 입력값은 없으며, 겹, 점수, 구슬, 가진 보물, 화면을 처음 상태로 바꾼다.
        /// </summary>
        private void Restart()
        {
            StopAllCoroutines();
            _treasures.Clear();
            _treasures.AddRange(_startTreasures);
            _view.Setup();
            _rules.FillTable(_tableLines);
            _view.SetSynergyTable(_tableLines);
            _handNow = Mathf.Min(_handSize, _view.HandSlotCount);
            _selectNow = Mathf.Min(_maxBoard, _view.BoardSlotCount);
            _clearedScore = 0;
            _layer = 0;
            _round = 0;
            _lives = _maxLives;
            _view.ShowLives(_lives, _maxLives);
            _view.ShowLayer(Ring, _layer + 1, _layerCount, _round + 1, _roundCount);
            _view.ShowMessage("");
            StartCoroutine(BeginRun());
        }

        /// <summary>
        /// 첫 겹 전에 시작 유물을 고르게 한 뒤 첫 겹을 시작한다.
        /// 유물 후보와 진행 단계를 사용하며, 가진 유물, 진행 단계, 첫 겹의 목표와 손을 바꾼다.
        /// </summary>
        private IEnumerator BeginRun()
        {
            _phase = Phase.Busy;
            _view.SetInputEnabled(false);
            yield return AskTreasure(Strings.Get("peel.treasure_start_title"));
            _phase = Phase.Playing;
            StartStage();
            _view.SetInputEnabled(true);
        }

        /// <summary>
        /// 지금 겹의 목표 점수를 정하고 점수와 시도를 처음으로 되돌려 새 핸드로 시작한다.
        /// _layer, _round, _targetRatios, 규칙 값을 사용하며, 목표, 시도, 점수, 손, 선택을 바꾼다. 라운드가 오를수록 목표 비율이 커진다. 목표는 보물 없이 기본 확률로 정하므로 보물은 같은 목표를 쉽게 넘기게 돕는다.
        /// </summary>
        private void StartStage()
        {
            float ratio = _layer < _targetRatios.Length ? _targetRatios[_layer] : _targetRatios[_targetRatios.Length - 1];
            ratio *= 1f + _round * _roundTargetGrowth;
            _target = OrbPeelDealer.EstimateTarget(_rules, _baseOdds, _minValue, _maxValue, _handNow, _selectNow, _attemptsPerLayer, NO_PILE_LIMIT, _targetTrials, ratio);
            RedealStage();
        }

        /// <summary>
        /// 지금 겹을 목표는 그대로 두고 새 핸드로 처음부터 다시 한다.
        /// 지금 핸드 수를 사용하며, 손, 선택, 시도와 스테이지 점수를 바꾸고 화면을 갱신한다.
        /// </summary>
        private void RedealStage()
        {
            _hand.Clear();
            _hand.AddRange(OrbPeelDealer.Draw(_odds, _handNow, _minValue, _maxValue));
            _pile.Clear();
            _selected.Clear();
            _rerollsLeft = _rerollsPerLayer;
            _attemptsNow = _attemptsPerLayer;
            _attemptScores = new int[_attemptsNow];
            _attemptIndex = 0;
            _stageScore = 0;
            RefreshOdds();
            Refresh();
        }

        /// <summary>
        /// 지금 겹의 숫자 범위와 가진 보물로 나올 확률 패널(게이지 바)을 다시 만든다.
        /// 숫자 범위와 _odds를 사용하며, 확률 패널을 바꾼다.
        /// </summary>
        private void RefreshOdds() => _view.ShowOdds(_odds, _minValue, _maxValue);

        /// <summary>
        /// 보물을 얻는다. 확률 패널이 바로 바뀌고, 그다음 뽑히는 구슬부터 바뀐 확률이 적용된다.
        /// treasure를 사용하며, 가진 보물 목록과 확률 패널을 바꾼다.
        /// </summary>
        public void AddTreasure(OrbTreasure treasure)
        {
            _treasures.Add(treasure);
            RefreshOdds();
        }

        /// <summary>
        /// 보물을 잃는다. 가진 보물에 없으면 아무것도 하지 않는다.
        /// treasure를 사용하며, 가진 보물 목록과 확률 패널을 바꾼다.
        /// </summary>
        public void RemoveTreasure(OrbTreasure treasure)
        {
            if (_treasures.Remove(treasure)) RefreshOdds();
        }

        /// <summary>
        /// 손, 눈 속 구슬, 이번 시도 점수, 목표, 점수 패널, 시너지, 남은 시도를 화면에 다시 보인다. 이번 시도 점수와 시너지는 눈 속 구슬 전체로 계산한다.
        /// 손, 고정된 구슬, 새로 박은 구슬, 점수와 목표를 사용하며, 화면의 모든 값을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            _inEye.Clear();
            _inEye.AddRange(_pile);
            _inEye.AddRange(_selected);
            int preview = _rules.Evaluate(_inEye, _synergyLog);
            // 계산 판의 마지막 줄은 합계다.
            if (_inEye.Count > 0) _synergyLog.Add(Strings.Get("peel.syn_total", ("total", preview)));
            bool canAdd = CanAdd();
            _view.ShowBoard(_inEye, Ring, _pile.Count);
            _view.ShowHand(_hand);
            _view.ShowPreview("");
            _view.ShowTarget(Ring, _target);
            _view.ShowSum(preview);
            _view.ShowTurns(_attemptsNow - _attemptIndex);
            _view.ShowSynergies(_synergyLog);
            _view.ShowCapacity(_handNow, _selected.Count, _selectNow, _inEye.Count);
            _view.ShowScores(_attemptScores, _attemptIndex, _stageScore, _target, _clearedScore + _stageScore);
            _view.SetSubmitInteractable(_phase == Phase.Playing && _inEye.Count > 0);
            _view.SetHandSelectable(canAdd);
            _view.SetReroll(_rerollsLeft, _phase == Phase.Playing && _rerollsLeft > 0);
        }

        /// <summary>
        /// 손의 구슬을 눈 속에 더 박을 수 있는지 판단한다. 이번 시도에 새로 박은 수가 선택에 못 미쳐야 한다. 눈 속 구슬 수 제한은 없고, 미리 놓아 둔 구슬 칸이 모자랄 때만 막는 안전장치가 있다.
        /// 새로 박은 구슬, 고정된 구슬, 선택, 구슬 칸 수를 사용하며, 더 박을 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanAdd() => _selected.Count < _selectNow && _pile.Count + _selected.Count < _view.BoardSlotCount;

        /// <summary>
        /// 손의 구슬을 눌렀을 때 눈 속에 박는다. 이번 시도에 새로 박을 수 있는 수가 찼거나 눈 속이 가득 찼으면 알리기만 한다.
        /// index(손에서의 번호)를 사용하며, 손과 새로 박은 구슬을 바꾼다.
        /// </summary>
        private void OnHandPicked(int index)
        {
            if (_phase != Phase.Playing || index < 0 || index >= _hand.Count) return;
            if (!CanAdd())
            {
                _view.ShowMessage(_selected.Count >= _selectNow
                    ? Strings.Get("peel.full", ("max", _selectNow))
                    : Strings.Get("peel.pile_full", ("max", _view.BoardSlotCount)));
                return;
            }
            _selected.Add(_hand[index]);
            _hand.RemoveAt(index);
            _view.ShowMessage("");
            Refresh();
        }

        /// <summary>
        /// 손의 구슬 위로 마우스가 올라오면 그 구슬을 눈 속에 넣었을 때 점수가 얼마나 느는지 계산해 미리 보인다. 벗어나거나 더 넣을 수 없으면 지운다.
        /// index(손에서의 번호, 벗어나면 -1)를 사용하며, 화면의 미리보기 글을 바꾼다.
        /// </summary>
        private void OnHandHovered(int index)
        {
            if (_phase != Phase.Playing || index < 0 || index >= _hand.Count || !CanAdd())
            {
                _view.ShowPreview("");
                return;
            }
            _trial.Clear();
            _trial.AddRange(_inEye);
            _trial.Add(_hand[index]);
            int gain = _rules.Evaluate(_trial) - _rules.Evaluate(_inEye);
            _view.ShowPreview(Strings.Get("peel.preview", ("gain", gain)));
        }

        /// <summary>
        /// 눈 속 구슬을 눌렀을 때, 이번 시도에 새로 박은 구슬이면 손으로 되돌리고 제출해 고정된 구슬이면 알리기만 한다.
        /// index(눈 속 구슬에서의 번호, 앞쪽이 고정된 구슬)를 사용하며, 손과 새로 박은 구슬을 바꾼다.
        /// </summary>
        private void OnBoardPicked(int index)
        {
            if (_phase != Phase.Playing || index < 0 || index >= _inEye.Count) return;
            if (index < _pile.Count)
            {
                _view.ShowMessage(Strings.Get("peel.locked"));
                return;
            }
            int selectedIndex = index - _pile.Count;
            _hand.Add(_selected[selectedIndex]);
            _selected.RemoveAt(selectedIndex);
            _view.ShowMessage("");
            Refresh();
        }

        /// <summary>
        /// 제출 버튼을 눌렀을 때 점수를 세는 연출과 확정을 시작한다. 이미 연출 중이거나 눈 속에 구슬이 없으면 아무것도 하지 않는다.
        /// 진행 단계와 눈 속 구슬 수를 사용하며, SubmitRoutine을 시작한다.
        /// </summary>
        private void OnSubmitted()
        {
            if (_phase != Phase.Playing || _pile.Count + _selected.Count == 0) return;
            StartCoroutine(SubmitRoutine());
        }

        /// <summary>
        /// 눈 속 구슬을 하나씩 튀게 하며 점수를 세고, 눈 속 구슬 전체의 점수를 이번 시도 점수로 확정해 스테이지 점수에 더한다. 새로 박은 구슬은 눈 속에 고정되어 남고 손은 새 구슬로 다시 채워진다.
        /// 고정된 구슬, 새로 박은 구슬과 규칙을 사용하며, 시도 점수, 스테이지 점수, 시도 수, 고정된 구슬, 손을 바꾸고, 시도를 다 썼으면 최종 스테이지 점수가 목표 이상일 때 겹을 깨고 모자라면 다시 한다.
        /// </summary>
        private IEnumerator SubmitRoutine()
        {
            _phase = Phase.Busy;
            _view.SetInputEnabled(false);
            _view.SetSubmitInteractable(false);
            _view.SetReroll(_rerollsLeft, false);
            _inEye.Clear();
            _inEye.AddRange(_pile);
            _inEye.AddRange(_selected);
            // 점수는 계산 판과 같은 순서(구슬마다 더하기, 보너스, 배수)의 단계로 보인다.
            int score = _rules.Evaluate(_inEye, null, _steps);
            yield return _view.PlayScoreSequence(_steps, _stageScore, _target);

            _attemptScores[_attemptIndex] = score;
            _attemptIndex++;
            _stageScore += score;
            int used = _selected.Count;
            _pile.AddRange(_selected);
            _selected.Clear();
            _hand.AddRange(OrbPeelDealer.Draw(_odds, used, _minValue, _maxValue));
            // 겹을 깰지는 시도를 다 쓴 뒤 최종 스테이지 점수로만 정한다. 중간에 목표를 넘겨도 남은 시도로 더 쌓을 수 있다.
            bool lastAttempt = _attemptIndex >= _attemptsNow;
            if (!lastAttempt) _phase = Phase.Playing;
            Refresh();
            _view.PlaySubmitFx(score);
            if (!lastAttempt)
            {
                _view.SetInputEnabled(true);
                _view.ShowMessage(Strings.Get(_stageScore >= _target ? "peel.scored_reached" : "peel.scored", ("score", score)));
                yield break;
            }
            _view.ShowMessage(Strings.Get("peel.scored", ("score", score)));
            if (_stageScore >= _target) StartCoroutine(ClearLayer());
            else StartCoroutine(LoseLife());
        }

        /// <summary>
        /// 한 겹을 부수고 안쪽 겹으로 넘어간다. 라운드의 마지막 겹이면 유물을 고른 뒤 다음 라운드의 첫 겹으로 가고, 마지막 라운드면 끝낸다.
        /// _layer, _round와 점수를 사용하며, 진행 단계, 깬 겹의 점수 합, 겹과 라운드 번호, 화면을 바꾼다.
        /// </summary>
        private IEnumerator ClearLayer()
        {
            _phase = Phase.Busy;
            _view.SetInputEnabled(false);
            _view.SetSubmitInteractable(false);
            _clearedScore += _stageScore;
            _stageScore = 0;
            _view.ShowScores(_attemptScores, _attemptIndex, _clearedScore, _target, _clearedScore);
            _view.ShowMessage(Strings.Get("peel.cleared"));
            yield return _view.Peel(Ring);
            _layer++;
            if (_layer >= _layerCount)
            {
                // 라운드의 마지막 겹: 마지막 라운드면 끝, 아니면 유물을 고르고 새 라운드를 연다.
                if (_round + 1 >= _roundCount)
                {
                    _phase = Phase.Done;
                    _view.ShowDone();
                    _view.ShowMessage(Strings.Get("peel.done", ("total", _clearedScore)));
                    yield break;
                }
                yield return AskTreasure(Strings.Get("peel.treasure_title", ("round", _round + 1)));
                _round++;
                _layer = 0;
                _view.RestoreRings();
            }
            else
            {
                yield return AskReward();
            }
            _view.ShowLayer(Ring, _layer + 1, _layerCount, _round + 1, _roundCount);
            _phase = Phase.Playing;
            StartStage();
            _view.ShowMessage("");
            _view.SetInputEnabled(true);
        }

        /// <summary>
        /// 겹을 깬 뒤 핸드 늘리기와 선택 늘리기 중 하나를 고를 때까지 기다리고, 고른 것을 적용한다. 둘 다 더 늘릴 수 없으면 바로 넘어간다.
        /// 지금 핸드와 선택, 구슬 칸 수를 사용하며, 지금 핸드와 선택을 바꾼다.
        /// </summary>
        private IEnumerator AskReward()
        {
            int handNext = Mathf.Min(_handNow + _handUpgrade, _view.HandSlotCount);
            int selectNext = Mathf.Min(_selectNow + _selectUpgrade, _view.BoardSlotCount);
            if (handNext == _handNow && selectNext == _selectNow) yield break;

            _reward = Reward.None;
            _view.ShowReward(_handNow, handNext, _selectNow, selectNext);
            while (_reward == Reward.None) yield return null;
            _view.HideReward();

            if (_reward == Reward.Hand) _handNow = handNext;
            else _selectNow = selectNext;
        }

        /// <summary>
        /// 유물 창을 열어 유물 후보 중 하나를 고를 때까지 기다리고, 고른 유물을 가진다. 내놓을 유물이 하나도 없으면 바로 넘어간다.
        /// title(유물 창 제목), 유물 후보, 가진 유물, 내놓을 수를 사용하며, 가진 유물과 확률 패널을 바꾼다.
        /// </summary>
        private IEnumerator AskTreasure(string title)
        {
            PickOffers();
            if (_offers.Count == 0) yield break;

            _reward = Reward.None;
            _view.ShowTreasureChoice(title, _offers);
            while (_reward == Reward.None) yield return null;
            _view.HideTreasureChoice();
            AddTreasure(_offers[_offerPicked]);
        }

        /// <summary>
        /// 유물 후보에서 아직 안 가진 유물을 무작위로 골라 유물 창에 내놓을 목록을 만든다. 후보가 모자라면 있는 만큼만 만든다.
        /// 보물 후보, 가진 보물, 내놓을 수를 사용하며, _offers를 바꾼다.
        /// </summary>
        private void PickOffers()
        {
            _offers.Clear();
            var candidates = new List<OrbTreasure>();
            foreach (OrbTreasure treasure in _treasurePool)
                if (treasure != null && !_treasures.Contains(treasure) && !candidates.Contains(treasure)) candidates.Add(treasure);
            while (_offers.Count < _rewardTreasureCount && candidates.Count > 0)
            {
                int pick = UnityEngine.Random.Range(0, candidates.Count);
                _offers.Add(candidates[pick]);
                candidates.RemoveAt(pick);
            }
        }

        /// <summary>
        /// 보상 창에서 핸드 늘리기를 골랐다고 기억한다.
        /// 입력값은 없으며, _reward를 바꾼다.
        /// </summary>
        private void OnRewardHand() => _reward = Reward.Hand;

        /// <summary>
        /// 보상 창에서 선택 늘리기를 골랐다고 기억한다.
        /// 입력값은 없으며, _reward를 바꾼다.
        /// </summary>
        private void OnRewardSelect() => _reward = Reward.Select;

        /// <summary>
        /// 유물 창에서 유물을 골랐다고 기억한다. 내놓은 유물 수를 벗어난 번호는 무시한다.
        /// index(내놓은 보물에서의 번호)를 사용하며, _reward와 고른 번호를 바꾼다.
        /// </summary>
        private void OnRewardTreasure(int index)
        {
            if (index < 0 || index >= _offers.Count) return;
            _offerPicked = index;
            _reward = Reward.Treasure;
        }

        /// <summary>
        /// 시도를 다 쓰고도 목표 점수에 모자라면 라이프를 하나 잃는다. 라이프가 남았으면 그 겹에서 시도를 더 받아 이어서 하고(눈 속 구슬, 점수, 손, 목표는 그대로), 모두 잃었으면 게임 오버다.
        /// 라이프, 더 주는 시도 수, 점수를 사용하며, 라이프, 쓸 수 있는 시도 수, 진행 단계, 화면을 바꾼다.
        /// </summary>
        private IEnumerator LoseLife()
        {
            _phase = Phase.Busy;
            _view.SetInputEnabled(false);
            _view.SetSubmitInteractable(false);
            _lives--;
            _view.ShowLives(_lives, _maxLives);
            _view.Shake();
            if (_lives <= 0)
            {
                _phase = Phase.Done;
                _view.ShowGameOver(_clearedScore + _stageScore);
                _view.ShowMessage("");
                yield break;
            }
            _view.ShowMessage(Strings.Get("peel.life_lost", ("extra", _attemptsOnFail)));
            _attemptsNow += _attemptsOnFail;
            System.Array.Resize(ref _attemptScores, _attemptsNow);
            yield return new WaitForSecondsRealtime(LIFE_LOST_PAUSE);
            _phase = Phase.Playing;
            _view.SetInputEnabled(true);
            Refresh();
        }

        /// <summary>
        /// 리롤 버튼을 눌렀을 때 남은 리롤이 있으면 눈을 깜빡이며 손의 구슬을 새로 뽑는다. 시도는 쓰지 않는다.
        /// 남은 리롤 수와 진행 단계를 사용하며, 남은 리롤 수를 줄이고 손과 화면을 바꾼다.
        /// </summary>
        private void OnRerolled()
        {
            if (_phase != Phase.Playing || _rerollsLeft <= 0) return;
            StartCoroutine(RerollHand());
        }

        /// <summary>
        /// 눈이 감기는 사이 손의 구슬을 새로 뽑는다. 이번 시도에 새로 박은 구슬과 눈 속에 고정된 구슬은 그대로 둔다.
        /// 진행 단계, 남은 리롤 수, 손을 바꾸고, 눈이 감긴 순간 RedrawHand로 손을 다시 뽑는다.
        /// </summary>
        private IEnumerator RerollHand()
        {
            _phase = Phase.Busy;
            _rerollsLeft--;
            _view.SetInputEnabled(false);
            _view.SetSubmitInteractable(false);
            _view.ShowMessage(Strings.Get("peel.rerolled"));
            yield return _view.Blink(RedrawHand);
            _view.SetInputEnabled(true);
            _phase = Phase.Playing;
            Refresh();
        }

        /// <summary>
        /// 손의 구슬을 모두 버리고 핸드 수에서 이번 시도에 새로 박은 수를 뺀 만큼 새로 뽑는다.
        /// 지금 핸드 수, 새로 박은 구슬 수, 확률을 사용하며, 손을 바꾸고 화면을 갱신한다.
        /// </summary>
        private void RedrawHand()
        {
            _hand.Clear();
            _hand.AddRange(OrbPeelDealer.Draw(_odds, Mathf.Max(0, _handNow - _selected.Count), _minValue, _maxValue));
            Refresh();
        }
    }
}
