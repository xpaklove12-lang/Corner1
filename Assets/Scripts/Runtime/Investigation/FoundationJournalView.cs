using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>신원 확정이 끝난 뒤 회수물 사진 칸과 메모장 용지를 수첩과 흰 복도에 사용한다.</summary>
    internal sealed class FoundationJournalView
    {
        private static readonly int _encounterId = Shader.PropertyToID("_Encounter");
        private static readonly int _secondsId = Shader.PropertyToID("_Seconds");
        private readonly TMP_Text _body;
        private readonly RawImage _picture;
        private readonly CrtDocumentField _paper;
        private readonly RectTransform _sheet;
        private readonly RectTransform _scroll;
        private readonly Vector2 _bodyEdge;
        private readonly Material _passage;
        private readonly FacilityAtlas _atlas;
        private Texture2D _guide;
        private float _started;

        internal bool Editing => _paper.gameObject.activeSelf && !_paper.readOnly;
        internal string Draft => _paper.text.Trim();

        /// <summary>기록 창 body 옆으로 기존 picture, paper와 스크롤바를 옮기고 shader로 복도 장면을 준비한다.</summary>
        internal FoundationJournalView(TMP_Text body, RawImage picture, CrtDocumentField paper, Shader shader, FacilityAtlas atlas)
        {
            _atlas = atlas;
            _body = body;
            _bodyEdge = body.rectTransform.offsetMax;
            _picture = picture;
            _paper = paper;
            _sheet = (RectTransform)paper.transform;
            _scroll = (RectTransform)paper.verticalScrollbar.transform;
            _passage = new Material(shader);
            _picture.GetComponent<AspectRatioFitter>().enabled = false;
            _picture.raycastTarget = false;
            _picture.color = Color.white;
            _paper.onFocusSelectAll = false;
            _paper.restoreOriginalTextOnEscape = false;
            _paper.characterLimit = 160;
            _paper.targetGraphic.color = new Color32(255, 245, 197, 255);
            _paper.textComponent.margin = new Vector4(12f, 8f, 12f, 8f);
            Clear();
            Transform parent = body.rectTransform.parent;
            _picture.transform.SetParent(parent, false);
            _sheet.SetParent(parent, false);
            _scroll.SetParent(parent, false);
        }

        /// <summary>조사가 끝난 records의 위험 지역을 현재 층 도면에 표시해 사진 칸에 펼친다.</summary>
        internal void ShowGuide(CaseDay[] records)
        {
            if (_guide == null) _guide = _atlas.GuideMap(records);
            _picture.texture = _guide;
            _picture.material = null;
            _picture.gameObject.SetActive(true);
        }

        /// <summary>렌즈의 마지막 사진 photo와 메모 note를 열고 edit일 때만 직접 쓸 수 있게 한다.</summary>
        internal void ShowNote(Texture photo, string note, bool edit)
        {
            _picture.texture = photo;
            _picture.material = null;
            _picture.gameObject.SetActive(true);
            _paper.readOnly = !edit;
            _paper.gameObject.SetActive(true);
            _paper.ShowText(note, false);
            if (edit)
            {
                _paper.caretPosition = note.Length;
                _paper.ActivateInputField();
            }
        }

        /// <summary>위험 순번 index에 맞는 복도를 사진 자리에 표시하고 장면 시간을 처음으로 돌린다.</summary>
        internal void ShowPassage(int index)
        {
            _started = Time.unscaledTime;
            _passage.SetFloat(_encounterId, index);
            _passage.SetFloat(_secondsId, 0f);
            _picture.texture = Texture2D.whiteTexture;
            _picture.material = _passage;
            _picture.gameObject.SetActive(true);
        }

        /// <summary>복도가 보일 때만 지난 시간을 재질에 전달한다.</summary>
        internal void Animate()
        {
            if (_picture.material == _passage) _passage.SetFloat(_secondsId, Time.unscaledTime - _started);
        }

        /// <summary>현재 기록 창 폭에 맞춰 본문과 사진, 메모를 배치하고 선택지 앞에 필요한 높이를 반환한다.</summary>
        internal float Arrange()
        {
            if (!_picture.gameObject.activeSelf) return 0f;
            RectTransform text = _body.rectTransform;
            float width = ((RectTransform)text.parent).rect.width;
            float imageWidth = width * .45f;
            float imageHeight = imageWidth * 9f / 16f;
            text.offsetMax = _bodyEdge - new Vector2(imageWidth + 20f, 0f);
            ResponsiveWindowLayout.SetRect(_picture.rectTransform, width - imageWidth - 16f, 14f, imageWidth, imageHeight);
            float height = Mathf.Max(imageHeight, _body.GetPreferredValues(_body.text, text.rect.width, Mathf.Infinity).y);
            if (!_paper.gameObject.activeSelf) return height;

            float top = height + 30f;
            const float NOTE_HEIGHT = 118f;
            ResponsiveWindowLayout.SetRect(_sheet, 16f, top, width - 54f, NOTE_HEIGHT);
            ResponsiveWindowLayout.SetRect(_scroll, width - 38f, top, 22f, NOTE_HEIGHT);
            _paper.ForceLabelUpdate();
            return height + NOTE_HEIGHT + 16f;
        }

        /// <summary>닫은 페이지의 편집과 그림을 종료하고 일반 기록의 본문 너비를 복구한다.</summary>
        internal void Clear()
        {
            if (_paper.isFocused) _paper.DeactivateInputField();
            _paper.gameObject.SetActive(false);
            _scroll.gameObject.SetActive(false);
            _picture.gameObject.SetActive(false);
            _picture.material = null;
            _body.rectTransform.offsetMax = _bodyEdge;
        }

        /// <summary>판독실을 떠날 때 이 창이 만든 복도 재질과 도감 지도를 해제한다.</summary>
        internal void Release()
        {
            Object.Destroy(_passage);
            if (_guide != null) Object.Destroy(_guide);
        }
    }
}
