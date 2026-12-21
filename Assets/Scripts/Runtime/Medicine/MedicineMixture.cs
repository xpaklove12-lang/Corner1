using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담 직후의 여섯 수치에 선택한 재료를 적용하고 안정 범위에 들어왔는지 판단한다.</summary>
    [Serializable]
    internal sealed class MedicineMixture
    {
        internal const int AXES = 6;
        internal const int MAX_LEVEL = 10;

        [Serializable]
        private sealed class Ingredient
        {
            [SerializeField, SceneText] private string _name;
            [SerializeField] private int[] _change;

            internal string Name => Strings.Scene(_name);

            /// <summary>name과 시계 방향의 change 여섯 개를 저장해 한 재료의 표시 이름과 효과를 정한다.</summary>
            internal Ingredient(string name, params int[] change)
            {
                _name = name;
                _change = change;
            }

            /// <summary>axis에 해당하는 축에 이 재료 한 방울이 미치는 변화를 반환한다.</summary>
            internal int Effect(int axis) => _change[axis];
        }

        [Header("불안, 우울, 분노, 무기력, 환각, 자책감 순서")]
        [SerializeField] private int[] _initial = { 6, 9, 8, 9, 3, 9 };
        [SerializeField] private Ingredient[] _ingredients =
        {
            new Ingredient("열정", 1, -1, 1, -3, 0, 0),
            new Ingredient("온기", -1, -3, 0, 0, 2, -3),
            new Ingredient("인내", 0, 0, -4, 1, 0, -2),
            new Ingredient("평온", -3, 0, -2, 0, -1, 0)
        };
        [SerializeField, Range(1, MAX_LEVEL)] private int _low = 3;
        [SerializeField, Range(1, MAX_LEVEL)] private int _high = 5;
        [SerializeField, Min(1)] private int _capacity = 5;

        private readonly List<int> _doses = new List<int>();
        private readonly int[] _current = new int[AXES];
        private readonly int[] _next = new int[AXES];

        internal int Low => _low;
        internal int High => _high;
        internal int Capacity => _capacity;
        internal int Count => _doses.Count;
        internal bool Full => Count >= _capacity;
        internal int StableAxes { get; private set; }
        internal bool Ready => StableAxes == AXES;
        internal IReadOnlyList<int> Current => _current;
        internal IReadOnlyList<int> Next => _next;

        /// <summary>index에 해당하는 재료 이름을 반환한다.</summary>
        internal string Name(int index) => _ingredients[index].Name;

        /// <summary>index 재료를 넣은 횟수를 반환한다.</summary>
        internal int Amount(int index)
        {
            int count = 0;
            foreach (int dose in _doses)
                if (dose == index) count++;
            return count;
        }

        /// <summary>현재 배합을 처음부터 계산하고 selected를 더한 예상치와 안정된 축 개수를 갱신한다.</summary>
        internal void Preview(int selected)
        {
            StableAxes = 0;
            for (int axis = 0; axis < AXES; axis++)
            {
                int level = _initial[axis];
                foreach (int dose in _doses) level += _ingredients[dose].Effect(axis);
                _current[axis] = Mathf.Clamp(level, 0, MAX_LEVEL);
                _next[axis] = Full ? _current[axis] : Mathf.Clamp(level + _ingredients[selected].Effect(axis), 0, MAX_LEVEL);
                if (_current[axis] >= _low && _current[axis] <= _high) StableAxes++;
            }
        }

        /// <summary>빈 칸이 있을 때 index 재료를 한 번 추가한다.</summary>
        internal void Add(int index)
        {
            if (!Full) _doses.Add(index);
        }

        /// <summary>reset이 참이면 모든 방울을 비우고 거짓이면 마지막에 넣은 한 방울만 뺀다.</summary>
        internal void Undo(bool reset)
        {
            if (reset) _doses.Clear();
            else if (Count > 0) _doses.RemoveAt(Count - 1);
        }
    }
}
