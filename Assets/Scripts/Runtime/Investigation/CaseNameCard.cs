using System.Collections;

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
        [SerializeField] private CanvasGroup _seal;
        [SerializeField] private TMP_Text _sealText;
        private readonly LocalizedString _stampText = new("Investigation", "case.card.stamp");
        private bool _identified;
        private float _ink;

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
        }

        /// <summary>게시판의 미상 표기를 strikeSeconds 동안 긋고 writeSeconds 동안 이름의 필획을 드러낸다.</summary>
        internal IEnumerator Write(float strikeSeconds, float writeSeconds)
        {
            _identified = true;
            _owner.text = Subject.Identity.OwnerName;
            _ink = 0f;
            _owner.OnPreRenderText += RevealInk;
            for (float t = 0f; t < strikeSeconds; t += PauseClock.DeltaTime)
            {
                _strike.fillAmount = t / strikeSeconds;
                yield return null;
            }
            _strike.fillAmount = 1f;
            for (float t = 0f; t < writeSeconds; t += PauseClock.DeltaTime)
            {
                _ink = t / writeSeconds;
                _owner.ForceMeshUpdate();
                yield return null;
            }
            _owner.OnPreRenderText -= RevealInk;
            _owner.ForceMeshUpdate();
        }

        /// <summary>이름의 글자 정보 text에서 펜이 지나간 부분만 남기도록 각 글자의 오른쪽 정점과 글꼴 좌표를 함께 자른다.</summary>
        private void RevealInk(TMP_TextInfo text)
        {
            for (int i = 0; i < text.characterCount; i++)
            {
                TMP_CharacterInfo letter = text.characterInfo[i];
                if (!letter.isVisible) continue;
                float amount = Mathf.SmoothStep(0f, 1f, _ink * text.characterCount - i);
                if (amount >= 1f) continue;
                TMP_MeshInfo mesh = text.meshInfo[letter.materialReferenceIndex];
                for (int corner = 0; corner < 2; corner++)
                {
                    int left = letter.vertexIndex + corner;
                    int right = letter.vertexIndex + 3 - corner;
                    mesh.vertices[right] = Vector3.Lerp(mesh.vertices[left], mesh.vertices[right], amount);
                    mesh.uvs0[right] = Vector4.Lerp(mesh.uvs0[left], mesh.uvs0[right], amount);
                }
            }
        }
    }
}
