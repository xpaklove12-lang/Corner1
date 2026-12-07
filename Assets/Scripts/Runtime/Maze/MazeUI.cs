using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 미로 화면의 UI를 맡는다. 잠긴 문의 의문 문장과 자물쇠, 손님 얼굴 칸을 디렉터 상태에 맞춘다.
    /// 대화 칸과 선택지는 DialogueUI가 맡는다.
    /// </summary>
    public class MazeUI : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("공통 UI의 만남 UI 묶음. 만남 화면에서만 보이도록 이 묶음의 투명도와 입력 받기를 미로 UI에 그대로 따른다")]
        [SerializeField] private CanvasGroup _encounterGroup;
        [Tooltip("미로 UI 캔버스의 묶음. 만남 UI 묶음을 따라 보이고 숨는다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("잠긴 문에 막혔을 때 내담자에 대한 의문을 띄우는 자막. 문 화면 안에 있어 문 화면이 없는 씬에서는 비워 둔다")]
        [SerializeField] private CenterCaption _gateQuestion;
        [Tooltip("의문 문장 창의 구슬 홈. 그 문을 여는 구슬의 색으로 칠한다")]
        [SerializeField] private LockGraphic _gateLock;

        [Header("내담자 얼굴")]
        [Tooltip("지금 상담 중인 내담자의 초상화를 넣는 칸")]
        [SerializeField] private Image _clientFace;
        [Tooltip("얼굴 칸 전체. 책상 화면에서 미로에 들어가기 전에는 숨긴다")]
        [SerializeField] private GameObject _clientFacePanel;
        [Tooltip("눈 뒤에 그리는 얼굴 칸 캔버스의 묶음. 미로 UI와 같이 숨긴다")]
        [SerializeField] private CanvasGroup _clientFaceGroup;

        [Header("문 화면")]
        [Tooltip("지정하면 문 질문을 문 화면이 열린 동안에만 보인다")]
        [SerializeField] private DoorScreen _doorScreen;

        void Update()
        {
            FollowEncounterGroup();
            EyeMazeDirector d = _director;
            UpdateClientFace(d);
            // 문 질문은 문 화면 안에 있어, 문 화면이 없는 씬에서는 건너뛴다.
            if (_gateQuestion == null) return;
            // 잠긴 문 옆에 있는 동안 그 문의 의문 문장을 화면 가운데에 띄운다.
            string question = d.Inquiry.ActiveGateQuestion;
            // 문 여는 장면이 나오는 동안에는 의문 창을 내림
            bool showQuestion = question != null && !d.Keys.View.Pending
                && (_doorScreen == null || _doorScreen.IsDoorOpen);
            _gateQuestion.SetShown(showQuestion, showQuestion ? d.Client.Personalize(question) : null);
            // 자물쇠는 그 문을 여는 열쇠의 색이다.
            Color? lockColor = question != null ? d.Inquiry.ActiveGateKeyColor() : null;
            if (lockColor.HasValue && _gateLock.color != lockColor.Value) _gateLock.color = lockColor.Value;
        }

        /// <summary>
        /// 지금 상담 중인 내담자의 초상화를 얼굴 칸에 넣고, 초상화가 없으면 숨긴다. 책상 화면에서 미로에 들어가기 전에는 얼굴 칸을 통째로 숨긴다.
        /// d의 상담 케이스와 그 내담자, d.ClientFaceHidden을 사용하며, _clientFace의 그림과 표시 상태, _clientFacePanel의 활성 상태를 바꾼다.
        /// </summary>
        private void UpdateClientFace(EyeMazeDirector d)
        {
            ClientCase c = d.Client.ActiveCase;
            Sprite face = c != null && c.Npc != null ? c.Npc.Portrait : null;
            if (_clientFace.sprite != face) _clientFace.sprite = face;
            bool show = face != null;
            if (_clientFace.enabled != show) _clientFace.enabled = show;
            bool panel = !d.Judge.ClientFaceHidden;
            if (_clientFacePanel.activeSelf != panel) _clientFacePanel.SetActive(panel);
        }

        /// <summary>
        /// 미로 UI 캔버스를 공통 UI의 만남 UI 묶음과 같은 투명도, 입력 받기 상태로 맞춘다. 만남 화면이 아닐 때 미로 UI가 함께 숨는다.
        /// _encounterGroup을 사용하며, _group의 투명도, 상호작용, 입력 막기와 얼굴 칸 묶음의 투명도를 바꾼다.
        /// </summary>
        private void FollowEncounterGroup()
        {
            if (_encounterGroup == null || _group == null) return;
            if (_clientFaceGroup != null) _clientFaceGroup.alpha = _encounterGroup.alpha;
            if (!Mathf.Approximately(_group.alpha, _encounterGroup.alpha)) _group.alpha = _encounterGroup.alpha;
            if (_group.interactable != _encounterGroup.interactable) _group.interactable = _encounterGroup.interactable;
            if (_group.blocksRaycasts != _encounterGroup.blocksRaycasts) _group.blocksRaycasts = _encounterGroup.blocksRaycasts;
        }
    }
}
