using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>전화번호부에 등록된 업체와 번호를 담는다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/전화번호부", fileName = "PhoneBook")]
    public sealed class PhoneBook : ScriptableObject
    {
        internal const int EXCHANGE_LENGTH = 3;
        internal const int NUMBER_LENGTH = 7;

        /// <summary>업체 하나의 번호와 표시할 글</summary>
        [Serializable]
        internal sealed class Entry
        {
            [Tooltip("줄표 없이 숫자 일곱 자리. 실제 번호와 겹치지 않게 0으로 시작한다")]
            [SerializeField] private string _number;
            [SerializeField] private LocalizedString _name;
            [SerializeField] private LocalizedString _trade;
            [SerializeField] private LocalizedString _address;

            internal string Number => _number;
            internal LocalizedString Name => _name;
            internal LocalizedString Trade => _trade;
            internal LocalizedString Address => _address;
        }

        [Header("등록된 업체")]
        [SerializeField] private Entry[] _entries = new Entry[0];

        void OnValidate()
        {
            HashSet<string> numbers = new HashSet<string>();
            foreach (Entry entry in _entries)
            {
                string number = entry.Number ?? "";
                if (number.Length != NUMBER_LENGTH || !number.All(digit => digit >= '0' && digit <= '9'))
                    Debug.LogWarning($"[전화번호부] {name}의 번호 '{number}'은(는) 숫자 {NUMBER_LENGTH}자리가 아니다.", this);
                else if (!numbers.Add(number))
                    Debug.LogWarning($"[전화번호부] {name}에 번호 {number}이(가) 두 번 있다.", this);
            }
        }

        /// <summary>줄표 없는 번호 number를 쓰는 업체를 반환한다. 등록되지 않은 번호이면 null을 반환한다.</summary>
        internal Entry Find(string number) => Array.Find(_entries, entry => entry.Number == number);
    }
}
