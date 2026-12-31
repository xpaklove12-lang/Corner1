using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>눈 하나의 안구 기록. 받을 때 인쇄되어 있던 글과, 주인을 찾은 뒤 넣은 눈 사진에 따라 적히는 글을 담는다. 그 눈의 사건 자료에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/안구 기록", fileName = "EyeRecord")]
    public sealed class EyeRecord : ScriptableObject
    {
        [Header("인쇄된 글")]
        [SerializeField] private LocalizedString _heading = new LocalizedString();
        [SerializeField] private LocalizedString _received = new LocalizedString();
        [SerializeField] private LocalizedString _culprit = new LocalizedString();

        [Header("적히는 글")]
        [Tooltip("눈 주인의 이름. 비우면 그 사건의 실종자 이름을 적는다")]
        [SerializeField] private LocalizedString _owner = new LocalizedString();
        [Tooltip("넣은 사진의 조합마다 적히는 글. 받은 순서로 1 / 2 / 1+2 / 3 / 1+3 / 2+3 / 1+2+3번 사진 차례다. 사진이 두 장인 눈은 앞의 세 개만 둔다")]
        [SerializeField] private LocalizedString[] _reports = new LocalizedString[0];

        [Header("도장")]
        [SerializeField] private LocalizedString _stamp = new LocalizedString();
        [SerializeField] private Color _stampColor = new Color32(168, 24, 24, 255);

        internal LocalizedString Heading => _heading;
        internal LocalizedString Received => _received;
        internal LocalizedString Culprit => _culprit;
        internal LocalizedString Owner => _owner;
        internal LocalizedString Stamp => _stamp;
        internal Color StampColor => _stampColor;

        /// <summary>받은 순서로 0부터 센 사진 번호 photos에 맞는 글을 반환한다. 사진을 한 장 이상 넣어야 한다.</summary>
        internal LocalizedString ReportOf(IEnumerable<int> photos)
        {
            int combination = 0;
            foreach (int photo in photos) combination |= 1 << photo;
            return _reports[combination - 1];
        }
    }
}
