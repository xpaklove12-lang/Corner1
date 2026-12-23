using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 지도 위의 장소 하나. 이름과 지도 위 자리(0~1)다.
    /// </summary>
    [Serializable]
    public class MapPlace
    {
        [SerializeField, SceneText] private string _name;
        [Tooltip("지도 위 자리. 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다")]
        [SerializeField] private Vector2 _position;

        public string Name => _name;
        public Vector2 Position => _position;
    }

    /// <summary>
    /// 단서 범위의 모양. 원은 소리처럼 한 곳에서 퍼지고, 띠는 철길처럼 길을 따라가고, 부채꼴은 냄새처럼 한 곳에서 바람을 따라 뻗는다.
    /// </summary>
    public enum ClueShape { Circle, Band, Fan }

    /// <summary>
    /// 다음 장소를 가리키는 단서 하나. 피해자가 갇혀 있던 곳에서 느낀 감각이고, 다음 시신은 그곳에서 나온다.
    /// 눈의 죽기 전 기억을 보면 지도 목록에 나오고, 고르면 모양에 따라 범위가 그려진다. 범위의 출처(종탑, 철길, 공장 등)는 지도에 늘 표시된다.
    /// </summary>
    [Serializable]
    public class MapClue
    {
        [Tooltip("지도 목록에 나오는 감각 글. 기억 속 감각 조각의 글과 맞춘다")]
        [SerializeField, SceneText] private string _text;
        [Tooltip("범위의 모양")]
        [SerializeField] private ClueShape _shape;
        [Tooltip("원의 가운데, 또는 부채꼴이 뻗어 나가는 곳. 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다. 띠는 쓰지 않는다")]
        [SerializeField] private Vector2 _center;
        [Tooltip("원의 반지름, 띠의 반쪽 폭, 부채꼴의 길이. 지도 너비가 1이다")]
        [SerializeField, Min(0.01f)] private float _radius = 0.25f;
        [Tooltip("띠가 따라가는 길의 점들. 지도에 이 길이 그려진다")]
        [SerializeField] private Vector2[] _path = new Vector2[0];
        [Tooltip("부채꼴이 뻗는 쪽(도). 오른쪽이 0, 위가 90이다")]
        [SerializeField, Range(-180f, 180f)] private float _direction;
        [Tooltip("부채꼴이 벌어진 각(도)")]
        [SerializeField, Range(5f, 180f)] private float _spread = 60f;
        [Tooltip("지도의 종탑이나 공장 그림을 가운데에서 옮기는 도트 수(가로, 세로). 가까운 장소의 번호와 겹치지 않게 비켜 놓는다. 범위는 그대로다")]
        [SerializeField] private Vector2Int _iconOffset;

        public string Text => _text;
        public ClueShape Shape => _shape;
        public Vector2 Center => _center;
        public float Radius => _radius;
        public Vector2[] Path => _path;
        public Vector2Int IconOffset => _iconOffset;

        /// <summary>
        /// 지도 위 한 점이 범위 안에 드는지 구한다.
        /// point(지도 위 자리, 0~1)와 범위의 모양, 가운데, 반지름, 길, 방향, 벌어진 각을 사용하며, 안이면 true를 반환한다.
        /// </summary>
        public bool Contains(Vector2 point)
        {
            switch (_shape)
            {
                case ClueShape.Band:
                    for (int i = 1; i < _path.Length; i++)
                        if (DistanceToSegment(point, _path[i - 1], _path[i]) <= _radius) return true;
                    return false;
                case ClueShape.Fan:
                    Vector2 offset = point - _center;
                    if (offset.magnitude > _radius) return false;
                    if (offset.sqrMagnitude < 1e-8f) return true;
                    float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                    return Mathf.Abs(Mathf.DeltaAngle(angle, _direction)) <= _spread * 0.5f;
                default:
                    return Vector2.Distance(point, _center) <= _radius;
            }
        }

        /// <summary>
        /// 한 점에서 선분까지의 가장 가까운 거리를 구한다.
        /// point, from, to(선분의 두 끝)를 사용하며, 거리를 반환한다.
        /// </summary>
        public static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 line = to - from;
            float t = line.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, line) / line.sqrMagnitude) : 0f;
            return Vector2.Distance(point, from + line * t);
        }
    }

    /// <summary>
    /// 까마귀 사건 하나. 눈에서 죽기 전 기억을 보면 시신이 있는 장소의 단서가 지도에 나오고, 장소를 맞혀 수사관을 보내면 시신을 찾는다. 까마귀의 메시지는 눈 주인의 이름을 맞힌 뒤에 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/까마귀 사건", fileName = "CrowCase")]
    public class CrowCase : ScriptableObject
    {
        [Header("눈")]
        [Tooltip("다음 장소의 단서가 담긴 기계눈의 판독기 자리 번호(0부터). 이 눈의 죽기 전 기억을 보면 단서가 지도에 나온다")]
        [SerializeField, Min(0)] private int _eye;

        [Header("메시지")]
        [Tooltip("이 눈 주인의 이름을 맞히면 판독기 화면에 나오는 까마귀의 말. 한 칸이 한 번에 나오는 글이다")]
        [SerializeField, SceneText(2)] private string[] _message = new string[0];
        [Tooltip("메시지를 다 보면 게임이 끝나는 마지막 사건인지. 마지막 사건은 지도 장소와 단서를 비워 둔다")]
        [SerializeField] private bool _endsGame;

        [Header("지도")]
        [Tooltip("지도에 찍을 수 있는 장소들. 목록에 나오는 순서다")]
        [SerializeField] private MapPlace[] _places = new MapPlace[0];
        [Tooltip("다음 시신이 있는 장소의 번호(0부터)")]
        [SerializeField, Min(0)] private int _answer;
        [Tooltip("다음 장소를 가리키는 단서들. 범위가 모두 겹치는 곳에 답이 있어야 한다")]
        [SerializeField] private MapClue[] _clues = new MapClue[0];

        [Header("보고")]
        [Tooltip("답을 찍었을 때 수사관이 보내는 보고")]
        [SerializeField, SceneText] private string _foundReport;
        [Tooltip("틀린 곳을 찍었을 때 수사관이 보내는 보고")]
        [SerializeField, SceneText] private string _emptyReport;

        public int Eye => _eye;
        public string[] Message => _message;
        public bool EndsGame => _endsGame;
        public MapPlace[] Places => _places;
        public int Answer => _answer;
        public MapClue[] Clues => _clues;
        public string FoundReport => _foundReport;
        public string EmptyReport => _emptyReport;

        void OnValidate()
        {
            if (_places.Length == 0) return;
            if (_answer >= _places.Length) Debug.LogWarning($"{name}: 답 번호 {_answer}에 해당하는 장소가 없다.", this);
            else
            {
                Vector2 answer = _places[_answer].Position;
                for (int i = 0; i < _clues.Length; i++)
                    if (!_clues[i].Contains(answer)) Debug.LogWarning($"{name}: 답 장소가 {i + 1}번 단서의 범위 밖에 있다.", this);
            }
        }
    }
}
