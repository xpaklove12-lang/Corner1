using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>하루에 맡는 사건 하나의 답, 눈 퍼즐, 사진과 글을 묶는다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/하루 사건", fileName = "CaseDay")]
    public sealed class CaseDay : ScriptableObject
    {
        /// <summary>판독으로 받는 사진 한 장과 보여 줄 자리</summary>
        [Serializable]
        internal sealed class Shot
        {
            [SerializeField] private Texture2D _photo;
            [SerializeField] private Vector2 _center;
            [SerializeField, Range(1f, 4f)] private float _zoom = 1f;

            internal Texture2D Photo => _photo;
            internal Vector2 Center => _center;
            internal float Zoom => _zoom;
        }

        /// <summary>기록 하나에 묶인 사진들과 지도 위의 자리</summary>
        [Serializable]
        internal sealed class Frame
        {
            [Tooltip("사진이 붙는 기록의 식별자")]
            [SerializeField] private string _flag;
            [SerializeField] private Shot[] _photos;
            [SerializeField] private Vector2 _point;

            internal string Flag => _flag;
            internal Shot[] Photos => _photos;
            internal Vector2 Point => _point;
        }

        /// <summary>시신에서 나온 물건 하나의 글과 앞뒷면 그림</summary>
        [Serializable]
        internal sealed class Belonging
        {
            [Tooltip("이름 문구 key. 뒤에 .front와 .back을 붙인 key가 앞면과 뒷면의 설명이다")]
            [SerializeField] private string _key;
            [SerializeField] private Texture2D _front;
            [SerializeField] private Texture2D _back;

            internal string Key => _key;

            /// <summary>뒷면을 보는지 back에 따라 앞면이나 뒷면 그림을 반환한다.</summary>
            internal Texture2D Picture(bool back) => back ? _back : _front;
        }

        [Header("사건")]
        [Tooltip("사건 번호. 사진 창의 제목에 나온다")]
        [SerializeField] private string _number;
        [Tooltip("시신이 있는 곳, 후보, 실종자 명단과 눈 주인")]
        [SerializeField] private IdentityCase _identity;
        [Tooltip("사진 기록과 출동 기록의 제목과 본문")]
        [SerializeField] private FlagDefinitions _records;

        [Header("같은 날의 다른 눈")]
        [Tooltip("이 눈과 같은 날에 함께 맡는 사건. 비우면 눈이 하나인 날이다. 인계 대화와 우편은 이 사건의 글을 쓴다")]
        [SerializeField] private CaseDay[] _others = new CaseDay[0];

        [Header("글")]
        [Tooltip("이 날에만 쓰는 문구 key의 앞부분. 점까지 적는다(예: day2.). 이 말을 붙인 key가 표에 없으면 원래 key의 글을 쓴다. 비우면 늘 원래 key를 쓴다")]
        [SerializeField] private string _textPrefix = "";
        [Tooltip("인계 대화에서 내가 보내는 답장 수. 마지막 답장 뒤에 수정체 파일을 받는다")]
        [SerializeField, Min(0)] private int _replies;

        [Header("눈 퍼즐")]
        [Tooltip("이 날 푸는 판 수. 한 판에 사진 한 장을 받으며 나머지 판은 열리지 않는다")]
        [SerializeField, Min(1)] private int _plates = 3;
        [Tooltip("판마다 처음 나오는 안내 문구 key")]
        [SerializeField] private string[] _instructions;
        [SerializeField] private IrisBeamStage[] _stages;

        [Header("사진")]
        [Tooltip("이 날 대조하는 사진 묶음 수. 묶음 하나가 사진 세 장이다")]
        [SerializeField, Min(1)] private int _groups = 1;
        [SerializeField] private Frame[] _frames;

        [Header("소지품")]
        [Tooltip("검안서를 읽은 뒤에 받는 물건. 비우면 소지품이 없는 날이다")]
        [SerializeField] private Belonging[] _belongings = new Belonging[0];

        internal string Number => _number;
        internal IdentityCase Identity => _identity;
        internal FlagDefinitions Records => _records;
        internal CaseDay[] Others => _others;
        /// <summary>사진 창의 기록과 눈을 고르는 단추에 나오는 눈 주인의 이름표</summary>
        internal string Victim => Text("caseclue." + _frames[0].Flag + ".title");
        internal int Replies => _replies;
        internal int Plates => Mathf.Min(_stages.Length, _plates);
        internal string[] Instructions => _instructions;
        internal IrisBeamStage[] Stages => _stages;
        internal int Groups => _groups;
        internal Frame[] Frames => _frames;
        internal Belonging[] Belongings => _belongings;

        /// <summary>문구 key에 이 날의 글이 따로 있으면 그 글을, 없으면 원래 key의 글을 반환한다.</summary>
        internal string Text(string key)
        {
            string own = _textPrefix.Length == 0 ? "" : Strings.Localized(_textPrefix + key);
            return own.Length > 0 ? own : Strings.Get(key);
        }
    }
}
