using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대화 판의 자리를 화면과 말하는 사람에 맞춰 옮긴다.
    /// 책상 화면에서 상대가 말하면 머리 옆 판 자리로, 서술과 행동은 아래 판 자리로, 미로 화면은 얼굴 칸 오른쪽 자리로 옮기고 이름 띠와 선택지 창 자리도 맞춘다.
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

        /// <summary>
        /// 화면과 줄의 종류에 맞춰 판, 이름 띠, 선택지 창의 앵커를 바꾼다.
        /// deskTalk(책상 화면 대화인지), speech(상대의 말 줄인지), choicesShown(선택지 창이 떠 있는지)을 사용하며, 세 RectTransform의 앵커와 피벗을 바꾼다.
        /// </summary>
        public void Place(bool deskTalk, bool speech, bool choicesShown)
        {
            bool head = deskTalk && speech && _useHeadPlate;
            if (head) SetAnchors(_plate, _headAnchorMin, _headAnchorMax);
            else if (deskTalk) SetAnchors(_plate, _deskBottomAnchorMin, _deskBottomAnchorMax);
            else SetAnchors(_plate, _mazeAnchorMin, _mazeAnchorMax);

            // 이름 띠는 머리 옆 판에서는 상대 쪽 끝에, 미로 판에서는 얼굴 칸 쪽인 왼쪽 끝에 붙는다.
            float side = head && _headBandOnRight ? 1f : 0f;
            SetAnchors(_nameBand, new Vector2(side, 1f), new Vector2(side, 1f));
            Vector2 pivot = new Vector2(side, 0f);
            if (_nameBand.pivot != pivot) _nameBand.pivot = pivot;
            Vector2 bandPos = new Vector2(0f, -_bandOverlap);
            if (_nameBand.anchoredPosition != bandPos) _nameBand.anchoredPosition = bandPos;

            // 상대의 말이 머리 옆 판에 남아 있으면 선택지는 아래 자리에 뜬다.
            bool choiceBelow = head && choicesShown;
            SetAnchors(_choiceWindow, choiceBelow ? _choiceBottomAnchorMin : _choiceAboveAnchorMin, choiceBelow ? _choiceBottomAnchorMax : _choiceAboveAnchorMax);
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
