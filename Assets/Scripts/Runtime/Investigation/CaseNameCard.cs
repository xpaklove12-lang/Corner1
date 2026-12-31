using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사실 게시판에 한 사건의 인적 사항과 확인 도장을 표시하고 이름을 적는다.</summary>
    public sealed class CaseNameCard : MonoBehaviour
    {
        [Header("인쇄된 항목")]
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private TMP_Text _date;
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _unknown;
        private readonly LocalizedString _headingText = new("Investigation", "case.card.heading");
        private readonly LocalizedString _nameText = new("Investigation", "case.card.name");
        private readonly LocalizedString _unknownText = new("Investigation", "case.card.unknown");

        [Header("정정과 확인")]
        [SerializeField] private Image _strike;
        [SerializeField] private TMP_Text _owner;
        [Tooltip("이름 아래에 적는 글. 피의자나 피해자처럼 그 사람이 어떻게 기록됐는지를 적는다")]
        [SerializeField] private TMP_Text _role;
        [SerializeField] private CanvasGroup _seal;
        [SerializeField] private TMP_Text _sealText;
        private readonly LocalizedString _stampText = new("Investigation", "case.card.stamp");
        private bool _identified;
        private bool _corrected;

        internal CaseDay Subject { get; private set; }

        void OnEnable() => Loc.LanguageChanged += RefreshText;

        void OnDisable() => Loc.LanguageChanged -= RefreshText;

        /// <summary>사건 day의 기록을 준비한다. 이미 처리한 사건 identified에만 이름과 정정선, 확인 도장을 표시한다.</summary>
        internal void Show(CaseDay day, bool identified)
        {
            Subject = day;
            _identified = identified;
            RefreshText();
            _strike.fillAmount = identified ? 1f : 0f;
            _seal.alpha = identified ? 1f : 0f;
        }

        /// <summary>종결 기록을 고친 뒤 이 사람에 대한 글도 고친 글로 바꾼다.</summary>
        internal void Correct()
        {
            _corrected = true;
            RefreshText();
        }

        /// <summary>현재 언어로 사건 번호와 날짜, 인쇄된 항목을 채우고 확인한 사람의 이름만 적는다.</summary>
        private void RefreshText()
        {
            if (Subject == null) return;
            _heading.text = _headingText.GetLocalizedString();
            _number.text = Subject.Number;
            _date.text = Subject.TimeAt(CaseStage.Start).Date;
            _nameLabel.text = _nameText.GetLocalizedString();
            _unknown.text = _unknownText.GetLocalizedString();
            _sealText.text = _stampText.GetLocalizedString();
            _owner.text = _identified ? Subject.Identity.OwnerName : string.Empty;
            IdentityCase identity = Subject.Identity;
            LocalizedString role = _corrected && !identity.CorrectedRole.IsEmpty ? identity.CorrectedRole : identity.OwnerRole;
            _role.text = _identified && !role.IsEmpty ? role.GetLocalizedString() : string.Empty;
        }
    }
}
