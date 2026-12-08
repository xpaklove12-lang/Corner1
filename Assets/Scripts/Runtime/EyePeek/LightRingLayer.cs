using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 빛 길 잇기 퍼즐의 층 하나. 글자 하나가 칸 하나이고, 0번 칸은 오른쪽에서 반시계로 늘어난다. 벽과 거울은 이 층과 함께 돈다.
    /// </summary>
    [Serializable]
    public class LightRingLayer
    {
        [Tooltip("칸 안의 내용. . 빈칸  / 시계로 오던 빛을 안쪽으로 꺾는 거울  \\ 시계로 오던 빛을 바깥쪽으로 꺾는 거울  E 발사체(바깥 층에 하나)")]
        [SerializeField] private string _cells = "";
        [Tooltip("칸의 시계 쪽 경계에 선 반지름 벽. # 벽  . 없음")]
        [SerializeField] private string _sideWalls = "";
        [Tooltip("칸의 바깥 경계에 선 원호 벽. # 벽  . 없음")]
        [SerializeField] private string _outerWalls = "";
        [Tooltip("칸의 안쪽 경계에 선 원호 벽. # 벽  . 없음")]
        [SerializeField] private string _innerWalls = "";

        public string Cells => _cells;
        public string SideWalls => _sideWalls;
        public string OuterWalls => _outerWalls;
        public string InnerWalls => _innerWalls;

        /// <summary>
        /// 층 하나를 만든다.
        /// cells, sideWalls, outerWalls, innerWalls를 사용하며, 각 필드를 채운다.
        /// </summary>
        public LightRingLayer(string cells, string sideWalls, string outerWalls, string innerWalls)
        {
            _cells = cells;
            _sideWalls = sideWalls;
            _outerWalls = outerWalls;
            _innerWalls = innerWalls;
        }
    }
}
