using System;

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
        // 맞는 열쇠를 쓰면 보여 줄 문 여는 장면 연결 추가
        [Tooltip("맞는 열쇠를 쓰면 보여 줄 문 여는 장면")]
        [SerializeField] private GateUnlockScene _gateScene;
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

        // 리셋으로 열쇠 사용이 풀렸는데 문 여는 장면이 남아 있으면 닫도록 추가
        void Update()
        {
            if (_gateScene.IsOpen && !_director.Keys.View.Pending) _gateScene.Close();
        }

        // 빨간 문 질문의 답으로 고른 구슬을 넣는 장면을 보여 주도록 연결 추가
        void OnEnable()
        {
            if (Application.isPlaying) _director.Inquiry.AnswerOrbChosen += ShowAnswerOrbScene;
        }

        void OnDisable()
        {
            if (Application.isPlaying) _director.Inquiry.AnswerOrbChosen -= ShowAnswerOrbScene;
        }

        /// <summary>
        /// 빨간 문 질문에서 고른 답의 구슬을 넣는 장면을 보여 준다. 버튼 칸과 단서 칸을 닫고, 장면이 끝나면 디렉터가 심연으로 데려간다.
        /// orbColor(넣을 구슬 색, 결론 구슬이면 섞은 색)와 orbSeed(구슬 모양 씨앗)를 사용하며, 버튼 칸, 단서 칸 표시, 문 여는 장면 상태를 바꾼다.
        /// </summary>
        private void ShowAnswerOrbScene(Color orbColor, int orbSeed)
        {
            Close();
            _cluePanel.SetShown(false);
            // 장면 구슬 색과 모양을 디렉터가 넘긴 값으로 씀
            _gateScene.Open(orbColor, orbSeed, _director.Keys.StartKeyTalk);
        }

        /// <summary>
        /// 단서의 버튼 칸을 그 줄 높이에 연다. 같은 단서의 칸이 이미 열려 있으면 닫는다.
        /// flag(단서 플래그)와 row(누른 줄)를 사용하며, _target, _targetRow, 버튼 칸의 활성 상태와 높이를 바꾼다.
        /// </summary>
        public void Toggle(string flag, RectTransform row)
        {
            // 문 여는 장면이 끝나 열쇠를 쓰기 전에는 버튼 칸을 열지 않음
            if (_director.Keys.View.Pending) return;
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
        /// 버튼 칸을 열지 않고 단서를 사용한다.
        /// flag와 row를 사용하며, Use가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void UseClue(string flag, RectTransform row)
        {
            _target = flag;
            _targetRow = row;
            Use();
        }

        /// <summary>끼운 구슬이 틀렸을 때 알린다</summary>
        public event Action WrongKey;

        /// <summary>
        /// 버튼 칸을 열지 않고 단서로 조합을 시작한다.
        /// flag와 row를 사용하며, Combine이 바꾸는 상태를 바꾼다.
        /// </summary>
        public void CombineClue(string flag, RectTransform row)
        {
            _target = flag;
            _targetRow = row;
            Combine();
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
        /// 고른 열쇠를 지금 서 있는 잠긴 문의 자물쇠에 끼운다. 문 옆이 아니면 쓸 곳이 없다고 안내한다.
        /// 맞으면 단서 칸을 닫고 그 열쇠 색의 문 여는 장면을 보여 준 뒤 문을 열며 문 앞 대화를 시작하게 하고, 틀리면 튕겨 나오는 연출만 한다.
        /// _target과 누른 줄의 열쇠 자리를 사용하며, 버튼 칸, 디렉터의 열쇠 사용 상태와 문구, 연출 상태를 바꾼다.
        /// </summary>
        private void Use()
        {
            string flag = _target;
            RectTransform row = _targetRow;
            Close();
            if (flag == null) return;
            RectTransform from = KeyStartOf(row);
            Color color = _director.Inventory.ClueColor(flag);
            switch (_director.Keys.UseKey(flag))
            {
                case KeyGate.UseResult.NoLock:
                    _director.Messages.Show(Strings.Get("msg.key_no_lock"));
                    break;
                case KeyGate.UseResult.Wrong:
                    // 문 화면처럼 따로 알리는 곳이 있으면 자물쇠 연출 대신 맡긴다.
                    if (WrongKey != null) WrongKey.Invoke();
                    else _lockAnimator.Play(flag, color, from, false, null);
                    break;
                // 눈을 깜빡이거나 미로가 바뀌는 중에는 열쇠를 쓰지 않고 알림
                case KeyGate.UseResult.Busy:
                    _director.Messages.Show(Strings.Get("msg.key_not_now"));
                    break;
                case KeyGate.UseResult.Right:
                    // 맞는 열쇠는 자물쇠로 날아가지 않고 단서 칸을 닫은 뒤 그 열쇠 색의 문 여는 장면을 보여 주고, 장면이 끝나면 문을 엶
                    _cluePanel.SetShown(false);
                    // 장면 구슬을 단서 칸 구슬과 같은 모양으로 그리도록 씨앗을 넘김
                    _gateScene.Open(color, KeyGraphic.SeedOf(flag), _director.Keys.StartKeyTalk);
                    break;
            }
        }

        /// <summary>
        /// 고른 단서의 요약 창을 열고 버튼 칸을 닫는다. 미로 파편은 파편 이름과 글, 조합한 열쇠는 이름과 설명을 보인다.
        /// _target과 디렉터의 단서 정보를 사용하며, 요약 창 상태와 버튼 칸을 바꾼다.
        /// </summary>
        private void Examine()
        {
            string flag = _target;
            Close();
            if (flag == null) return;
            MemoryFragment f = _director.Inventory.ClueFragment(flag);
            if (f != null) _recap.Open(f);
            else _recap.OpenText(_director.Inventory.ClueTitle(flag), _director.Inventory.ClueText(flag));
        }

        /// <summary>
        /// 고른 단서로 조합 화면을 연다. 미로를 움직이는 중이 아니거나 맞는 열쇠가 자물쇠로 날아가는 중이면 지금은 조합할 수 없다고 안내한다.
        /// _target과 누른 줄의 열쇠 자리, 디렉터 상태를 사용하며, 버튼 칸과 조합 화면 상태를 바꾼다.
        /// </summary>
        private void Combine()
        {
            string flag = _target;
            RectTransform row = _targetRow;
            Close();
            if (flag == null) return;
            // 열쇠가 자물쇠로 날아가는 동안에는 그 열쇠가 소비되기 전이라 조합을 막음
            // 심연으로 빨려 들어가는 동안에도 조합을 막음
            // 성도 퍼즐이 열려 있는 동안에도 조합을 막음
            if (!_director.MazeStage || _director.CurrentMode != EyeMazeDirector.Mode.Gaze || _director.Judge.IsReading || _director.Keys.View.Pending || _director.Judge.AbyssPulling || _director.Fragments.IsPuzzleOpen)
            {
                _director.Messages.Show(Strings.Get("msg.combine_not_now"));
                return;
            }
            _combiner.Begin(flag, KeyStartOf(row));
        }
    }
}
