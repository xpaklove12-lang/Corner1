using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 홀로그램에 보이는 사람 한 명의 정보.
    /// 이름, 기본 정보, 상담 기록 글은 UI 글 표(Loc/UI.csv)의 key로 두고, 얼굴 사진은 그림으로 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/Hologram Profile", fileName = "HologramProfile")]
    public class HologramProfile : ScriptableObject
    {
        [Header("글")]
        [Tooltip("이름 글 key. 작은 창과 큰 창, 사람 칸에 보인다")]
        [SerializeField] private string _nameKey = "holo.name.facility";
        [Tooltip("기본 정보 글 key. 같은 key의 줄마다 한 줄씩 보인다")]
        [SerializeField] private string _infoKey = "holo.info.facility";
        [Tooltip("상담 기록 글 key. 상담 한 번이 기록 판의 한 칸이고, 상담을 마칠 때마다 앞에서부터 한 칸씩 열린다. 같은 key의 줄은 그 칸 안의 줄이다")]
        [SerializeField] private string[] _recordKeys = { "holo.record.facility" };

        [Header("그림")]
        [Tooltip("창에 보이는 얼굴 사진")]
        [SerializeField] private Sprite _photo;
        [Tooltip("작은 창에 쓰는 작은 얼굴 사진. 비우면 큰 창 사진을 쓴다")]
        [SerializeField] private Sprite _smallPhoto;

        public Sprite Photo => _photo;
        public Sprite SmallPhoto => _smallPhoto != null ? _smallPhoto : _photo;
        public string DisplayName => Strings.Get(_nameKey);

        /// <summary>
        /// 기본 정보를 줄바꿈으로 이어 가져온다.
        /// _infoKey를 사용하며, 현재 언어 글(표에 없으면 빈 글)을 반환한다.
        /// </summary>
        public string InfoText()
        {
            List<string> lines = Strings.Lines(_infoKey);
            return lines != null ? string.Join("\n", lines) : "";
        }

        /// <summary>상담 칸 수</summary>
        public int SlotCount => _recordKeys.Length;

        /// <summary>
        /// 상담 한 칸의 글을 줄바꿈으로 이어 가져온다.
        /// slot과 _recordKeys를 사용하며, 현재 언어 글(표에 없거나 칸 밖이면 빈 글)을 반환한다.
        /// </summary>
        public string SlotText(int slot)
        {
            if (slot < 0 || slot >= _recordKeys.Length) return "";
            List<string> lines = Strings.Lines(_recordKeys[slot]);
            return lines != null ? string.Join("\n", lines) : "";
        }

        /// <summary>
        /// 앞에서부터 slots칸의 글을 칸 나눔 글자(separator)로 이어 가져온다. 쓰기와 보이기는 이 글의 글자 수로 센다.
        /// slots, separator, _recordKeys를 사용하며, 이은 글을 반환한다.
        /// </summary>
        public string RecordText(int slots, char separator)
        {
            int count = Mathf.Clamp(slots, 0, _recordKeys.Length);
            var parts = new string[count];
            for (int i = 0; i < count; i++) parts[i] = SlotText(i);
            return string.Join(separator.ToString(), parts);
        }
    }
}
