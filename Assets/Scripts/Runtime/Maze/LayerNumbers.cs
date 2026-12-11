using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 미로 층마다 숫자 하나를 위쪽 12시 방향 줄 위에 보인다. 눈이 감길 때 숫자를 새로 뽑고, 눈꺼풀이 덮인 만큼 흐리게 한다.
    /// 숫자는 화면 위쪽에 고정되어 미로가 깜빡임으로 돌아가도 같이 돌지 않는다.
    /// </summary>
    public class LayerNumbers : MonoBehaviour
    {
        // 숫자를 뽑는 범위의 위쪽 한계
        private const int VALUE_LIMIT = 10000;

        [Header("연결")]
        [Tooltip("글자 전체의 투명도를 맡는다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("층마다 숫자 하나씩. 앞쪽일수록 바깥 층이다")]
        [SerializeField] private TMP_Text[] _labels = new TMP_Text[0];

        [Header("숫자")]
        [Tooltip("뽑는 숫자의 가장 작은 값")]
        [SerializeField, Min(0)] private int _minValue = 1;
        [Tooltip("뽑는 숫자의 가장 큰 값 (최대 10000)")]
        [SerializeField, Range(1, VALUE_LIMIT)] private int _maxValue = 9;

        [Header("자리")]
        [Tooltip("층 가운데 반지름 위치에서 글자를 옮기는 양 (캔버스 단위)")]
        [SerializeField] private Vector2 _offset;

        private EyeMazeDirector _director;
        private EyeMazeBlink _blink;
        private EyeMazeDive _dive;
        private DoorScreen _doorScreen;
        private Camera _camera;
        private int[] _values;
        private int _seenClosed;
        private int _seenReset;

        void Awake()
        {
            // 씬 오브젝트는 프리팹에 저장할 수 없으므로 연결 없이 놓아도 동작하게 찾는다.
            _director = FindFirstObjectByType<EyeMazeDirector>();
            _blink = FindFirstObjectByType<EyeMazeBlink>();
            _dive = FindFirstObjectByType<EyeMazeDive>();
            _doorScreen = FindFirstObjectByType<DoorScreen>(FindObjectsInactive.Include);
            _camera = Camera.main;
            _values = new int[_labels.Length];
            _seenReset = _director.ResetCount;
            _seenClosed = _blink != null ? _blink.ClosedCount : 0;
            Roll();
        }

        void OnValidate() => _maxValue = Mathf.Max(_maxValue, _minValue);

        void Update()
        {
            SyncValues();
            bool show = CanShow();
            float alpha = show ? 1f - (_blink != null ? _blink.Amount : 0f) : 0f;
            if (!Mathf.Approximately(_group.alpha, alpha)) _group.alpha = alpha;
            if (show) Place();
        }

        /// <summary>
        /// 눈이 새로 감겼거나 상담이 처음부터 다시 시작됐으면 숫자를 새로 뽑는다.
        /// 깜빡임의 감긴 횟수와 디렉터의 다시 시작 횟수를 사용하며, 본 횟수와 숫자를 바꾼다.
        /// </summary>
        private void SyncValues()
        {
            int closed = _blink != null ? _blink.ClosedCount : 0;
            if (closed == _seenClosed && _director.ResetCount == _seenReset) return;
            _seenClosed = closed;
            _seenReset = _director.ResetCount;
            Roll();
        }

        /// <summary>
        /// 층마다 숫자를 최솟값과 최댓값 사이에서 새로 뽑는다. 같은 숫자가 겹쳐도 된다.
        /// _minValue와 _maxValue를 사용하며, _values를 바꾼다.
        /// </summary>
        private void Roll()
        {
            for (int i = 0; i < _values.Length; i++) _values[i] = Random.Range(_minValue, _maxValue + 1);
        }

        /// <summary>
        /// 숫자를 보일 때인지 판단한다. 미로를 걷는 중이 아니거나 대화, 파편 글, 문 연출, 파고들기, 심연이면 숨긴다.
        /// 디렉터의 모드와 연출 상태, 문 화면, 파고들기 장면을 사용하며, 보일 때면 true를 반환한다.
        /// </summary>
        private bool CanShow()
        {
            EyeMazeDirector director = _director;
            return director.Maze != null && director.AcceptInput && director.MazeStage && director.CurrentMode == EyeMazeDirector.Mode.Gaze
                && !director.Judge.InAbyss && !director.Judge.IsReading && !director.Judge.AbyssPulling
                && !_doorScreen.IsOpen && (_dive == null || !_dive.IsPlaying)
                && !director.Keys.View.Pending && !director.Fragments.IsPuzzleOpen
                && !director.Gates.IsRevealing && !director.Combine.IsCombining && !director.Inquiry.Conclusion.Active
                && !ModalInput.Blocks(Modal.Encounter);
        }

        /// <summary>
        /// 지금 깊이의 층마다 글자를 그 층 가운데 반지름의 12시 방향 자리에 놓고 숫자를 쓴다. 층이 모자라면 남는 글자는 끈다.
        /// 미로의 중심과 반지름, 주 카메라, _values, _offset을 사용하며, 글자의 앵커와 글을 바꾼다.
        /// </summary>
        private void Place()
        {
            IrisMaze maze = _director.Maze;
            Transform mazeTransform = maze.transform;
            int firstLayer = maze.LayerOfRing(maze.DepthFirstRing);
            int lastLayer = maze.LayerOfRing(maze.DepthLastRing);
            for (int i = 0; i < _labels.Length; i++)
            {
                TMP_Text label = _labels[i];
                int layer = firstLayer + i;
                bool has = layer <= lastLayer;
                if (label.gameObject.activeSelf != has) label.gameObject.SetActive(has);
                if (!has) continue;
                // 미로가 돌아도 숫자는 돌지 않도록 미로의 회전이 아닌 월드 위쪽으로 떨어뜨린다.
                float radius = LayerRadius(maze, layer);
                Vector3 world = mazeTransform.position + Vector3.up * (radius * mazeTransform.lossyScale.y);
                Vector2 view = _camera.WorldToViewportPoint(world);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = view;
                rect.anchorMax = view;
                rect.anchoredPosition = _offset;
                string text = _values[i].ToString();
                if (label.text != text) label.text = text;
            }
        }

        /// <summary>
        /// 층의 가운데 반지름을 계산한다. 층의 가장 바깥 고리의 바깥 반지름과 가장 안쪽 고리의 안쪽 반지름 사이다.
        /// maze와 층 번호 layer를 사용하며, 미로 로컬 반지름을 반환한다.
        /// </summary>
        private static float LayerRadius(IrisMaze maze, int layer)
        {
            int firstRing = layer * maze.RingsPerLayer;
            int lastRing = Mathf.Min(maze.DepthLastRing, firstRing + maze.RingsPerLayer - 1);
            return (maze.RingOuter(firstRing) + maze.RingInner(lastRing)) * 0.5f;
        }
    }
}
