using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>경찰 자료 검색 창에 넣은 까마귀의 단서 그림을 늘어놓는 칸. 누른 그림의 번호를 알린다.</summary>
    public sealed class CrowSearch : MonoBehaviour
    {
        /// <summary>늘어놓은 단서 그림 하나</summary>
        [Serializable]
        private sealed class Card
        {
            [SerializeField] private Button _button;
            [SerializeField] private RawImage _picture;
            [Tooltip("크게 보는 그림일 때 두르는 테두리")]
            [SerializeField] private GameObject _viewed;
            [Tooltip("기사의 사진에서 맞춘 단서에 두르는 테두리")]
            [SerializeField] private GameObject _checked;

            internal Button Button => _button;
            internal RawImage Picture => _picture;
            internal GameObject Viewed => _viewed;
            internal GameObject Checked => _checked;
        }

        [Header("단서 그림")]
        [SerializeField] private EyePhotoWindow _folder;
        [SerializeField] private Card[] _cards = new Card[0];

        /// <summary>누른 단서 그림의 폴더 번호를 알린다.</summary>
        internal event Action<int> Picked;

        void Awake()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int card = i;
                _cards[i].Button.onClick.AddListener(() => Picked?.Invoke(card));
            }
        }

        /// <summary>번호 card인 그림에만 크게 보는 표시를 두른다. 해당하는 그림이 없으면 모두 지운다.</summary>
        internal void Mark(int card)
        {
            for (int i = 0; i < _cards.Length; i++) _cards[i].Viewed.SetActive(i == card);
        }

        /// <summary>번호 card인 단서의 이름을 현재 언어로 반환한다.</summary>
        internal string NameOf(int card) => _folder.All[card].Shot.Clue.Name.GetLocalizedString();

        /// <summary>번호 card인 그림에 맞춘 단서 표시를 남긴다.</summary>
        internal void Check(int card) => _cards[card].Checked.SetActive(true);

        /// <summary>폴더 번호가 inserted에 있는 단서 그림만 제자리에 보이고, usable이 참일 때만 누를 수 있게 한다.</summary>
        internal void Show(int[] inserted, bool usable)
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                bool shown = Array.IndexOf(inserted, i) >= 0;
                _cards[i].Button.gameObject.SetActive(shown);
                _cards[i].Button.interactable = usable;
                if (shown) _folder.All[i].Shot.Clue.Print(_cards[i].Picture);
            }
        }
    }
}
