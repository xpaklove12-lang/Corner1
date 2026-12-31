using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>눈 사진으로 찾는 1년 전의 신문 기사 하나. 사건 자료의 사진에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/신문 기사", fileName = "PressArticle")]
    public sealed class PressArticle : ScriptableObject
    {
        [Header("기사")]
        [SerializeField] private LocalizedString _date = new LocalizedString();
        [SerializeField] private LocalizedString _headline = new LocalizedString();
        [SerializeField] private LocalizedString _lead = new LocalizedString();
        [SerializeField] private LocalizedString _body = new LocalizedString();

        internal LocalizedString Date => _date;
        internal LocalizedString Headline => _headline;
        internal LocalizedString Lead => _lead;
        internal LocalizedString Body => _body;
    }
}
