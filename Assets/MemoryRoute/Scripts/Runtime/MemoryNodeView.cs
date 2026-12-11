using System.Collections;

using UnityEngine;

using TMPro;

namespace MemoryRoute
{
    /// <summary>
    /// 경로 위 기억 장면 노드의 표시. 평소에는 장면 이름만 작게 보이고,
    /// 재생 중 빛이 도착하면 그 자리에서 장면 설명과 독백이 담긴 패널이 커진다.
    /// </summary>
    public class MemoryNodeView : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private RectTransform _detailPanel;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _monologueText;

        [Header("펼침 연출")]
        [SerializeField, Min(0.01f)] private float _expandDuration = 0.35f;
        [SerializeField, Min(0.01f)] private float _collapseDuration = 0.25f;

        [Header("상태")]
        private Vector3 _detailPanelScale;

        public RectTransform RectTransform => (RectTransform)transform;

        void Awake()
        {
            // 씬에 저장된 패널 크기를 펼침의 목표 크기로 쓴다.
            _detailPanelScale = _detailPanel.localScale;
        }

        /// <summary>
        /// 노드에 보일 장면 이름 sceneName을 이름 글에 넣는다.
        /// </summary>
        public void SetSceneName(string sceneName)
        {
            _nameText.text = sceneName;
        }

        /// <summary>
        /// 장면 설명 description과 독백 monologue를 패널에 넣고, 패널을 0에서 씬 크기까지 키운다.
        /// 노드를 형제 중 맨 앞으로 올려 다른 표시 위에 보이게 한다.
        /// </summary>
        public IEnumerator Expand(string description, string monologue)
        {
            _descriptionText.text = description;
            _monologueText.text = monologue;
            transform.SetAsLastSibling();
            _detailPanel.gameObject.SetActive(true);

            yield return ScalePanel(Vector3.zero, _detailPanelScale, _expandDuration);
        }

        /// <summary>
        /// 패널을 씬 크기에서 0까지 줄인 뒤 숨기고, 다음 펼침을 위해 크기를 되돌린다.
        /// </summary>
        public IEnumerator Collapse()
        {
            yield return ScalePanel(_detailPanelScale, Vector3.zero, _collapseDuration);

            _detailPanel.gameObject.SetActive(false);
            _detailPanel.localScale = _detailPanelScale;
        }

        /// <summary>
        /// 패널 크기를 from에서 to까지 duration초 동안 부드럽게 바꾼다.
        /// </summary>
        private IEnumerator ScalePanel(Vector3 from, Vector3 to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                _detailPanel.localScale = Vector3.LerpUnclamped(from, to, t);
                yield return null;
            }

            _detailPanel.localScale = to;
        }
    }
}
