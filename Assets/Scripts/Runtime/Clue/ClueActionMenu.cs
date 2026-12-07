using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 문 화면에서 고른 단서를 쓰는 동작을 맡는다. 사용하기는 잠긴 문 옆에서 구슬을 구슬 홈에 끼우고,
    /// 조합하기는 조합 화면을 연다. 버튼 칸 같은 화면은 없다.
    /// </summary>
    public class ClueActionMenu : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("단서 정보와 구슬 사용을 맡는 디렉터")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("사용하기로 구슬을 구슬 홈에 끼우는 연출")]
        [SerializeField] private LockKeyAnimator _lockAnimator;
        // 맞는 열쇠를 쓰면 보여 줄 문 여는 장면 연결 추가
        [Tooltip("맞는 열쇠를 쓰면 보여 줄 문 여는 장면")]
        [SerializeField] private GateUnlockScene _gateScene;
        // 문 여는 장면을 숨기는 설정과 건너뛴 표시 추가
        [Tooltip("켜면 맞는 구슬을 쓸 때 문 여는 장면을 보여 준다. 끄면 장면 없이 바로 문 열기로 넘어간다")]
        [SerializeField] private bool _showGateScene;
        [Tooltip("조합하기로 여는 조합 화면")]
        [SerializeField] private ClueCombiner _combiner;

        private bool _gateSceneSkipped;

        private string _target;
        private RectTransform _targetRow;

        // 리셋으로 열쇠 사용이 풀렸는데 문 여는 장면이 남아 있으면 닫도록 추가
        void Update()
        {
            // 장면을 건너뛴 경우 다음 갱신에서 장면이 끝난 것처럼 문 열기를 시작함
            if (_gateSceneSkipped)
            {
                _gateSceneSkipped = false;
                _director.Keys.StartKeyTalk();
                return;
            }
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
        /// 빨간 문 질문에서 고른 답의 구슬을 넣는 장면을 보여 준다. 장면이 끝나면 디렉터가 심연으로 데려간다. 장면 설정이 꺼져 있으면 장면 없이 다음 갱신에서 바로 심연으로 간다.
        /// orbColor(넣을 구슬 색, 결론 구슬이면 섞은 색)와 orbSeed(구슬 모양 씨앗)를 사용하며, 문 여는 장면 상태를 바꾼다.
        /// </summary>
        private void ShowAnswerOrbScene(Color orbColor, int orbSeed)
        {
            // 장면 구슬 색과 모양을 디렉터가 넘긴 값으로 씀
            ShowGateScene(orbColor, orbSeed);
        }

        // 장면을 보일지 건너뛸지 가르는 메서드 추가
        /// <summary>
        /// 맞는 구슬을 쓴 뒤 문 여는 장면을 열거나, 설정이 꺼져 있으면 건너뛴 표시를 남긴다.
        /// orbColor와 orbSeed, _showGateScene을 사용하며, 장면 창이나 _gateSceneSkipped를 바꾼다.
        /// </summary>
        private void ShowGateScene(Color orbColor, int orbSeed)
        {
            if (_showGateScene) _gateScene.Open(orbColor, orbSeed, _director.Keys.StartKeyTalk);
            else _gateSceneSkipped = true;
        }

        /// <summary>
        /// 단서를 사용한다.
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
        /// 단서로 조합을 시작한다.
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
        /// 맞으면 그 열쇠 색의 문 여는 장면을 보여 준 뒤 문을 열며 문 앞 대화를 시작하게 하고, 틀리면 튕겨 나오는 연출만 한다.
        /// _target과 누른 줄의 열쇠 자리를 사용하며, 디렉터의 열쇠 사용 상태와 문구, 연출 상태를 바꾼다.
        /// </summary>
        private void Use()
        {
            string flag = _target;
            RectTransform row = _targetRow;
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
                    // 맞는 열쇠는 자물쇠로 날아가지 않고 그 열쇠 색의 문 여는 장면을 보여 주고, 장면이 끝나면 문을 엶
                    // 장면 구슬을 문 화면 구슬과 같은 모양으로 그리도록 씨앗을 넘김
                    ShowGateScene(color, KeyGraphic.SeedOf(flag));
                    break;
            }
        }

        /// <summary>
        /// 고른 단서로 조합 화면을 연다. 미로를 움직이는 중이 아니거나 맞는 열쇠가 자물쇠로 날아가는 중이면 지금은 조합할 수 없다고 안내한다.
        /// _target과 누른 줄의 열쇠 자리, 디렉터 상태를 사용하며, 조합 화면 상태를 바꾼다.
        /// </summary>
        private void Combine()
        {
            string flag = _target;
            RectTransform row = _targetRow;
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
