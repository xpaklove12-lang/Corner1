using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>판독기 탑승 명단의 한 줄. 이름, 나이, 직업, 객실과 그 사람의 눈이라고 적은 기계눈 번호를 보인다.</summary>
    [Serializable]
    public class EyeReaderRow
    {
        [Tooltip("줄 전체. 이 영역을 누르면 사람을 고른다")]
        [SerializeField] private RectTransform _area;
        [Tooltip("가리키거나 고르면 칠하는 바탕")]
        [SerializeField] private Image _back;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _age;
        [SerializeField] private TMP_Text _job;
        [SerializeField] private TMP_Text _cabin;
        [Tooltip("이 사람의 눈이라고 적은 기계눈 번호")]
        [SerializeField] private TMP_Text _eyes;

        public RectTransform Area => _area;
        /// <summary>이름 글의 칸. 고른 이름이 가루로 부서지는 자리다</summary>
        public RectTransform NameArea => _name.rectTransform;

        /// <summary>
        /// 줄에 한 사람의 내용을 쓴다. 사람이 없으면 줄을 숨긴다.
        /// passenger(없으면 null)와 eyes(적은 기계눈 번호 글)를 사용하며, 줄의 글과 표시 여부를 바꾼다.
        /// </summary>
        public void Show(PassengerManifest.Passenger passenger, string eyes)
        {
            bool on = passenger != null;
            if (_area.gameObject.activeSelf != on) _area.gameObject.SetActive(on);
            if (!on) return;
            _name.text = Strings.Name(passenger.Name);
            _age.text = passenger.Age.ToString();
            _job.text = Strings.Scene(passenger.Job);
            _cabin.text = passenger.Cabin;
            _eyes.text = eyes;
        }

        /// <summary>
        /// 줄 바탕과 글의 색을 정한다.
        /// back과 ink를 사용하며, 바탕과 글의 색을 바꾼다.
        /// </summary>
        public void Paint(Color back, Color ink)
        {
            if (_back.color != back) _back.color = back;
            if (_name.color == ink) return;
            _name.color = ink;
            _age.color = ink;
            _job.color = ink;
            _cabin.color = ink;
            _eyes.color = ink;
        }
    }
}
