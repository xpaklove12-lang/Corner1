using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 화면에 보이는 사람 한 명의 정보.
    /// 이름, 기본 정보, 상담 기록 글은 UI 글 표(Loc/UI.csv)의 key로 두고, 얼굴 사진은 그림으로 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/Hologram Profile", fileName = "HologramProfile")]
    public class HologramProfile : ScriptableObject
    {
        [Header("글")]
        [Tooltip("이름 글 key. 기록 화면과 사람 칸에 보인다")]
        [SerializeField] private string _nameKey = "holo.name.facility";
        [Tooltip("기본 정보 글 key. 같은 key의 줄마다 한 줄씩 보인다")]
        [SerializeField] private string _infoKey = "holo.info.facility";
        [Tooltip("상담 기록 글 key. 상담 한 번이 기록 판의 한 칸이고, 상담을 마칠 때마다 앞에서부터 한 칸씩 열린다. 같은 key의 줄은 그 칸 안의 줄이다")]
        [SerializeField] private string[] _recordKeys = { "holo.record.facility" };
        [Tooltip("상담이 실패로 끝났을 때 그 칸에 쓰는 글 key. 칸 순서는 상담 기록 글 key와 같다. 비우면 실패해도 상담 기록 글을 쓴다")]
        [SerializeField] private string[] _failRecordKeys = new string[0];
        [Tooltip("상담을 마칠 때 위에서부터 처음 맞는 문구를 고른다. 실패한 칸은 실패용 문구를 우선한다.")]
        [SerializeField] private RecordVariant[] _variants = System.Array.Empty<RecordVariant>();

        [System.Serializable]
        private sealed class RecordVariant
        {
            [Header("상담이 끝난 시점의 조건")]
            [SerializeField, Min(0)] private int _slot;
            [SerializeField] private string _requiredFlag;
            [SerializeField] private string _key;

            /// <summary>
            /// 상담 번호 slot과 선택한 대답의 플래그가 맞으면 문구 키를, 아니면 null을 반환한다.
            /// </summary>
            public string Match(int slot) => slot == _slot && !string.IsNullOrEmpty(_requiredFlag)
                && Flags.IsOn(_requiredFlag) ? _key : null;
        }

        [Header("단서")]
        [Tooltip("상담 칸마다 그 상담에서 생기는 구슬 플래그 id를 쉼표로 잇는다. 칸 순서는 상담 기록 글 key와 같다. 구슬이 생기면 그 칸에 제목이 한 줄씩 보인다")]
        [SerializeField] private string[] _slotClues = new string[0];

        private string[][] _clueCache;

        [Header("그림")]
        [Tooltip("기록 화면에 보이는 얼굴 사진")]
        [SerializeField] private Sprite _photo;
        [Tooltip("사람 고르는 줄에 보이는 작은 얼굴")]
        [SerializeField] private Sprite _avatar;

        [Tooltip("사진에서 얼굴을 보여 줄 범위. 왼쪽 아래 기준 0~1이며 크기가 0이면 원본 전체를 쓴다.")]
        [SerializeField] private Rect _portraitRegion;
        private Sprite _portrait;

        public Sprite Photo => _portrait != null ? _portrait : _photo;
        public Sprite Avatar => _avatar == _photo ? Photo : _avatar;
        public string DisplayName => Strings.Get(_nameKey);

        void OnEnable()
        {
            if (_photo == null || _portraitRegion.width <= 0f || _portraitRegion.height <= 0f) return;
            Rect source = _photo.rect;
            Vector2 min = Rect.NormalizedToPoint(source, _portraitRegion.min);
            Vector2 max = Rect.NormalizedToPoint(source, _portraitRegion.max);
            _portrait = Sprite.Create(_photo.texture, Rect.MinMaxRect(min.x, min.y, max.x, max.y),
                Vector2.one * 0.5f, _photo.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            _portrait.hideFlags = HideFlags.HideAndDontSave;
        }

        void OnDisable()
        {
            if (_portrait == null) return;
            if (Application.isPlaying) Destroy(_portrait);
            else DestroyImmediate(_portrait);
            _portrait = null;
        }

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
            List<string> lines = Strings.Lines(_infoKey);
            return lines != null ? string.Join("\n", lines) : "";
        }

        /// <summary>상담 칸 수</summary>
        public int SlotCount => _recordKeys.Length;

        /// <summary>
        /// 완료할 상담 번호 slot에서 현재 대화 조건에 맞는 첫 문구 키를 반환한다. 기본 기록은 null이다.
        /// </summary>
        public string SelectVariant(int slot)
        {
            foreach (RecordVariant candidate in _variants)
            {
                string key = candidate.Match(slot);
                if (!string.IsNullOrEmpty(key)) return key;
            }
            return null;
        }

        /// <summary>
        /// 상담 한 칸의 글을 줄바꿈으로 이어 가져온다. 실패로 끝난 칸이고 실패용 글 key가 있으면 그 글을 가져온다.
        /// slot, _recordKeys, _failRecordKeys, 그 칸의 실패 여부를 사용하며, 현재 언어 글(표에 없거나 칸 밖이면 빈 글)을 반환한다.
        /// </summary>
        public string SlotText(int slot)
        {
            if (slot < 0 || slot >= _recordKeys.Length) return "";
            string key = HologramRecords.VariantOf(this, slot) ?? _recordKeys[slot];
            if (HologramRecords.SlotFailed(this, slot) && slot < _failRecordKeys.Length && !string.IsNullOrEmpty(_failRecordKeys[slot])) key = _failRecordKeys[slot];
            List<string> lines = Strings.Lines(key);
            string body = lines != null ? string.Join("\n", lines) : "";
            string note = HologramRecords.NoteOf(this, slot);
            return note.Length == 0 ? body : body + "\n" + note;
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
