using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 화면에 보이는 사람 한 명의 정보.
    /// 이름, 기본 정보, 상담 기록 글은 UI 문구 표의 key로 두고, 얼굴 사진은 그림으로 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/Hologram Profile", fileName = "HologramProfile")]
    public class HologramProfile : ScriptableObject
    {
        [Header("글")]
        [Tooltip("이름 글. 기록 화면과 사람 칸에 보인다")]
        [SerializeField] private LocalizedString _name = new LocalizedString(LocText.UI, "holo.name.facility");
        [Tooltip("UI 문구 표의 기본 정보 글 key. key.1, key.2처럼 번호 붙은 줄마다 한 줄씩 보인다")]
        [SerializeField] private string _infoKey = "holo.info.facility";
        [Tooltip("UI 문구 표의 상담 기록 글 key. 상담 한 번이 기록 판의 한 칸이고, 상담을 마칠 때마다 앞에서부터 한 칸씩 열린다. key.1, key.2처럼 번호 붙은 줄은 그 칸 안의 줄이다")]
        [SerializeField] private string[] _recordKeys = { "holo.record.facility" };

        [Header("단서")]
        [Tooltip("상담 칸마다 그 상담에서 생기는 구슬 플래그 id를 쉼표로 잇는다. 칸 순서는 상담 기록 글 key와 같다. 구슬이 생기면 그 칸에 제목이 한 줄씩 보인다")]
        [SerializeField] private string[] _slotClues = new string[0];

        private string[][] _clueCache;

        [Header("그림")]
        [Tooltip("기록 화면에 보이는 얼굴 사진")]
        [SerializeField] private Sprite _photo;
        [Tooltip("사람 고르는 줄에 보이는 작은 얼굴")]
        [SerializeField] private Sprite _avatar;

        public Sprite Photo => _photo;
        public Sprite Avatar => _avatar;
        public string DisplayName => LocText.Get(_name);

        /// <summary>
        /// 상담 칸 하나에서 생기는 구슬 플래그 id들을 가져온다. 처음 부를 때 쉼표로 이은 글을 나눠 둔다.
        /// slot과 _slotClues를 사용하며, 플래그 id 배열(칸 밖이면 빈 배열)을 반환한다.
        /// </summary>
        public string[] SlotClues(int slot)
        {
            if (_clueCache == null || _clueCache.Length != _slotClues.Length)
            {
                _clueCache = new string[_slotClues.Length][];
                for (int i = 0; i < _slotClues.Length; i++)
                {
                    List<string> ids = new List<string>();
                    foreach (string part in (_slotClues[i] ?? "").Split(','))
                        if (part.Trim().Length > 0) ids.Add(part.Trim());
                    _clueCache[i] = ids.ToArray();
                }
            }
            return slot >= 0 && slot < _clueCache.Length ? _clueCache[slot] : new string[0];
        }

        /// <summary>
        /// 기본 정보를 줄바꿈으로 이어 가져온다.
        /// _infoKey를 사용하며, 현재 언어 글(표에 없으면 빈 글)을 반환한다.
        /// </summary>
        public string InfoText()
        {
            List<string> lines = LocText.Lines(LocText.UI, _infoKey);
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
            List<string> lines = LocText.Lines(LocText.UI, _recordKeys[slot]);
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
