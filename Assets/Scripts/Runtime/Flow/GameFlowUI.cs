using UnityEngine.Localization;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>필드 UI(말 걸기 안내, 텍스트 상자)와 만남 UI를 상태에 맞게 켜고 끈다. 에디트 모드에서도 반영된다.</summary>
    [ExecuteAlways]
    public class GameFlowUI : MonoBehaviour
    {
        [Header("번역")]
        [SerializeField] private LocalizedString _interaction = new LocalizedString();
        [SerializeField] private LocalizedString _nextHint = new LocalizedString();
        [SerializeField] private LocalizedString _deskHint = new LocalizedString();
        [SerializeField] private LocalizedString _fieldHintText = new LocalizedString();

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("flow")] private GameFlow _flow;
        [SerializeField, FormerlySerializedAs("encounterGroup")] private CanvasGroup _encounterGroup;
        [SerializeField, FormerlySerializedAs("fieldGroup")] private CanvasGroup _fieldGroup;
        [SerializeField, FormerlySerializedAs("prompt")] private Text _prompt;
        [SerializeField, FormerlySerializedAs("textBox")] private GameObject _textBox;
        [SerializeField, FormerlySerializedAs("textBoxLabel")] private Text _textBoxLabel;
        [SerializeField, FormerlySerializedAs("fieldHint")] private Text _fieldHint;
        [SerializeField, FormerlySerializedAs("fadeOverlay")] private Image _fadeOverlay;

        [Header("초상화")]
        [Tooltip("텍스트 상자 왼쪽의 초상화")]
        [SerializeField, FormerlySerializedAs("portrait")] private Image _portrait;
        [Tooltip("초상화가 있을 때 글자를 오른쪽으로 미는 비율 (상자 너비 기준)")]
        [SerializeField, FormerlySerializedAs("portraitWidth"), Range(0f, 0.5f)] private float _portraitWidth = 0.2f;

        [Header("넘김 표시")]
        [Tooltip("텍스트 상자 오른쪽 아래의 삼각형. 한 줄이 다 찍히면 보여 Space·Enter로 넘길 수 있음을 알린다")]
        [SerializeField] private Text _advanceMark;
        [Tooltip("삼각형이 위아래로 오르내리는 폭 (픽셀)")]
        [SerializeField] private float _markBob = 4f;
        [Tooltip("삼각형이 오르내리는 빠르기 (초당 왕복 수)")]
        [SerializeField] private float _markBobSpeed = 1.5f;

        private bool _markBaseSaved;
        private Vector2 _markBasePos;
        // 다른 씬으로 어두워지기 직전에 만남 UI를 보이고 있었는지
        private bool _encShownBeforeLeave;

        void Update()
        {
            if (_flow == null) return;
            bool enc = _flow.CurrentState == GameFlow.State.Encounter || _flow.CurrentState == GameFlow.State.ZoomOut
                       || _flow.DeskFieldTalk;
            // 다른 씬으로 어두워지는 동안에는 떠나기 직전의 UI를 그대로 둔다. 필드나 게임오버에서 떠날 때 지난 대화가 다시 보이지 않게 한다.
            if (_flow.CurrentState == GameFlow.State.SceneOut) enc = _encShownBeforeLeave;
            _encShownBeforeLeave = enc;
            bool hidden = _flow.IsCutting || _flow.GuidesHidden;
            SetGroup(_encounterGroup, enc && !hidden);
            SetGroup(_fieldGroup, !enc && !hidden);

            if (!enc)
            {
                FieldInteractable n = _flow.Nearest;
                string p = _flow.Conversation.Showing ? "" : n != null ? (_interaction.IsEmpty ? "" : _interaction.GetLocalizedString(n.Verb, n.DisplayName)) : "";
                if (_prompt != null && _prompt.text != p) _prompt.text = p;
                if (_textBox != null && _textBox.activeSelf != _flow.Conversation.Showing) _textBox.SetActive(_flow.Conversation.Showing);
                bool hasPortrait = _flow.Conversation.Showing && _flow.Conversation.Portrait != null;
                if (_portrait != null)
                {
                    if (_portrait.enabled != hasPortrait) _portrait.enabled = hasPortrait;
                    if (hasPortrait && _portrait.sprite != _flow.Conversation.Portrait) _portrait.sprite = _flow.Conversation.Portrait;
                }
                if (_textBoxLabel != null)
                {
                    RectTransform rt = _textBoxLabel.rectTransform;
                    float x = hasPortrait && _portrait != null ? _portraitWidth : 0f;
                    if (!Mathf.Approximately(rt.anchorMin.x, x)) rt.anchorMin = new Vector2(x, rt.anchorMin.y);
                    Typewriter.SetText(_textBoxLabel, _flow.Conversation.Text ?? "");
                }
                if (_advanceMark != null && Application.isPlaying) UpdateAdvanceMark(_flow.Conversation.Showing && !Typewriter.AnyTyping);
                if (_fieldHint != null)
                {
                    string h = _flow.Conversation.Showing ? (_nextHint.IsEmpty ? "" : _nextHint.GetLocalizedString()) : _flow.UsesDeskView ? (_deskHint.IsEmpty ? "" : _deskHint.GetLocalizedString()) : (_fieldHintText.IsEmpty ? "" : _fieldHintText.GetLocalizedString());
                    if (_fieldHint.text != h) _fieldHint.text = h;
                }
            }

            if (_fadeOverlay != null)
            {
                var c = new Color(0f, 0f, 0f, _flow.Fade);
                // 앞 씬에서 밀려나듯 넘어온 첫 화면은 번쩍임이 어둠 위를 덮는다.
                Color cover = _flow.ArrivalCover;
                if (cover.a > 0f) c = Color.Lerp(c, new Color(cover.r, cover.g, cover.b, 1f), cover.a);
                if (_fadeOverlay.color != c) _fadeOverlay.color = c;
            }
        }

        /// <summary>
        /// 넘김 삼각형을 켜거나 끄고, 켜져 있으면 제자리에서 위아래로 오르내리게 한다.
        /// on과 _markBob, _markBobSpeed를 사용하며, _advanceMark의 enabled와 anchoredPosition을 바꾼다.
        /// </summary>
        private void UpdateAdvanceMark(bool on)
        {
            RectTransform rt = _advanceMark.rectTransform;
            // 씬에 저장된 위치를 기준점으로 삼아 그 위로만 오르내린다.
            if (!_markBaseSaved) { _markBasePos = rt.anchoredPosition; _markBaseSaved = true; }
            if (_advanceMark.enabled != on) _advanceMark.enabled = on;
            float y = on ? _markBob * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _markBobSpeed * 2f * Mathf.PI)) : 0f;
            rt.anchoredPosition = _markBasePos + new Vector2(0f, y);
        }

        /// <summary>
        /// CanvasGroup을 보이게 하거나 숨긴다.
        /// g, on을 사용하며, 투명도와 입력 차단 여부를 바꾼다.
        /// </summary>
        private static void SetGroup(CanvasGroup g, bool on)
        {
            if (g == null) return;
            float a = on ? 1f : 0f;
            if (!Mathf.Approximately(g.alpha, a)) g.alpha = a;
            if (g.interactable != on) g.interactable = on;
            if (g.blocksRaycasts != on) g.blocksRaycasts = on;
        }
    }
}
