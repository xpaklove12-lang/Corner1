using UnityEngine;

namespace EyeMaze
{
    /// <summary>실험 씬에 놓인 눈과 미로를 광선 퍼즐에 연결한다.</summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-40)]
    public sealed class IrisTrial : MonoBehaviour
    {
        [Header("실험 연결")]
        [SerializeField] private RingMaze _maze;
        [SerializeField] private IrisView _view;
        [SerializeField] private IrisBeams _beams;

        [Header("첫 상담에서 이어질 때")]
        [SerializeField] private GameObject _previewGuest;
        [SerializeField] private GameObject _dalton;
        [SerializeField] private IrisConsultation _consultation;

        [Header("메카닉 검증")]
        [Tooltip("재생을 시작할 때 나디아와 미로 눈을 뜬 채로 유지한다. 끄고 다시 재생하면 원래대로 깜박인다.")]
        [SerializeField] private bool _keepEyesOpen = true;

        void Start()
        {
            if (!Application.IsPlaying(gameObject)) return;
            // PeekSceneFlow가 Awake에서 읽어 둔 진입 경로를 사용한다.
            bool fromDesk = SceneTransition.ArrivedIntoMaze && _dalton != null;
            if (fromDesk)
            {
                if (_previewGuest != null) _previewGuest.SetActive(false);
                _dalton.SetActive(true);
            }
            RingMazePlayer player = _maze.GetComponent<RingMazePlayer>();
            player.PresentationOnly = true;
            player.KeepEyesOpen = _keepEyesOpen;
            _view.Bind(_maze, player.Seal);
            int stage = 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (fromDesk && DaltonJump.Target >= DaltonStep.Anger)
            {
                DaltonStep step = DaltonJump.Target;
                if (step <= DaltonStep.AfterIris) DaltonJump.Clear();
                stage = Mathf.Min((int)step - (int)DaltonStep.Anger, 3);
                GameSound.JumpToDaltonTrack(stage > 0);
                _consultation.RestoreMemories(stage, _view);
                if (step >= DaltonStep.AfterIris)
                {
                    _beams.Prepare(player, _consultation, stage - 1);
                    _beams.enabled = false;
                    _consultation.Finish();
                    return;
                }
            }
#endif
            _beams.Prepare(player, fromDesk ? _consultation : null, stage);
        }

#if UNITY_EDITOR
        private int _viewRevision;
        private int _beamRevision;

        void OnEnable()
        {
            if (Application.IsPlaying(gameObject) || _maze == null) return;
            _maze.PreviewDrawing = DrawPreview;
        }

        void OnDisable()
        {
            if (_maze != null) _maze.PreviewDrawing = null;
        }

        void Update()
        {
            if (Application.IsPlaying(gameObject) || _maze == null || _beams == null || _view == null) return;
            int view = UnityEditor.EditorUtility.GetDirtyCount(_view);
            int beams = UnityEditor.EditorUtility.GetDirtyCount(_beams);
            if (_maze.PreviewDrawing != null && _viewRevision == view && _beamRevision == beams) return;
            _viewRevision = view;
            _beamRevision = beams;
            _maze.PreviewDrawing = DrawPreview;
            _maze.RequestPreviewRefresh();
        }

        /// <summary>실험 씬의 미로와 시작 판을 읽어 동공 연출과 입력을 실행하지 않고 편집용 경로를 그린다.</summary>
        private void DrawPreview()
        {
            if (TryGetComponent(out PupilSeal seal)) seal.PreviewRim(_maze.transform);
            _view.Bind(_maze, null);
            _beams.DrawPreview();
        }
#endif
    }
}
