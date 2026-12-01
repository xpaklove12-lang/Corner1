using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 단서 목록에서 단서를 누르면 단서 칸 왼쪽, 그 줄 높이에 사용하기, 조사하기, 조합하기 버튼을 띄운다.
    /// 사용하기는 잠긴 문 옆에서 구슬을 구슬 홈에 끼우고, 조사하기는 그 단서의 요약 창을 열고, 조합하기는 조합 화면을 연다.
    /// </summary>
    public class ClueActionMenu : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("단서 정보와 구슬 사용을 맡는 디렉터")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("조사하기로 여는 단서 요약 창")]
        [SerializeField] private FragmentRecapUI _recap;
        [Tooltip("사용하기로 구슬을 구슬 홈에 끼우는 연출")]
        [SerializeField] private LockKeyAnimator _lockAnimator;
        [Tooltip("조합하기로 여는 조합 화면")]
        [SerializeField] private ClueCombiner _combiner;
        [Tooltip("맞는 구슬을 끼운 뒤 닫을 단서 칸")]
        [SerializeField] private SidePanel _cluePanel;
        [Tooltip("열고 닫을 버튼 칸. 기본으로 꺼 둔다")]
        [SerializeField] private RectTransform _menu;
        [SerializeField] private Button _useButton;
        [SerializeField] private Button _examineButton;
        [SerializeField] private Button _combineButton;

        private string _target;
        private RectTransform _targetRow;

        /// <summary>버튼 칸이 열려 있는지</summary>
        public bool IsOpen => _menu.gameObject.activeSelf;

        void Awake()
        {
            // 버튼 클릭은 Play를 시작할 때 한 번만 연결한다.
            if (!Application.isPlaying) return;
            _useButton.onClick.AddListener(Use);
            _examineButton.onClick.AddListener(Examine);
            _combineButton.onClick.AddListener(Combine);
        }

        /// <summary>
        /// 단서의 버튼 칸을 그 줄 높이에 연다. 같은 단서의 칸이 이미 열려 있으면 닫는다.
        /// flag(단서 플래그)와 row(누른 줄)를 사용하며, _target, _targetRow, 버튼 칸의 활성 상태와 높이를 바꾼다.
        /// </summary>
        public void Toggle(string flag, RectTransform row)
        {
            if (IsOpen && _target == flag)
            {
                Close();
                return;
            }
            _target = flag;
            _targetRow = row;
            _menu.gameObject.SetActive(true);
            // 버튼 칸 위쪽을 누른 줄 위쪽에 맞춘다.
            Vector3 p = _menu.position;
            p.y = row.position.y;
            _menu.position = p;
        }

        /// <summary>
        /// 버튼 칸을 닫는다.
        /// 입력값은 없으며, _target, _targetRow와 버튼 칸의 활성 상태를 바꾼다.
        /// </summary>
        public void Close()
        {
            _target = null;
            _targetRow = null;
            if (_menu.gameObject.activeSelf) _menu.gameObject.SetActive(false);
        }

        /// <summary>
        /// 누른 줄의 구슬 그림 자리를 찾는다. 구슬 그림이 없으면 줄 자리다.
        /// row를 사용하며, 구슬이 날아갈 출발 자리를 반환한다.
        /// </summary>
        public static RectTransform KeyStartOf(RectTransform row)
        {
            KeyGraphic rowKey = row.GetComponentInChildren<KeyGraphic>();
            return rowKey != null ? rowKey.rectTransform : row;
        }

        /// <summary>
        /// 고른 구슬을 지금 서 있는 잠긴 문의 구슬 홈에 끼운다. 문 옆이 아니면 쓸 곳이 없다고 안내한다.
        /// 맞으면 끼우는 연출 뒤 단서 칸을 닫고 문 앞 대화를 시작하게 하고, 틀리면 튕겨 나오는 연출만 한다.
        /// _target과 누른 줄의 구슬 자리를 사용하며, 버튼 칸, 디렉터의 구슬 사용 상태와 문구, 연출 상태를 바꾼다.
        /// </summary>
        private void Use()
        {
            string flag = _target;
            RectTransform row = _targetRow;
            Close();
            if (flag == null) return;
            RectTransform from = KeyStartOf(row);
            Color color = _director.ClueColor(flag);
            switch (_director.UseKey(flag))
            {
                case EyeMazeDirector.KeyUseResult.NoLock:
                    _director.Message = Strings.Get("msg.key_no_lock");
                    break;
                case EyeMazeDirector.KeyUseResult.Wrong:
                    _lockAnimator.Play(flag, color, from, false, null);
                    break;
                case EyeMazeDirector.KeyUseResult.Right:
                    _lockAnimator.Play(flag, color, from, true, () =>
                    {
                        _cluePanel.SetShown(false);
                        _director.StartKeyTalk();
                    });
                    break;
            }
        }

        /// <summary>
        /// 고른 단서의 요약 창을 열고 버튼 칸을 닫는다. 미로 파편은 회상 다시 보기를 함께 보이고, 조합한 구슬은 이름과 설명만 보인다.
        /// _target과 디렉터의 단서 정보를 사용하며, 요약 창 상태와 버튼 칸을 바꾼다.
        /// </summary>
        private void Examine()
        {
            string flag = _target;
            Close();
            if (flag == null) return;
            MemoryFragment f = _director.ClueFragment(flag);
            if (f != null) _recap.Open(f);
            else _recap.OpenText(_director.ClueTitle(flag), _director.ClueText(flag));
        }

        /// <summary>
        /// 고른 단서로 조합 화면을 연다. 미로를 움직이는 중이 아니면 지금은 조합할 수 없다고 안내한다.
        /// _target과 누른 줄의 구슬 자리, 디렉터 상태를 사용하며, 버튼 칸과 조합 화면 상태를 바꾼다.
        /// </summary>
        private void Combine()
        {
            string flag = _target;
            RectTransform row = _targetRow;
            Close();
            if (flag == null) return;
            if (!_director.MazeStage || _director.CurrentMode != EyeMazeDirector.Mode.Gaze || _director.IsReading)
            {
                _director.Message = Strings.Get("msg.combine_not_now");
                return;
            }
            _combiner.Begin(flag, KeyStartOf(row));
        }
    }
}
