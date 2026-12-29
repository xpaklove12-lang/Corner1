using System.Collections;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사 단말 안에서 신원 확정 결과와 처리 진행을 표시한다.</summary>
    public sealed class IdentityConfirmation : MonoBehaviour
    {
        [Header("신원 기록표")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private TMP_Text _date;
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _owner;
        private readonly LocalizedString _titleText = new("Investigation", "case.card.heading");
        private readonly LocalizedString _nameText = new("Investigation", "case.card.name");

        [Header("처리 결과")]
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private GameObject _verified;
        [SerializeField] private TMP_Text _verifiedLabel;
        [SerializeField, Range(0f, 1f)] private float _confirmVolume = .65f;
        private readonly LocalizedString _verifiedText = new("Investigation", "case.card.stamp");

        /// <summary>사건 day의 이름을 한 글자씩 표시하고 진행 막대가 차면 확인음을 한 번 낸다. 전체 표시 시간 seconds가 지나면 결과창을 닫는다.</summary>
        internal IEnumerator Show(CaseDay day, float seconds)
        {
            _title.text = _titleText.GetLocalizedString();
            _number.text = day.Number;
            _date.text = day.TimeAt(CaseStage.Start).Date;
            _nameLabel.text = _nameText.GetLocalizedString();
            _owner.text = day.Identity.OwnerName;
            _verifiedLabel.text = _verifiedText.GetLocalizedString();
            _verified.SetActive(false);
            _owner.maxVisibleCharacters = 0;
            _progress.maxVisibleCharacters = 0;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);

            for (float time = 0f; time < seconds; time += PauseClock.DeltaTime)
            {
                float t = time / seconds;
                _owner.maxVisibleCharacters = Mathf.CeilToInt(_owner.text.Length * Mathf.InverseLerp(.08f, .46f, t));
                float progress = Mathf.InverseLerp(0f, .57f, t);
                _progress.maxVisibleCharacters = Mathf.FloorToInt(_progress.text.Length * progress);
                if (progress >= 1f && !_verified.activeSelf)
                {
                    _verified.SetActive(true);
                    GameSound.Play(SoundCue.LookupDone, _confirmVolume);
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
