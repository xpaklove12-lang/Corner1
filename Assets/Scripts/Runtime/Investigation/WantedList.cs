using System;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>용의자가 찍힌 사진과 몽타주 부위, 수배자들을 담고, 몽타주와 가장 닮은 사람을 찾아 사진과 맞는지 판정한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/수배 전단", fileName = "WantedList")]
    public sealed class WantedList : ScriptableObject
    {
        /// <summary>몽타주에서 고르는 얼굴 부위 하나. 번호 0은 아직 고르지 않은 빈 칸이다</summary>
        [Serializable]
        internal sealed class Feature
        {
            [Tooltip("사진 속 용의자와 같은 부위의 번호. 1부터 센다")]
            [SerializeField, Min(1)] private int _answer = 1;
            [Tooltip("고를 수 있는 부위의 수")]
            [SerializeField, Min(1)] private int _count = 3;
            [Tooltip("부위 그림에서 이 부위가 시작하는 높이. 맨 아래가 0, 맨 위가 1")]
            [SerializeField, Range(0f, 1f)] private float _bottom;
            [Tooltip("부위 그림에서 이 부위가 차지하는 높이")]
            [SerializeField, Range(0f, 1f)] private float _height = 1f;

            internal int Answer => _answer;
            internal int Count => _count;
            internal float Bottom => _bottom;
            internal float Height => _height;
        }

        /// <summary>수배자 하나</summary>
        [Serializable]
        internal sealed class Suspect
        {
            [SerializeField] private LocalizedString _name;
            [SerializeField] private LocalizedString _charge;
            [SerializeField, Min(0)] private int _age;
            [Tooltip("부위 순서대로 적은 부위 번호")]
            [SerializeField] private int[] _parts;

            internal LocalizedString Name => _name;
            internal LocalizedString Charge => _charge;
            internal int Age => _age;
            internal int[] Parts => _parts;
        }

        [Header("쓰는 곳")]
        [Tooltip("켜면 시신의 얼굴로 신원을 확정하는 자료다. 확대와 가공, 스캔 띠 없이 사진을 바로 보이고, 맞는 사람을 고르면 보고 대신 신원 기록표가 나온다")]
        [SerializeField] private bool _identifiesBody;
        [Tooltip("몽타주 부위와 수배자를 빌려 올 다른 날의 자료. 비우면 아래에 적은 것을 쓴다")]
        [SerializeField] private WantedList _source;

        [Header("용의자가 찍힌 사진")]
        [Tooltip("사진 위의 제목. 비우면 창에 정해 둔 글을 쓴다")]
        [SerializeField] private LocalizedString _photoTitle = new LocalizedString();
        [SerializeField] private Texture2D _photo;
        [Tooltip("스캔 띠 안에 보이는 밝힌 사진. 어두운 사진과 구도가 같아야 한다")]
        [SerializeField] private Texture2D _scannedPhoto;
        [Tooltip("사진에서 확대해 보여 줄 곳의 가운데. 왼쪽 아래가 0, 오른쪽 위가 1")]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [SerializeField, Range(1f, 8f)] private float _zoom = 1f;

        [Header("몽타주")]
        [Tooltip("같은 크기의 얼굴을 가로로 늘어놓은 그림. 맨 왼쪽은 빈 얼굴이고 그 뒤는 부위 번호 순서다")]
        [SerializeField] private Texture2D _partSheet;
        [Tooltip("얼굴 위에서 아래로 놓는 순서")]
        [SerializeField] private Feature[] _features = new Feature[0];

        [Header("수배자")]
        [Tooltip("몽타주와 똑같이 닮은 사람이 여럿이면 앞사람을 찾는다. 부위가 모두 맞는 사람은 한 명이어야 한다")]
        [SerializeField] private Suspect[] _suspects = new Suspect[0];

        [Header("맞는 수배자가 없는 날")]
        [Tooltip("넣으면 몽타주를 바르게 맞췄을 때 맞는 수배자가 없다고 나오고, 오세림의 연락을 거쳐 경찰 자료 검색으로 이어진다. 부위가 모두 맞는 사람은 찾지 않는다. 비우면 맞는 사람을 보고한다")]
        [SerializeField] private ArchiveCase _archive;

        [Header("보고")]
        [Tooltip("보고 단추의 글. 비우면 창에 정해 둔 글을 쓴다")]
        [SerializeField] private LocalizedString _reportLabel = new LocalizedString();
        [Tooltip("강연수에게 보내는 말. {0}은 조회한 사람의 이름. 비우면 창에 정해 둔 글을 쓴다")]
        [SerializeField] private LocalizedString _reply = new LocalizedString();
        [Tooltip("맞는 사람을 고른 뒤 창에 남는 안내. 비우면 창에 정해 둔 글을 쓴다")]
        [SerializeField] private LocalizedString _done = new LocalizedString();

        [Header("보고에 대한 답")]
        [Tooltip("틀린 사람을 이만큼 보고하면 수사에서 제외된다")]
        [SerializeField, Min(1)] private int _chances = 2;
        [Tooltip("맞는 사람을 보고했을 때")]
        [SerializeField] private LocalizedString _solved;
        [Tooltip("틀린 사람을 보고했지만 기회가 남았을 때. {0}은 잘못 체포한 사람")]
        [SerializeField] private LocalizedString _wrong;
        [Tooltip("틀린 사람을 보고해 기회가 다 떨어졌을 때")]
        [SerializeField] private LocalizedString _removed;

        private WantedList Source => _source != null ? _source : this;
        /// <summary>시신의 얼굴로 신원을 확정하는 자료인지</summary>
        internal bool IdentifiesBody => _identifiesBody;
        internal LocalizedString PhotoTitle => _photoTitle;
        internal LocalizedString ReportLabel => _reportLabel;
        internal LocalizedString Reply => _reply;
        internal LocalizedString Done => _done;
        internal Texture2D Photo => _photo;
        internal Texture2D ScannedPhoto => _scannedPhoto;
        /// <summary>사진 필터에 넘기는 색. 빨강과 초록은 확대할 자리, 파랑은 보이는 범위다</summary>
        internal Color View => ViewAt(1f);
        internal Texture2D PartSheet => Source._partSheet;
        internal Feature[] Features => Source._features;
        internal Suspect[] Suspects => Source._suspects;
        /// <summary>맞는 수배자가 없는 날에 이어지는 경찰 자료 검색. 맞는 수배자가 있으면 없다</summary>
        internal ArchiveCase Archive => _archive;
        internal int Chances => _chances;
        internal LocalizedString SolvedReply => _solved;
        internal LocalizedString WrongReply => _wrong;
        internal LocalizedString RemovedReply => _removed;

        /// <summary>사진 전체(0)에서 확대할 자리(1)까지 amount만큼 다가갔을 때 사진 필터에 넘기는 색을 반환한다.</summary>
        internal Color ViewAt(float amount) => new Color(_center.x, _center.y, Mathf.Pow(_zoom, -amount), 1f);

        /// <summary>부위 순서 feature에서 번호 part의 그림이 부위 그림 안에 놓인 자리를 반환한다.</summary>
        internal Rect PartArea(int feature, int part)
        {
            Feature shape = Features[feature];
            float width = 1f / (shape.Count + 1);
            return new Rect(part * width, shape.Bottom, width, shape.Height);
        }

        /// <summary>몽타주 parts의 부위가 사진 속 용의자와 모두 같으면 참을 반환한다.</summary>
        internal bool IsAnswer(int[] parts) => Features.Select((feature, index) => parts[index] == feature.Answer).All(same => same);

        /// <summary>몽타주 parts와 다른 부위가 가장 적은 수배자의 번호를 반환한다. 맞는 수배자가 없는 날에는 부위가 모두 맞는 사람을 빼고 찾는다.</summary>
        internal int Closest(int[] parts) => Enumerable.Range(0, Suspects.Length)
            .Where(suspect => _archive == null || !Matches(suspect))
            .OrderBy(suspect => parts.Where((part, feature) => Suspects[suspect].Parts[feature] != part).Count()).First();

        /// <summary>번호 suspect의 부위가 사진 속 용의자와 모두 같으면 참을 반환한다.</summary>
        internal bool Matches(int suspect) => IsAnswer(Suspects[suspect].Parts);
    }
}
