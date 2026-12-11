using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 대화 판의 자리를 화면과 말하는 사람에 맞춰 옮긴다.
    /// 책상 화면에서 상대가 말하면 머리 옆 판 자리로, 서술과 행동은 아래 판 자리로, 미로 화면은 얼굴 칸 오른쪽 자리로 옮기고 이름 띠와 선택지 창 자리도 맞춘다.
    /// 옵션을 켜면 미로 화면과 책상 화면 아래 판의 선택지는 판 안 글 바로 아래에 넣고 판 높이를 글과 선택지에 맞춘다.
    /// </summary>
    public class DialoguePlatePlacement : MonoBehaviour
    {
        [Header("판")]
        [Tooltip("자리를 옮길 대화 판")]
        [SerializeField] private RectTransform _plate;
        [Tooltip("책상 화면에서 서술, 행동, 생각 줄을 보이는 아래 판 자리의 앵커 최소값")]
        [SerializeField] private Vector2 _deskBottomAnchorMin = new Vector2(0.12f, 0.03f);
        [Tooltip("책상 화면에서 서술, 행동, 생각 줄을 보이는 아래 판 자리의 앵커 최대값")]
        [SerializeField] private Vector2 _deskBottomAnchorMax = new Vector2(0.88f, 0.30f);
        [Tooltip("켜면 책상 화면에서 상대의 말 줄을 머리 옆 판 자리에 보인다. 끄면 아래 판 자리에 보인다")]
        [SerializeField] private bool _useHeadPlate = true;
        [Tooltip("책상 화면에서 상대의 말 줄을 보이는 머리 옆 판 자리의 앵커 최소값")]
        [SerializeField] private Vector2 _headAnchorMin = new Vector2(0.03125f, 0.6343f);
        [Tooltip("책상 화면에서 상대의 말 줄을 보이는 머리 옆 판 자리의 앵커 최대값")]
        [SerializeField] private Vector2 _headAnchorMax = new Vector2(0.40625f, 0.8333f);
        [Tooltip("미로 화면에서 판이 솟는 자리의 앵커 최소값. 얼굴 칸 바로 오른쪽부터 시작한다")]
        [SerializeField] private Vector2 _mazeAnchorMin = new Vector2(0.1672f, 0.03f);
        [Tooltip("미로 화면에서 판이 솟는 자리의 앵커 최대값. 오른쪽 여백을 얼굴 칸 쪽 여백과 같게 둔다")]
        [SerializeField] private Vector2 _mazeAnchorMax = new Vector2(0.8328f, 0.30f);

        [Header("이름 띠")]
        [Tooltip("판 위 가장자리에 붙는 이름 띠")]
        [SerializeField] private RectTransform _nameBand;
        [Tooltip("머리 옆 판에서 이름 띠를 상대 쪽인 오른쪽 끝에 붙일지. 끄면 왼쪽 끝에 붙인다")]
        [SerializeField] private bool _headBandOnRight = true;
        [Tooltip("판의 좌우 끝에서 이름 띠를 안쪽으로 넣는 거리")]
        [SerializeField, Min(0f)] private float _bandSideInset;
        [Tooltip("이름 띠 아래 끝이 판 위 가장자리 안으로 들어가는 깊이. 판 테두리 두께와 같게 둔다")]
        [SerializeField] private float _bandOverlap = 3f;

        [Header("선택지 창")]
        [Tooltip("자리를 옮길 선택지 창")]
        [SerializeField] private RectTransform _choiceWindow;
        [Tooltip("판이 아래 자리에 있을 때 선택지 창이 뜨는 자리의 앵커 최소값(판 위)")]
        [SerializeField] private Vector2 _choiceAboveAnchorMin = new Vector2(0.40f, 0.32f);
        [Tooltip("판이 아래 자리에 있을 때 선택지 창이 뜨는 자리의 앵커 최대값(판 위)")]
        [SerializeField] private Vector2 _choiceAboveAnchorMax = new Vector2(0.88f, 0.32f);
        [Tooltip("판이 머리 옆에 있을 때 선택지 창이 뜨는 아래 자리의 앵커 최소값")]
        [SerializeField] private Vector2 _choiceBottomAnchorMin = new Vector2(0.12f, 0.03f);
        [Tooltip("판이 머리 옆에 있을 때 선택지 창이 뜨는 아래 자리의 앵커 최대값")]
        [SerializeField] private Vector2 _choiceBottomAnchorMax = new Vector2(0.88f, 0.03f);

        [Header("판 안 선택지")]
        [Tooltip("켜면 미로 화면에서 선택지를 따로 뜨는 창 대신 판 안 글 아래에 넣고, 판 높이를 글과 선택지에 맞춰 늘린다")]
        [SerializeField] private bool _mazeChoicesInPlate;
        [Tooltip("켜면 책상 화면 아래 판에서도 선택지를 따로 뜨는 창 대신 판 안 글 아래에 넣고, 판 높이를 글과 선택지에 맞춰 늘린다. 머리 옆 판에 말이 남아 있을 때는 넣지 않는다")]
        [SerializeField] private bool _deskChoicesInPlate;
        [Tooltip("판 높이를 잴 때 쓰는 판 글")]
        [SerializeField] private Text _plateText;
        [Tooltip("판 안에 넣을 때 숨기는 선택지 창 테두리 그림")]
        [SerializeField] private Image _choiceFrame;
        [Tooltip("판 안 선택지와 겹치므로 숨기는 판의 넘김 표시")]
        [SerializeField] private GameObject _plateAdvanceMark;
        [Tooltip("판 안 선택지 묶음의 좌우 여백(캔버스 단위)")]
        [SerializeField] private float _inPlateSideInset = 32f;
        [Tooltip("판 안 선택지 묶음 아래 끝과 판 아래 끝 사이 여백(캔버스 단위)")]
        [SerializeField] private float _inPlateBottomPad = 18f;
        [Tooltip("판 위 끝과 글 사이 여백(캔버스 단위). 판 글 칸의 위 여백과 같게 둔다")]
        [SerializeField] private float _inPlateTopPad = 20f;
        [Tooltip("글과 선택지 묶음 사이 여백(캔버스 단위)")]
        [SerializeField] private float _inPlateGap = 28f;

        /// <summary>마지막으로 자리를 맞출 때 선택지를 판 안에 넣었는지</summary>
        public bool ChoicesInPlate { get; private set; }

        /// <summary>
        /// 화면과 줄의 종류에 맞춰 판, 이름 띠, 선택지 창의 앵커를 바꾼다.
        /// deskTalk(책상 화면 대화인지), speech(상대의 말 줄인지), choicesShown(선택지 창이 떠 있는지), message(판에 보일 글)를 사용하며, 세 RectTransform의 앵커와 피벗, 선택지 창 테두리의 보임을 바꾼다.
        /// </summary>
        public void Place(bool deskTalk, bool speech, bool choicesShown, string message)
        {
            bool head = deskTalk && speech && _useHeadPlate;
            Vector2 min = head ? _headAnchorMin : deskTalk ? _deskBottomAnchorMin : _mazeAnchorMin;
            Vector2 max = head ? _headAnchorMax : deskTalk ? _deskBottomAnchorMax : _mazeAnchorMax;
            // 선택지를 판 안에 넣으면 판을 기본 높이로 되돌리지 않고 늘린 높이만 한 번 넣는다.
            bool inPlate = choicesShown && !head && (deskTalk ? _deskChoicesInPlate : _mazeChoicesInPlate);
            ChoicesInPlate = inPlate;
            if (inPlate) PlaceChoicesInPlate(min, max, message);
            else SetAnchors(_plate, min, max);

            // 이름 띠는 머리 옆 판에서는 상대 쪽 끝에, 미로 판에서는 얼굴 칸 쪽인 왼쪽 끝에 붙는다.
            float side = head && _headBandOnRight ? 1f : 0f;
            SetAnchors(_nameBand, new Vector2(side, 1f), new Vector2(side, 1f));
            Vector2 pivot = new Vector2(side, 0f);
            if (_nameBand.pivot != pivot) _nameBand.pivot = pivot;
            Vector2 bandPos = new Vector2(side == 0f ? _bandSideInset : -_bandSideInset, -_bandOverlap);
            if (_nameBand.anchoredPosition != bandPos) _nameBand.anchoredPosition = bandPos;

            if (!inPlate)
            {
                // 상대의 말이 머리 옆 판에 남아 있으면 선택지는 아래 자리에 뜬다.
                bool choiceBelow = head && choicesShown;
                SetAnchors(_choiceWindow, choiceBelow ? _choiceBottomAnchorMin : _choiceAboveAnchorMin, choiceBelow ? _choiceBottomAnchorMax : _choiceAboveAnchorMax);
                SetInset(_choiceWindow, 0f, 0f);
            }
            if (!_mazeChoicesInPlate && !_deskChoicesInPlate) return;
            // 판 안에서는 선택지 창 테두리를 숨겨 판의 일부로 보이게 하고, 넘김 표시는 ShowAdvanceMark로 따로 켠다.
            float frameAlpha = inPlate ? 0f : 1f;
            if (_choiceFrame.canvasRenderer.GetAlpha() != frameAlpha) _choiceFrame.canvasRenderer.SetAlpha(frameAlpha);
        }

        // 넘김 표시를 글 찍기 상태에 맞춰 켜는 메서드 추가
        /// <summary>
        /// 판의 넘김 표시를 켜거나 끈다.
        /// show를 사용하며, _plateAdvanceMark의 활성 상태를 바꾼다.
        /// </summary>
        public void ShowAdvanceMark(bool show)
        {
            if (_plateAdvanceMark.activeSelf != show) _plateAdvanceMark.SetActive(show);
        }

        /// <summary>
        /// 판 안 글 바로 아래에 선택지 창을 넣고, 판 위 끝을 글과 선택지가 다 들어가는 높이까지 올린다.
        /// 판이 기본 높이라 남는 자리는 선택지 아래에 둔다.
        /// min·max(지금 판 자리의 기본 앵커), message, 판 안 여백 값을 사용하며, 선택지 창과 판의 앵커, 선택지 창의 크기와 자리를 바꾼다.
        /// </summary>
        private void PlaceChoicesInPlate(Vector2 min, Vector2 max, string message)
        {
            SetAnchors(_choiceWindow, min, new Vector2(max.x, min.y));
            // 창 폭부터 맞춰 선택지 글의 줄바꿈을 새 폭으로 잰다. 자리는 판 높이를 정한 뒤 한 번만 넣는다.
            Vector2 size = new Vector2(-2f * _inPlateSideInset, _choiceWindow.sizeDelta.y);
            if (_choiceWindow.sizeDelta != size) _choiceWindow.sizeDelta = size;
            // 판 폭이 바뀌었으면 새 폭으로 글 높이를 재도록 위 끝은 둔 채 좌우와 아래 끝부터 맞춘다.
            SetAnchors(_plate, min, new Vector2(max.x, _plate.anchorMax.y));
            // 이번 프레임에 선택지 줄 수나 글이 바뀌었을 수 있어 창 높이를 바로 다시 잰다.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_choiceWindow);
            float textHeight = TextHeight(message);
            float needed = _inPlateBottomPad + _choiceWindow.rect.height + _inPlateGap + textHeight + _inPlateTopPad;
            float parentHeight = ((RectTransform)_plate.parent).rect.height;
            // 판은 그 자리의 기본 높이보다 낮아지지 않는다.
            float top = Mathf.Max(max.y, min.y + needed / parentHeight);
            SetAnchors(_plate, min, new Vector2(max.x, top));
            // 선택지 창 위 끝을 글 바로 아래에 맞춰, 선택지가 적어도 첫 선택지는 늘 글 아래 같은 자리에 온다.
            float plateHeight = (top - min.y) * parentHeight;
            float bottom = plateHeight - _inPlateTopPad - textHeight - _inPlateGap - _choiceWindow.rect.height;
            SetInset(_choiceWindow, _inPlateSideInset, Mathf.Max(_inPlateBottomPad, bottom));
        }

        /// <summary>
        /// 판 글 칸의 폭에서 글이 차지하는 높이를 잰다. 글자 크기 자동 맞춤을 켠 글은 가장 큰 크기로 잰다.
        /// message와 _plateText의 글꼴 설정을 사용하며, 캔버스 단위 높이를 반환한다.
        /// </summary>
        private float TextHeight(string message)
        {
            if (string.IsNullOrEmpty(message)) return 0f;
            TextGenerationSettings settings = _plateText.GetGenerationSettings(new Vector2(_plateText.rectTransform.rect.width, 0f));
            settings.resizeTextForBestFit = false;
            if (_plateText.resizeTextForBestFit) settings.fontSize = _plateText.resizeTextMaxSize;
            return _plateText.cachedTextGeneratorForLayout.GetPreferredHeight(message, settings) / _plateText.pixelsPerUnit;
        }

        /// <summary>
        /// 가로로 늘어나는 앵커를 쓰는 창의 좌우 여백과 아래쪽 띄움을 바뀐 경우에만 바꾼다.
        /// rect, sideInset, bottom을 사용하며, rect의 sizeDelta.x와 anchoredPosition을 바꾼다. 높이는 그대로 둔다.
        /// </summary>
        private static void SetInset(RectTransform rect, float sideInset, float bottom)
        {
            Vector2 size = new Vector2(-2f * sideInset, rect.sizeDelta.y);
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            Vector2 pos = new Vector2(0f, bottom);
            if (rect.anchoredPosition != pos) rect.anchoredPosition = pos;
        }

        /// <summary>
        /// RectTransform의 앵커를 바뀐 경우에만 바꾼다.
        /// rect, min, max를 사용하며, rect의 anchorMin과 anchorMax를 바꾼다.
        /// </summary>
        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            if (rect.anchorMin != min) rect.anchorMin = min;
            if (rect.anchorMax != max) rect.anchorMax = max;
        }
    }
}
