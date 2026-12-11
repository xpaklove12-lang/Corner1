using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace MemoryRoute
{
    /// <summary>
    /// 기억 경로 재설정 흐름을 맡는다. 분기점 상태로 장면 순서를 정해 경로 선을 그리고(ROUTE-01, 02),
    /// 재생으로 빛을 경로에 따라 보내 장면과 독백을 보여주며(ROUTE-03, 04),
    /// 진실한 순서로 재생이 끝나면 기억을 완성한다(ROUTE-05).
    /// </summary>
    public class MemoryRouteController : MonoBehaviour
    {
        private const string START_POINT_NAME = "시작점";

        [Header("의뢰 데이터")]
        [Tooltip("장면 목록. 순서는 '노드 표시' 목록과 같은 번호로 짝지어진다.")]
        [SerializeField] private List<MemoryScene> _scenes = new List<MemoryScene>
        {
            new MemoryScene(
                "잠금",
                "문고리를 쥔 손. 소매 끝이 젖어 물이 떨어진다. 문 너머로 작은 울음소리.",
                "\"나는 문을 잠갔다.\"",
                new MonologueVariant(START_POINT_NAME, "\"나는 아이를 방에 가뒀다. 그게 처음이었다.\""),
                new MonologueVariant("울음", "\"연기가 들어오지 않게, 문을 막았다.\"")),
            new MemoryScene(
                "울음",
                "문이 열린 방 안에서 아이가 운다. 창이 붉게 물들어 있다.",
                "\"아이가 울고 있었다.\"",
                new MonologueVariant("잠금", "\"내가 가둬서, 아이가 울었다.\""),
                new MonologueVariant("소매", "\"물을 뿌리고 돌아오니 아이가 울고 있었다.\"")),
            new MemoryScene(
                "불빛",
                "창밖이 붉다. 연기 냄새. 부엌 쪽에서 소리가 난다.",
                "\"창밖이 밝았다.\""),
            new MemoryScene(
                "소매",
                "양동이를 든 팔. 소매가 흠뻑 젖는다.",
                "\"소매가 젖었다.\""),
        };
        [Tooltip("묶음 X의 장면 이름. 분기점 2가 켜지면 이 묶음 안의 순서가 뒤집힌다.")]
        [SerializeField] private List<string> _groupX = new List<string> { "잠금", "울음" };
        [Tooltip("묶음 Y의 장면 이름.")]
        [SerializeField] private List<string> _groupY = new List<string> { "불빛", "소매" };
        [SerializeField] private List<string> _truthOrder = new List<string> { "불빛", "소매", "울음", "잠금" };
        [SerializeField, TextArea(1, 3)] private string _finalMonologue = "\"가둔 게 아니었어. 지키려고 닫은 거였어.\"";

        [Header("경로 연결")]
        [SerializeField] private RectTransform _startPoint;
        [SerializeField] private RectTransform _endPoint;
        [Tooltip("'장면 목록'과 같은 번호의 노드 표시.")]
        [SerializeField] private List<MemoryNodeView> _nodeViews = new List<MemoryNodeView>();
        [Tooltip("분기점 1: 꺼짐이면 묶음 X가 먼저, 켜짐이면 묶음 Y가 먼저.")]
        [SerializeField] private RouteJunctionView _groupOrderJunction;
        [Tooltip("분기점 2: 켜짐이면 묶음 X 안의 순서가 뒤집힌다.")]
        [SerializeField] private RouteJunctionView _groupXOrderJunction;
        [SerializeField] private RouteLineGraphic _routeLine;
        [Tooltip("재생 때 경로를 따라 움직이는 빛 점. 경로 선과 같은 부모 아래에 둔다.")]
        [SerializeField] private RectTransform _lightDot;
        [SerializeField] private Button _playButton;

        [Header("재생")]
        [Tooltip("빛 점의 이동 속도 (캔버스 단위/초).")]
        [SerializeField, Min(1f)] private float _lightSpeed = 450f;
        [Tooltip("클릭하지 않을 때 장면이 펼쳐져 있는 시간 (초).")]
        [SerializeField, Min(0.1f)] private float _sceneHoldSeconds = 5f;

        [Header("기억 완성")]
        [SerializeField] private List<ColorRestoreTarget> _colorRestoreTargets = new List<ColorRestoreTarget>();
        [SerializeField, Min(0.01f)] private float _colorRestoreDuration = 3f;
        [SerializeField] private TMP_Text _finalMonologueText;
        [SerializeField, Min(0.01f)] private float _finalMonologueFadeDuration = 1.5f;

        [Header("상태")]
        private readonly List<int> _currentOrder = new List<int>();
        private readonly List<Vector2> _linePoints = new List<Vector2>();
        private bool _isPlaying;
        private bool _isCompleted;

        void Awake()
        {
            _playButton.onClick.AddListener(HandlePlayClicked);
            _groupOrderJunction.Clicked += HandleJunctionClicked;
            _groupXOrderJunction.Clicked += HandleJunctionClicked;
        }

        void Start()
        {
            for (int i = 0; i < _nodeViews.Count; i++)
            {
                _nodeViews[i].SetSceneName(_scenes[i].Name);
            }

            // 처음 들어오면 두 분기점 모두 꺼진 상태로 시작한다.
            _groupOrderJunction.SetOn(false);
            _groupXOrderJunction.SetOn(false);
            _lightDot.gameObject.SetActive(false);
            _finalMonologueText.gameObject.SetActive(false);

            RefreshRoute();
        }

        void OnDestroy()
        {
            _playButton.onClick.RemoveListener(HandlePlayClicked);
            _groupOrderJunction.Clicked -= HandleJunctionClicked;
            _groupXOrderJunction.Clicked -= HandleJunctionClicked;
        }

        void OnValidate()
        {
            ValidateData();
        }

        /// <summary>
        /// 분기점 클릭을 받아, 재생 중이나 완성 뒤가 아니면 그 분기점 junction의 상태를 뒤집고 경로를 다시 그린다.
        /// </summary>
        private void HandleJunctionClicked(RouteJunctionView junction)
        {
            if (_isPlaying || _isCompleted)
            {
                return;
            }

            junction.SetOn(!junction.IsOn);
            RefreshRoute();
        }

        /// <summary>
        /// 재생 버튼 클릭을 받아, 재생 중이나 완성 뒤가 아니면 재생을 시작한다.
        /// </summary>
        private void HandlePlayClicked()
        {
            if (_isPlaying || _isCompleted)
            {
                return;
            }

            StartCoroutine(PlayRoute());
        }

        /// <summary>
        /// 분기점 상태로 현재 장면 순서 _currentOrder를 다시 계산하고,
        /// 시작점 → 노드들 → 끝점을 잇는 점 목록으로 경로 선을 다시 그린다.
        /// </summary>
        private void RefreshRoute()
        {
            BuildCurrentOrder();

            _linePoints.Clear();
            _linePoints.Add(ToLineSpace(_startPoint));
            foreach (int sceneIndex in _currentOrder)
            {
                _linePoints.Add(ToLineSpace(_nodeViews[sceneIndex].RectTransform));
            }
            _linePoints.Add(ToLineSpace(_endPoint));

            _routeLine.SetPoints(_linePoints);
        }

        /// <summary>
        /// 분기점 1로 묶음 순서를, 분기점 2로 묶음 X 안의 순서를 정해 _currentOrder에 장면 번호로 채운다.
        /// </summary>
        private void BuildCurrentOrder()
        {
            List<string> groupX = new List<string>(_groupX);
            if (_groupXOrderJunction.IsOn)
            {
                groupX.Reverse();
            }

            List<string> first = _groupOrderJunction.IsOn ? _groupY : groupX;
            List<string> second = _groupOrderJunction.IsOn ? groupX : _groupY;

            _currentOrder.Clear();
            AddSceneIndices(first);
            AddSceneIndices(second);
        }

        /// <summary>
        /// 장면 이름 목록 sceneNames를 장면 번호로 바꿔 _currentOrder 뒤에 붙인다.
        /// </summary>
        private void AddSceneIndices(List<string> sceneNames)
        {
            foreach (string sceneName in sceneNames)
            {
                _currentOrder.Add(FindSceneIndex(sceneName));
            }
        }

        /// <summary>
        /// 이름이 sceneName인 장면의 번호를 반환한다. 없으면 -1을 반환한다.
        /// </summary>
        private int FindSceneIndex(string sceneName)
        {
            return _scenes.FindIndex(scene => scene.Name == sceneName);
        }

        /// <summary>
        /// target의 화면 위치를 경로 선의 로컬 좌표로 바꿔 반환한다.
        /// </summary>
        private Vector2 ToLineSpace(RectTransform target)
        {
            return _routeLine.rectTransform.InverseTransformPoint(target.position);
        }

        /// <summary>
        /// 빛 점을 시작점에서 현재 순서대로 노드에 보내 장면을 펼치고, 끝점에 닿으면 정답을 확인한다.
        /// 재생 동안 _isPlaying을 켜고 재생 버튼을 잠근다.
        /// </summary>
        private IEnumerator PlayRoute()
        {
            _isPlaying = true;
            _playButton.interactable = false;

            List<int> order = new List<int>(_currentOrder);
            _lightDot.gameObject.SetActive(true);
            _lightDot.localPosition = ToDotSpace(_startPoint);

            string previousSceneName = START_POINT_NAME;
            foreach (int sceneIndex in order)
            {
                MemoryNodeView nodeView = _nodeViews[sceneIndex];
                MemoryScene scene = _scenes[sceneIndex];

                yield return MoveLightTo(nodeView.RectTransform);
                yield return nodeView.Expand(scene.Description, scene.GetMonologue(previousSceneName));
                yield return WaitForAdvance();
                yield return nodeView.Collapse();

                previousSceneName = scene.Name;
            }

            yield return MoveLightTo(_endPoint);
            _lightDot.gameObject.SetActive(false);
            _isPlaying = false;

            if (IsTruthOrder(order))
            {
                yield return CompleteMemory();
            }
            else
            {
                // 틀린 순서는 판정 표시 없이 경로 화면으로 돌아간다.
                _playButton.interactable = true;
            }
        }

        /// <summary>
        /// target의 화면 위치를 빛 점 부모의 로컬 좌표로 바꿔 반환한다.
        /// </summary>
        private Vector3 ToDotSpace(RectTransform target)
        {
            return _lightDot.parent.InverseTransformPoint(target.position);
        }

        /// <summary>
        /// 빛 점을 현재 위치에서 target 위치까지 _lightSpeed 속도로 옮긴다.
        /// </summary>
        private IEnumerator MoveLightTo(RectTransform target)
        {
            Vector3 destination = ToDotSpace(target);
            while (_lightDot.localPosition != destination)
            {
                _lightDot.localPosition = Vector3.MoveTowards(_lightDot.localPosition, destination, _lightSpeed * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>
        /// 펼쳐진 장면을 _sceneHoldSeconds초 동안 유지하되, 그 사이 클릭이 들어오면 바로 끝낸다.
        /// </summary>
        private IEnumerator WaitForAdvance()
        {
            // 펼침 직전 프레임의 클릭이 넘김으로 이어지지 않게 한 프레임 쉰다.
            yield return null;

            float elapsed = 0f;
            while (elapsed < _sceneHoldSeconds)
            {
                if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// 재생한 순서 order가 진실한 순서 _truthOrder와 장면 이름까지 모두 같은지 반환한다.
        /// </summary>
        private bool IsTruthOrder(List<int> order)
        {
            if (order.Count != _truthOrder.Count)
            {
                return false;
            }

            for (int i = 0; i < order.Count; i++)
            {
                if (_scenes[order[i]].Name != _truthOrder[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 기억을 완성한다. 분기점과 재생 버튼을 잠그고, 대상 그래픽의 색을 회색에서 따뜻한 색으로 천천히 바꾼 뒤
        /// 마지막 독백을 진실 버전으로 서서히 보여준다. _isCompleted를 켠다.
        /// </summary>
        private IEnumerator CompleteMemory()
        {
            _isCompleted = true;
            _playButton.interactable = false;
            _groupOrderJunction.SetInteractable(false);
            _groupXOrderJunction.SetInteractable(false);

            Color[] startColors = new Color[_colorRestoreTargets.Count];
            for (int i = 0; i < _colorRestoreTargets.Count; i++)
            {
                startColors[i] = _colorRestoreTargets[i].Graphic.color;
            }

            float elapsed = 0f;
            while (elapsed < _colorRestoreDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _colorRestoreDuration);
                for (int i = 0; i < _colorRestoreTargets.Count; i++)
                {
                    _colorRestoreTargets[i].Graphic.color = Color.Lerp(startColors[i], _colorRestoreTargets[i].WarmColor, t);
                }
                yield return null;
            }

            _finalMonologueText.text = _finalMonologue;
            _finalMonologueText.alpha = 0f;
            _finalMonologueText.gameObject.SetActive(true);

            elapsed = 0f;
            while (elapsed < _finalMonologueFadeDuration)
            {
                elapsed += Time.deltaTime;
                _finalMonologueText.alpha = Mathf.Clamp01(elapsed / _finalMonologueFadeDuration);
                yield return null;
            }
        }

        /// <summary>
        /// Inspector 입력값을 검사한다. 묶음 X와 Y가 모든 장면을 한 번씩 담는지,
        /// 진실한 순서와 노드 표시 수가 장면 수와 맞는지 확인하고, 어긋나면 경고를 남긴다.
        /// </summary>
        private void ValidateData()
        {
            HashSet<string> groupedNames = new HashSet<string>();
            foreach (string sceneName in _groupX)
            {
                CheckGroupedName(sceneName, groupedNames);
            }
            foreach (string sceneName in _groupY)
            {
                CheckGroupedName(sceneName, groupedNames);
            }

            if (groupedNames.Count != _scenes.Count)
            {
                Debug.LogWarning($"[MemoryRoute] 묶음 X와 Y가 담은 장면 수({groupedNames.Count})가 장면 수({_scenes.Count})와 다르다.", this);
            }

            if (_truthOrder.Count != _scenes.Count)
            {
                Debug.LogWarning($"[MemoryRoute] 진실한 순서의 길이({_truthOrder.Count})가 장면 수({_scenes.Count})와 다르다.", this);
            }

            if (_nodeViews.Count != _scenes.Count)
            {
                Debug.LogWarning($"[MemoryRoute] 노드 표시 수({_nodeViews.Count})가 장면 수({_scenes.Count})와 다르다.", this);
            }
        }

        /// <summary>
        /// 묶음에 든 장면 이름 sceneName이 장면 목록에 있고 다른 곳에 중복되지 않는지 확인하고 groupedNames에 더한다.
        /// </summary>
        private void CheckGroupedName(string sceneName, HashSet<string> groupedNames)
        {
            if (FindSceneIndex(sceneName) < 0)
            {
                Debug.LogWarning($"[MemoryRoute] 묶음의 장면 이름 '{sceneName}'이 장면 목록에 없다.", this);
            }

            if (!groupedNames.Add(sceneName))
            {
                Debug.LogWarning($"[MemoryRoute] 장면 '{sceneName}'이 묶음에 두 번 들어 있다.", this);
            }
        }
    }
}
