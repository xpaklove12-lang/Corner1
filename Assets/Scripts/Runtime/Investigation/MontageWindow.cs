using System;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈 사진에 찍힌 얼굴을 스캔하며 눈썹, 콧대, 턱을 골라 몽타주를 만들거나, 만든 몽타주를 새 사진에 맞게 고치는 창. 사진과 같으면 몽타주를 주요 단서로 남긴다.</summary>
    public sealed class MontageWindow : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("사진 아래에 적는 스캔 방법")]
        [SerializeField] private LocalizedString _textNotes;
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("사진과 다른 얼굴로 완성했을 때의 안내")]
        [SerializeField] private LocalizedString _textWrong;
        [Tooltip("몽타주를 단서로 남긴 뒤의 안내")]
        [SerializeField] private LocalizedString _textDone;

        [Header("만든 몽타주를 고칠 때의 문구")]
        [Tooltip("사진 아래에 적는, 앞서 만든 몽타주라는 안내")]
        [SerializeField] private LocalizedString _textMade;
        [SerializeField] private LocalizedString _textFix;

        [Header("얼굴이 찍힌 사진")]
        [SerializeField] private WantedPhoto _photo;
        [SerializeField] private TMP_Text _notes;

        [Header("몽타주")]
        [SerializeField] private WantedFace _montage;
        [Tooltip("상처를 더해 다시 완성한 몽타주. 고친 뒤에 몽타주 위에 덮는다")]
        [SerializeField] private GameObject _wounded;
        [Tooltip("부위를 바꾸는 화살표 단추")]
        [SerializeField] private Button[] _arrows;
        [Tooltip("고른 얼굴을 사진과 견주는 단추")]
        [SerializeField] private Button _finish;
        [SerializeField] private TMP_Text _status;
        private CaseDay _day;
        // 부위 순서대로 고른 부위 번호. 0은 아직 고르지 않은 칸이다
        private int[] _parts;
        private bool _wrong;
        private bool _done;
        // 앞서 만든 몽타주를 고치는 중인지
        private bool _fixing;

        private WantedList List => _day.WantedList;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>사진과 같은 몽타주를 완성하면 그 눈과 몽타주의 월드 좌표를 한 번 알린다.</summary>
        internal event Action<CaseDay, Vector3> Completed;

        void OnEnable()
        {
            _photo.Finished += Refresh;
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            _photo.Finished -= Refresh;
            Loc.LanguageChanged -= Refresh;
        }

        /// <summary>창을 열기 전에 얼굴을 맞출 눈 day를 정한다. 앞서 만든 얼굴 made가 있으면 그 얼굴부터 고치고, null이면 빈 얼굴부터 만든다. 같은 눈이면 맞추던 얼굴을 그대로 둔다.</summary>
        internal void Prepare(CaseDay day, int[] made)
        {
            if (_day == day) return;
            _day = day;
            _fixing = made != null;
            _parts = made ?? new int[List.Features.Length];
            _wrong = _done = false;
            _photo.Load(List);
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>부위 순서 feature의 칸을 다음 부위로 바꾼다.</summary>
        public void NextPart(int feature) => ChangePart(feature, 1);

        /// <summary>부위 순서 feature의 칸을 이전 부위로 바꾼다.</summary>
        public void PreviousPart(int feature) => ChangePart(feature, -1);

        /// <summary>고른 얼굴 _parts가 사진과 같으면 창을 잠그고 단서로 남기게 알리고, 다르면 다르다고만 안내한다.</summary>
        public void Complete()
        {
            _done = List.IsAnswer(_parts);
            _wrong = !_done;
            GameSound.Play(_done ? SoundCue.LookupDone : SoundCue.LookupFail);
            Refresh();
            if (_done) Completed?.Invoke(_day, _montage.transform.position);
        }

        /// <summary>부위 순서 feature의 번호를 step만큼 넘기고 다르다는 안내를 지운다. 끝을 넘으면 반대쪽 끝으로 이어지고 빈 칸으로는 돌아가지 않는다.</summary>
        private void ChangePart(int feature, int step)
        {
            int count = List.Features[feature].Count;
            int current = _parts[feature];
            _parts[feature] = current == 0 ? (step > 0 ? 1 : count) : (current - 1 + step + count) % count + 1;
            _wrong = false;
            Refresh();
        }

        /// <summary>사진을 스캔할 수 있는지와 고른 얼굴에 맞춰 단추와 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            bool usable = _photo.Ready && !_done;
            // 확대와 가공을 마치기 전에는 스캔하거나 얼굴을 맞출 수 없으므로 안내를 비워 둔다.
            _notes.text = !_photo.Ready ? string.Empty
                : _fixing ? _textMade.GetLocalizedString()
                : List.NeedsScan ? _textNotes.GetLocalizedString() : string.Empty;
            _montage.Show(List, _parts);
            _wounded.SetActive(_done && _day.ShowsWound);
            foreach (Button arrow in _arrows) arrow.interactable = usable;
            _finish.interactable = usable && !_wrong && _parts.All(part => part > 0);
            _status.text = !_photo.Ready ? string.Empty
                : (_done ? _textDone : _wrong ? _textWrong : _fixing ? _textFix : _textGuide).GetLocalizedString();
        }
    }
}
