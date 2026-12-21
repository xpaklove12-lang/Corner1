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
    /// 다음 장소를 가리키는 단서 하나. 고르면 지도에 원으로 범위가 그려진다.
    /// </summary>
    [Serializable]
    public class MapClue
    {
        [SerializeField, SceneText] private string _text;
        [Tooltip("범위의 가운데. 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다")]
        [SerializeField] private Vector2 _center;
        [Tooltip("범위의 반지름. 지도 너비가 1이다")]
        [SerializeField, Min(0.01f)] private float _radius = 0.25f;

        public string Text => _text;
        public Vector2 Center => _center;
        public float Radius => _radius;
    }

    /// <summary>
    /// 까마귀 사건 하나. 눈 주인의 이름을 맞히면 다음 시신이 있는 장소의 단서가 지도에 나오고, 장소를 맞혀 수사관을 보내야 사건이 끝난다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/까마귀 사건", fileName = "CrowCase")]
    public class CrowCase : ScriptableObject
    {
        [Header("눈")]
        [Tooltip("다음 장소의 단서가 담긴 기계눈의 판독기 자리 번호(0부터). 이 눈 주인의 이름을 맞히면 단서가 지도에 나온다")]
        [SerializeField, Min(0)] private int _eye;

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
                    if (Vector2.Distance(answer, _clues[i].Center) > _clues[i].Radius) Debug.LogWarning($"{name}: 답 장소가 {i + 1}번 단서의 범위 밖에 있다.", this);
            }
        }
    }
}
