using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 미로를 걷는 동안 화면 가장자리에 지금 알아낼 것과 모은 기억을 보인다.
    /// </summary>
    public class MazeHud : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("문 화면이 열린 동안에는 숨긴다")]
        [SerializeField] private DoorScreen _doorScreen;
        [SerializeField] private CanvasGroup _group;

        [Header("지금 알아낼 것")]
        [SerializeField] private GameObject _goalRoot;
        [SerializeField] private TMP_Text _goalTitle;
        [SerializeField] private TMP_Text _goalText;

        [Header("모은 기억")]
        [SerializeField] private GameObject _bagRoot;
        [SerializeField] private TMP_Text _bagTitle;
        [SerializeField] private TMP_Text _bagKey;
        [SerializeField] private KeyGraphic[] _orbs = new KeyGraphic[0];
        [Tooltip("평소 구슬의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _orbAlpha = 0.75f;
        [Tooltip("새 구슬이 크고 진하게 보였다가 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _newSeconds = 1.2f;
        [SerializeField, Min(1f)] private float _newScale = 1.8f;

        private int _count;
        private float _newT;

        void Update()
        {
            bool show = CanShow();
            _group.alpha = show ? 1f : 0f;
            if (!show) return;
            RefreshGoal();
            RefreshBag();
        }

        /// <summary>
        /// 걷는 중이라 HUD를 보일 때인지 판단한다.
        /// 디렉터의 모드와 연출 상태, 문 화면 상태를 사용하며, 보일 때면 true를 반환한다.
        /// </summary>
        private bool CanShow()
        {
            return _director.AcceptInput && _director.MazeStage && _director.CurrentMode == EyeMazeDirector.Mode.Gaze
                && !_doorScreen.IsOpen && !_director.Judge.IsReading && !_director.Judge.MessageHoldsMaze
                && !_director.Keys.View.Pending && !_director.Judge.AbyssPulling && !_director.Fragments.IsPuzzleOpen
                && !_director.Gates.IsRevealing && !_director.Combine.IsCombining && !_director.Inquiry.Conclusion.Active
                && !ModalInput.Blocks(Modal.Encounter);
        }

        /// <summary>
        /// 다음에 열 문의 질문을 보인다. 남은 문이 없으면 숨긴다.
        /// 디렉터의 다음 문 질문과 화면 문구를 사용하며, 목표 글과 표시를 바꾼다.
        /// </summary>
        private void RefreshGoal()
        {
            string question = _director.Inquiry.NextGateQuestion();
            bool show = !string.IsNullOrEmpty(question);
            if (_goalRoot.activeSelf != show) _goalRoot.SetActive(show);
            if (!show) return;
            SetText(_goalTitle, Strings.Get("ui.hud_goal"));
            SetText(_goalText, _director.Client.Personalize(question));
        }

        /// <summary>
        /// 가진 파편 수만큼 구슬을 보이고 새 구슬은 잠깐 키운다. 파편이 없으면 숨긴다.
        /// 단서 목록과 _newT를 사용하며, 구슬 모습과 글, _count를 바꾼다.
        /// </summary>
        private void RefreshBag()
        {
            ClueInventory inventory = _director.Inventory;
            int count = Mathf.Min(inventory.Clues().Count, _orbs.Length);
            if (count > _count) _newT = _newSeconds;
            _count = count;
            _newT = Mathf.Max(0f, _newT - Time.deltaTime);

            if (_bagRoot.activeSelf != count > 0) _bagRoot.SetActive(count > 0);
            if (count == 0) return;
            SetText(_bagTitle, Strings.Get("ui.hud_bag", ("count", inventory.Clues().Count)));
            SetText(_bagKey, Strings.Get("ui.hud_bag_key"));
            for (int i = 0; i < _orbs.Length; i++)
            {
                bool show = i < count;
                KeyGraphic orb = _orbs[i];
                if (orb.transform.parent.gameObject.activeSelf != show) orb.transform.parent.gameObject.SetActive(show);
                if (!show) continue;
                string flag = inventory.Clues()[i];
                orb.Seed = KeyGraphic.SeedOf(flag);
                orb.Broken = inventory.NeedsCombining(flag);
                orb.Portion = inventory.CluePortion(flag);
                float glow = i == count - 1 ? _newT / _newSeconds : 0f;
                Color color = inventory.ClueColor(flag);
                color.a *= Mathf.Lerp(_orbAlpha, 1f, glow);
                if (orb.color != color) orb.color = color;
                orb.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _newScale, glow);
            }
        }

        /// <summary>
        /// 글이 바뀔 때만 넣는다.
        /// label과 value를 사용하며, label의 글을 바꾼다.
        /// </summary>
        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
