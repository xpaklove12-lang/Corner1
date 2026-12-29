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
        [SerializeField] private GameObject _verifiedBackground;
        [SerializeField] private TMP_Text _verifiedLabel;
        [SerializeField, Range(0f, 1f)] private float _confirmVolume = .65f;
        [Tooltip("불일치와 남은 기회를 추가로 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float _mismatchHoldSeconds = .55f;
        [SerializeField] private Color _mismatchColor = new Color32(168, 24, 24, 255);
        private readonly LocalizedString _verifiedText = new("Investigation", "case.card.stamp");
        private readonly LocalizedString _rejectedText = new("Investigation", "case.identity.rejected");
        private Color _dateColor;
        private Color _progressColor;
        private Color _verifiedColor;

        void Awake()
        {
            _dateColor = _date.color;
            _progressColor = _progress.color;
            _verifiedColor = _verifiedLabel.color;
        }

        /// <summary>제출한 result의 이름을 한 글자씩 입력한다. 기본 시간 seconds 중 진행 막대가 찬 뒤 판정과 소리를 한 번 표시한다.</summary>
        internal IEnumerator Show(IdentityWindow.Result result, float seconds)
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            _title.text = _titleText.GetLocalizedString();
            _number.text = result.Day.Number;
            _date.text = result.Day.TimeAt(CaseStage.Start).Date;
            _date.color = _dateColor;
            _nameLabel.text = _nameText.GetLocalizedString();
            _owner.text = result.Name;
            _progress.color = _progressColor;
            _verified.SetActive(false);

            float elapsed = 0f;
            for (; elapsed < seconds * .57f; elapsed += PauseClock.DeltaTime)
            {
                float t = elapsed / seconds;
                _owner.maxVisibleCharacters = Mathf.CeilToInt(_owner.text.Length * Mathf.InverseLerp(.08f, .46f, t));
                _progress.maxVisibleCharacters = Mathf.FloorToInt(_progress.text.Length * t / .57f);
                yield return null;
            }
            _owner.maxVisibleCharacters = int.MaxValue;
            _progress.maxVisibleCharacters = int.MaxValue;
            ShowVerdict(result);
            if (!result.Matched && seconds > 0f) seconds += _mismatchHoldSeconds;
            for (; elapsed < seconds; elapsed += PauseClock.DeltaTime) yield return null;
            gameObject.SetActive(false);
        }

        /// <summary>result가 일치하면 확인음을 내고, 불일치하면 날짜 자리에 남은 기회를 적고 실패음을 낸다.</summary>
        private void ShowVerdict(IdentityWindow.Result result)
        {
            _verifiedBackground.SetActive(result.Matched);
            _verifiedLabel.color = result.Matched ? _verifiedColor : Color.white;
            _verifiedLabel.text = (result.Matched ? _verifiedText : _rejectedText).GetLocalizedString();
            _verified.SetActive(true);
            if (result.Matched)
            {
                GameSound.Play(SoundCue.LookupDone, _confirmVolume);
                return;
            }

            _date.text = result.Attempts;
            _date.color = _mismatchColor;
            _progress.color = _mismatchColor;
            GameSound.Play(SoundCue.IdentityWrong);
        }
    }
}
