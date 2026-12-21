using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 책상 오른쪽 모니터의 상담 기록 화면의 진행을 맡는다. 모니터를 누르면 확대해 열고, 입력을 나눠 주고, 화면을 그리게 한다.
    /// 상대가 나가 혼자 남은 시간에는 확대한 화면에서 상담 기록을 써 넣게 한다.
    /// 사람 추적은 HologramVisitors, 확대는 HologramZoom, 쓰기는 HologramTyping, 그리기는 HologramProfileView와 HologramRecordBoard가 맡는다.
    /// </summary>
    // 상담 기록 모니터 화면이라 클래스 이름을 HologramUI에서 MonitorUI로 바꿈
    public class MonitorUI : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("책상 화면 흐름. 화면을 보일 때와 열 수 있는 때, 화면 어두움, 카메라를 읽는다")]
        [SerializeField] private GameFlow _flow;
        // 고장 난 모니터의 꺼짐과 켜짐을 맡는 컴포넌트 연결 추가
        [SerializeField] private MonitorPower _power;
        [Tooltip("바탕 화면과 프로그램 창들. 상담 기록 창이 열려 있을 때만 프로그램 입력을 받는다")]
        [SerializeField] private MonitorDesktop _desktop;
        [Tooltip("관리자 화면의 상담 호출 버튼. 관리자를 볼 때, 기록을 쓰지 않는 동안 보인다")]
        [SerializeField] private MonitorCallButton _callButton;
        [SerializeField] private FirstConsultation _firstConsultation;
        [SerializeField] private HologramProfile _dalton;
        [Tooltip("이 씬의 책상 손님과 그 사람의 기록 정보. 손님이 방에 들어오면 만난 사람이 된다")]
        [SerializeField] private HologramGuest[] _guests = new HologramGuest[0];
        [Tooltip("확대 화면에서 ← →로 넘겨 보는 관리자들. 이 순서로 보이고, 만나지 않은 관리자는 이름과 사진 없이 기본 정보만 보인다")]
        [SerializeField] private HologramProfile[] _managers = new HologramProfile[0];

        [Header("모니터")]
        [Tooltip("모니터 그림. 이 그림 영역 안을 누르면 확대한다")]
        [SerializeField] private SpriteRenderer _monitorBody;
        [Tooltip("방 안 모니터 화면 구멍에 놓인 화면. 확대할 때 카메라가 이 가운데로 다가간다")]
        [SerializeField] private RectTransform _roomScreen;
        [Tooltip("프로그램 화면을 렌더 텍스처에 그리는 카메라. 책상 화면이 보일 때만 켠다")]
        [SerializeField] private Camera _screenCamera;

        [Header("확대")]
        [Tooltip("확대 화면과 기록 안내 글을 담은 캔버스 전체의 투명도. 화면이 어두워지면 함께 어두워진다")]
        [SerializeField] private CanvasGroup _overlayGroup;
        [Tooltip("확대가 끝날 때 겹치는 모니터 테두리와 1배 화면")]
        [SerializeField] private CanvasGroup _zoomGroup;
        [Tooltip("확대 화면 안의 1배 프로그램 화면. 사람 칸 클릭 위치를 이 안의 좌표로 바꾼다")]
        [SerializeField] private RectTransform _zoomScreen;
        // 모니터 확대에 짧은 암전 시간표와 검은 막 칸 추가, 한 번에 다가가는 시간과 테두리 겹침 시작점 칸 제거
        [Tooltip("모니터로 다가가거나 돌아오는 동안 화면을 가리는 검은 막")]
        [SerializeField] private CanvasGroup _blackGroup;
        // 확대 동안 화면 휨을 펴는 후처리 칸 추가
        [Tooltip("확대한 동안 책상 화면의 휨(파니니 투영)을 펴는 후처리. 세기는 코드가 켜고 끈다")]
        [SerializeField] private Volume _flatVolume;
        [Tooltip("누른 뒤 화면이 완전히 어두워지기까지의 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _dimSeconds = 0.15f;
        [Tooltip("화면이 완전히 까만 시간 (초). 이 사이에 확대의 가운데 구간을 건너뛴다")]
        [SerializeField, Min(0f)] private float _blackSeconds = 0.0333f;
        [Tooltip("다시 밝아지며 확대가 내려앉는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _brightenSeconds = 0.3f;
        [Tooltip("어두워지는 동안 다가가는 정도. 0은 방 화면, 1은 확대 끝이고 배율의 로그 비율이다")]
        [SerializeField, Range(0f, 1f)] private float _progressBeforeBlack = 0.12f;
        [Tooltip("다시 보일 때 이미 다가가 있는 정도. 0은 방 화면, 1은 확대 끝이고 배율의 로그 비율이다")]
        [SerializeField, Range(0f, 1f)] private float _progressAfterBlack = 0.85f;
        [Tooltip("다가간 뒤 모니터 화면 구멍이 화면 높이에서 차지하는 비율. 확대 테두리 그림의 화면 구멍(990/1080)과 맞춘다")]
        [SerializeField, Range(0.1f, 1f)] private float _zoomScreenFill = 0.9166667f;
        [Tooltip("다 다가가기 직전 이 시간 동안 확대 테두리가 겹친다 (초)")]
        [SerializeField, Min(0.01f)] private float _bezelSeconds = 0.05f;

        [Header("프로그램 화면")]
        [Tooltip("사진, 이름, 기본 정보, 기록 머리글 묶음. 고른 사람이 없으면 끈다")]
        [SerializeField] private GameObject _personPanel;
        [Tooltip("기록 목록과 쓰는 칸 묶음. 고른 사람이 없으면 끈다")]
        [SerializeField] private GameObject _recordPanel;
        [SerializeField] private Image _photo;
        [Tooltip("사진이 없는 사람에게 보일 어두운 얼굴")]
        [SerializeField] private Sprite _unknownPhoto;
        [Tooltip("작은 얼굴이 없는 사람에게 보일 어두운 얼굴")]
        [SerializeField] private Sprite _unknownAvatar;
        [Tooltip("사진 아래 상담 수와 기록 수")]
        [SerializeField] private Text _summary;
        [SerializeField] private Text _name;
        [SerializeField] private Text _info;
        [Tooltip("기록 머리글 옆 기록 수")]
        [SerializeField] private Text _recordCount;
        [Tooltip("아래 줄 오른쪽 사람 순번")]
        [SerializeField] private Text _personIndex;
        [Tooltip("아래 줄의 ← → 사람 고르기 안내. 기록을 쓰는 동안에는 숨긴다")]
        [SerializeField] private GameObject _viewControls;
        [Tooltip("기록을 쓰는 동안 밝기가 바뀌는 고정 요소")]
        [SerializeField] private HologramTone[] _tones = new HologramTone[0];
        [Tooltip("사람 고르는 줄의 칸. 만난 사람이 둘 이상이면 앞에서부터 켠다")]
        [SerializeField] private HologramPersonTab[] _tabs = new HologramPersonTab[0];
        [SerializeField] private Font _tabFont;
        [SerializeField] private Font _tabSelectedFont;
        [SerializeField] private Color _tabColor = new Color32(129, 129, 129, 255);
        [SerializeField] private Color _tabSelectedColor = new Color32(215, 215, 215, 255);

        [Header("기록 목록")]
        [Tooltip("목록 내용. 넘치면 위로 옮겨 맨 아래를 보인다. 안의 좌표는 프로그램 화면 좌표와 같게 둔다")]
        [SerializeField] private RectTransform _listContent;
        [Tooltip("목록 내용이 프로그램 화면 좌표와 맞도록 놓인 기본 자리")]
        [SerializeField] private Vector2 _listContentBase = new Vector2(-600f, 368f);
        [Tooltip("상담 칸. 다 쓴 칸과 진행 중인 칸에 앞에서부터 쓴다")]
        [SerializeField] private HologramRecordBlock[] _blocks = new HologramRecordBlock[0];
        [Tooltip("기록도 구슬도 없을 때의 안내 글")]
        [SerializeField] private GameObject _emptyText;
        [Tooltip("목록이 위로 옮겨졌을 때 위 끝을 가리는 그림")]
        [SerializeField] private GameObject _fadeTop;
        [SerializeField] private GameObject _scrollTrack;
        [SerializeField] private RectTransform _scrollHandle;
        [Tooltip("첫 상담 칸 머리말 잉크 위 끝 y (프로그램 화면 좌표, 아래로 +)")]
        [SerializeField] private float _listTop = 376f;
        [Tooltip("목록이 보이는 영역의 위 끝과 아래 끝 y")]
        [SerializeField] private Vector2 _listView = new Vector2(377f, 902f);
        [Tooltip("보기 상태에서 마우스 휠 한 칸에 목록이 움직이는 양")]
        [SerializeField, Min(1f)] private float _wheelStep = 50f;
        [Tooltip("머리말 잉크 위 끝에서 본문 첫 줄 잉크 위 끝까지")]
        [SerializeField] private float _titleToBody = 52f;
        [Tooltip("본문 줄 잉크 위 끝 사이 간격")]
        [SerializeField] private float _linePitch = 50f;
        [Tooltip("본문 한 줄의 잉크 높이")]
        [SerializeField] private float _lineInk = 30f;
        [Tooltip("앞 칸 마지막 줄 잉크 아래 끝에서 다음 칸 머리말 잉크 위 끝까지")]
        [SerializeField] private float _blockGap = 90f;
        [SerializeField] private Color _blockTitleColor = new Color32(165, 165, 165, 255);
        [SerializeField] private Color _blockBodyColor = new Color32(213, 213, 213, 255);
        [SerializeField] private Color _blockStatusColor = new Color32(115, 115, 115, 255);
        [Tooltip("기록을 쓰는 동안 지난 칸의 색")]
        [SerializeField] private Color _blockTitleDim = new Color32(82, 82, 82, 255);
        [SerializeField] private Color _blockBodyDim = new Color32(106, 106, 106, 255);
        [SerializeField] private Color _blockStatusDim = new Color32(58, 58, 58, 255);

        [Header("쓰는 칸")]
        [SerializeField] private RectTransform _editBox;
        [SerializeField] private Text _editTitle;
        [Tooltip("머리말 오른쪽 상태 글. 작성 중, 작성 끝, 저장 중으로 바뀐다")]
        [SerializeField] private Text _editStatus;
        [Tooltip("흐린 구슬 줄의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
        [SerializeField] private RectTransform _editMaterialRow;
        [SerializeField] private Text _editMaterial;
        [Tooltip("써지는 글의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
        [SerializeField] private RectTransform _editBodyRow;
        [SerializeField] private Text _editBody;
        [Tooltip("쓰는 자리 표시. 써진 글 끝에서 깜빡인다")]
        [SerializeField] private RectTransform _cursor;
        [Tooltip("엔터를 기다리는 동안 쓰는 자리 대신 깜빡이는 좌우가 뒤집힌 ㄴ 모양 표시의 세로획")]
        [SerializeField] private RectTransform _returnMark;
        [Tooltip("엔터 표시의 받침. 세로획 바닥에서 왼쪽으로 뻗고, 그 폭만큼 표시가 글 끝에서 오른쪽으로 비켜 선다")]
        [SerializeField] private RectTransform _returnFoot;
        [Tooltip("글 끝과 엔터 표시 받침 왼쪽 끝 사이 여백 (쓰는 자리 여백에 더한다)")]
        [SerializeField, Min(0f)] private float _returnGap = 6f;
        [SerializeField] private Text _charCount;
        [Tooltip("쓰는 칸 안쪽 여백")]
        [SerializeField] private float _editPadding = 24f;
        [Tooltip("쓰는 칸 아래 끝 y. 목록이 넘치면 이 자리에 맞춰 위로 옮긴다")]
        [SerializeField] private float _editBottom = 888f;
        [Tooltip("지난 기록이 있을 때 쓰는 칸의 가장 작은 높이")]
        [SerializeField] private float _editMinHeight = 230f;
        [Tooltip("쓰는 칸 높이 = 이 값 + 줄 간격 × (구슬 줄 + 써지는 줄)")]
        [SerializeField] private float _editBaseHeight = 112f;
        [Tooltip("마지막 글자와 쓰는 자리 표시 사이")]
        [SerializeField] private float _cursorGap = 3f;
        [Tooltip("글자 수 칸에 보이는 한도")]
        [SerializeField, Min(1)] private int _charLimit = 120;

        [Header("쓰기")]
        [Tooltip("키를 한 번 누를 때 써지는 글자 수 (띄어쓰기와 줄바꿈은 세지 않는다)")]
        [SerializeField, Min(1)] private int _charsPerPress = 2;
        // 연타로 기록이 한꺼번에 지나가지 않게 누름 사이 최소 간격 칸 추가
        [Tooltip("앞에 받은 누름에서 이 시간(초) 안에 또 누르면 받지 않는다. 연타로 기록이 한꺼번에 지나가는 것을 조금 늦춘다 (0이면 끔)")]
        [SerializeField, Min(0f)] private float _minPressSeconds = 0.08f;
        // 줄 끝과 저장 앞에서 다음 누름을 받기까지의 시간 추가
        [Tooltip("줄 끝까지 쓴 뒤 이 시간이 지나야 다음 누름이 줄을 넘기거나 저장한다")]
        [SerializeField, Min(0f)] private float _returnWaitSeconds = 0.5f;
        // 타자 소리 크기를 흔드는 폭 칸 추가
        [Tooltip("타자 소리 크기를 이 값부터 1 사이에서 매번 다르게 낸다 (1이면 늘 같은 크기)")]
        [SerializeField, Range(0f, 1f)] private float _minTypeVolume = 0.85f;
        [Tooltip("줄 끝에서 눌러 다음 줄로 넘길 때 쓰는 자리가 미끄러지는 시간 (초, 0이면 바로 옮긴다)")]
        [SerializeField, Min(0f)] private float _lineSlideSeconds = 0.1f;
        [Tooltip("다 쓴 뒤 저장 누름에서 \"저장 중\"으로 머무는 시간 (초)")]
        [SerializeField, Min(0f)] private float _saveHoldSeconds = 0.4f;
        [Tooltip("저장한 뒤 쓰기 덮개가 걷히는 시간 (초, 0이면 바로). 덮개가 깔릴 때와 사람을 바꿀 때는 바로 바뀐다")]
        [SerializeField, Min(0f)] private float _writeFadeSeconds = 0.25f;
        [Tooltip("머리 띠의 저장 점. 저장하면 한 번 밝게 켜졌다가 돌아온다")]
        [SerializeField] private Graphic _saveDot;
        [Tooltip("저장 점이 켜질 때의 색")]
        [SerializeField] private Color _saveDotLit = new Color32(236, 236, 236, 255);
        [Tooltip("저장 점이 켜졌다가 원래 밝기로 돌아오는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _saveDotSeconds = 0.6f;

        [Header("기록 안내")]
        [Tooltip("혼자 남아 기록을 다 쓰기 전에 다른 행동을 하려 하면 화면 아래에 뜨는 한 줄")]
        [SerializeField] private Text _needHint;
        [Tooltip("안내가 떠 있는 시간 (초)")]
        [SerializeField, Min(0.1f)] private float _needHintSeconds = 2.5f;

        [Header("상태")]
        private HologramVisitors _visitors;
        private HologramZoom _zoom;
        private HologramTyping _typing;
        private HologramProfileView _profileView;
        private HologramRecordBoard _board;
        private HologramProfile _selected;
        private float _savedTimeScale = 1f;
        private float _hintTimer;
        private bool _writingStarted;
        private bool _saving;
        private float _saveTimer;
        private HologramProfile _savingProfile;
        private bool _closeAfterSave;
        private float _writeBlend;
        private bool _fadeAfterSave;
        // 혼자 남은 시간의 기록을 다 써 저장하면 Esc 없이 창을 닫을지
        private bool _closeWhenRecorded;
        // 다 써도 창을 닫지 않고 그대로 둔 채 기록이 끝났다고 알리는지
        private bool _stayWhenRecorded;
        // 기록이 끝났다고 알린 뒤 화면을 그대로 두고 입력을 받지 않는 중인지
        private bool _finishedOnScreen;
        private float _saveDotTimer;
        private HologramProfile _calling;

        /// <summary>모니터가 확대돼 있거나 다가가고 돌아오는 중인지. 이 동안 게임이 멈추고 카메라는 모니터가 맡는다</summary>
        public static bool IsOpen => ModalInput.IsOpen(Modal.Hologram);

        /// <summary>left의 첫 번째 상담 기록을 작성한 뒤 호출 절차를 진행하는지 반환한다.</summary>
        public bool HasFollowUp(Client left) =>
            _desktop.RecordOnly && _firstConsultation != null && _firstConsultation.Accepts(ProfileOf(left));

        /// <summary>첫 상담 저장 후 입력을 풀고 작성자 정보부터 담당자 호출까지 연결한다.</summary>
        public void ShowAuthor()
        {
            _finishedOnScreen = false;
            _firstConsultation.ShowAuthor();
        }

        /// <summary>혼자 남은 시간에 지금 고른 사람의 기록을 쓸 수 있는지</summary>
        private bool Writable => _visitors.CanWrite(_selected);

        /// <summary>Esc로 모니터를 떠날 수 없는지. 상담 기록 창을 잠근 모니터에서 혼자 남아 기록을 다 쓰기 전이다</summary>
        private bool EscLocked => (_desktop.RecordLocked && _visitors.WaitingForRecord)
            || (_firstConsultation != null && (_firstConsultation.Active || (_stayWhenRecorded && Writable)));

        /// <summary>지금 쓰는 칸을 보이는지. 혼자 남아 모니터를 열어 쓰기 시작했고 아직 다 쓰지 않았을 때다</summary>
        private bool WritingNow => Writable && _writingStarted && !HologramRecordText.Complete(_selected);

        void Awake()
        {
            foreach (HologramGuest guest in _guests)
            {
                if (_dalton == null || guest.Guest == null || !guest.Guest.TryGetComponent<DaltonPortrait>(out _)) continue;
                int index = Array.IndexOf(_managers, guest.Profile);
                if (index >= 0) _managers[index] = _dalton;
                guest.Profile = _dalton;
            }
            // 상담 기록만 쓰는 모니터는 관리자를 넘겨 보지 않는다.
            _visitors = new HologramVisitors(_guests, _desktop.RecordOnly ? new HologramProfile[0] : _managers, _flow);
            // 확대에 검은 막과 암전 시간표 값을 넘김
            _zoom = new HologramZoom(_flow, _roomScreen, _zoomGroup, _blackGroup, _flatVolume, _dimSeconds, _blackSeconds, _brightenSeconds,
                _progressBeforeBlack, _progressAfterBlack, _zoomScreenFill, _bezelSeconds);
            // 누름 사이 최소 간격을 함께 넘기도록 추가
            _typing = new HologramTyping(_charsPerPress, _minPressSeconds, _returnWaitSeconds, _minTypeVolume);
            _profileView = new HologramProfileView(new HologramProfileLayout
            {
                PersonPanel = _personPanel,
                RecordPanel = _recordPanel,
                Photo = _photo,
                UnknownPhoto = _unknownPhoto,
                UnknownAvatar = _unknownAvatar,
                Summary = _summary,
                Name = _name,
                Info = _info,
                RecordCount = _recordCount,
                PersonIndex = _personIndex,
                ViewControls = _viewControls,
                Tones = _tones,
                Tabs = _tabs,
                TabFont = _tabFont,
                TabSelectedFont = _tabSelectedFont,
                TabColor = _tabColor,
                TabSelectedColor = _tabSelectedColor,
                ZoomScreen = _zoomScreen,
                ScreenCamera = _screenCamera,
            });
            _board = new HologramRecordBoard(new HologramRecordLayout
            {
                ListContent = _listContent,
                ListContentBase = _listContentBase,
                Blocks = _blocks,
                EmptyText = _emptyText,
                FadeTop = _fadeTop,
                ScrollTrack = _scrollTrack,
                ScrollHandle = _scrollHandle,
                ListTop = _listTop,
                ListView = _listView,
                WheelStep = _wheelStep,
                TitleToBody = _titleToBody,
                LinePitch = _linePitch,
                LineInk = _lineInk,
                BlockGap = _blockGap,
                BlockTitleColor = _blockTitleColor,
                BlockBodyColor = _blockBodyColor,
                BlockStatusColor = _blockStatusColor,
                BlockTitleDim = _blockTitleDim,
                BlockBodyDim = _blockBodyDim,
                BlockStatusDim = _blockStatusDim,
                EditBox = _editBox,
                EditTitle = _editTitle,
                EditStatus = _editStatus,
                EditMaterialRow = _editMaterialRow,
                EditMaterial = _editMaterial,
                EditBodyRow = _editBodyRow,
                EditBody = _editBody,
                Cursor = _cursor,
                ReturnMark = _returnMark,
                ReturnFoot = _returnFoot,
                ReturnGap = _returnGap,
                CharCount = _charCount,
                EditPadding = _editPadding,
                EditBottom = _editBottom,
                EditMinHeight = _editMinHeight,
                EditBaseHeight = _editBaseHeight,
                CursorGap = _cursorGap,
                CharLimit = _charLimit,
                LineSlideSeconds = _lineSlideSeconds,
            });
            _needHint.enabled = false;
        }

        void OnDestroy()
        {
            // 확대한 채로 씬이 바뀌면 멈춘 시간을 되돌린다.
            if (IsOpen)
            {
                ModalInput.Clear(Modal.Hologram);
                Time.timeScale = _savedTimeScale;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _visitors.Track();
            bool shown = _flow.HologramShown;
            if (_screenCamera.enabled != shown) _screenCamera.enabled = shown;
            if (!shown && IsOpen) EndZoom();
            if (!IsOpen) _selected = _visitors.DefaultSelection();
            _overlayGroup.alpha = shown ? 1f - _flow.Fade : 0f;

            // 수리 대사를 따라 전원을 켜고, 기록을 기다리면 반드시 켜 둠
            _power.Follow(_flow.Director, _visitors.WaitingForRecord, shown);

            bool clickedMonitor = false;
            if (shown && !IsOpen && _firstConsultation != null && Flags.IsOn("fac_lookup")
                && !ModalInput.Blocks(Modal.DialogueLog | Modal.Situation))
            {
                Flags.Set("fac_lookup", false);
                _firstConsultation.BeginLookup();
                BeginZoom();
            }
            if (shown && !IsOpen && _power.IsOn) clickedMonitor = ReadMonitorClick();
            if (clickedMonitor) TryOpen();
            UpdateNeedHint(dt, clickedMonitor);
            if (IsOpen) UpdateSave(dt);
            if (IsOpen) UpdateZoom(dt);
            UpdateWriteBlend(dt);
            if (IsOpen) UpdateCloseAfterSave();
            UpdateCall();
            if (shown) DrawProgram(dt);
            if (shown) _desktop.Draw(IsOpen && _zoom.IsFullyOpen, EscLocked);
        }

        /// <summary>
        /// 상대가 나가 혼자 남은 시간을 시작한다. 그 사람의 기록을 써야 할 사람으로 두고, 다 쓰면 done을 부른다.
        /// closeWhenRecorded면 기록을 다 써 저장했을 때 Esc를 기다리지 않고 창을 닫아 바로 done이 불리게 한다.
        /// stayWhenRecorded면 그때 창을 닫지 않고 확대 화면을 그대로 둔 채 done을 부르고, 그 뒤 입력을 받지 않는다. 화면은 CloseNow로 닫는다.
        /// leftGuest, done, closeWhenRecorded, stayWhenRecorded를 사용하며, 쓰기 시작 여부, 안내 시간, _closeWhenRecorded, _stayWhenRecorded를 바꾼다. 기록 정보가 없거나 이미 다 쓴 사람이면 바로 done을 부른다.
        /// </summary>
        public void BeginAloneTime(Client leftGuest, Action done, bool closeWhenRecorded = false, bool stayWhenRecorded = false)
        {
            bool first = HasFollowUp(leftGuest);
            if (!_visitors.BeginAlone(leftGuest, done, this)) return;
            if (first) _firstConsultation.Begin();
            _closeWhenRecorded = closeWhenRecorded;
            _stayWhenRecorded = stayWhenRecorded;
            _writingStarted = false;
            _hintTimer = 0f;
        }

        /// <summary>
        /// 손님에 짝지은 기록 정보를 찾는다.
        /// guest와 손님·기록 정보 짝을 사용하며, 찾은 정보(없으면 null)를 반환한다.
        /// </summary>
        public HologramProfile ProfileOf(Client guest) => _visitors.ProfileOf(guest);

        /// <summary>퇴장한 손님이 달튼이면 그의 이름을 공개하고 일반 상담의 후속 호출 없이 기록 대기를 시작해 true를 반환한다.</summary>
        internal bool TryBeginDaltonRecord(Client guest)
        {
            if (_dalton == null || ProfileOf(guest) != _dalton) return false;
            HologramRecords.KnowName(_dalton);
            if (HologramRecords.Consulted(_dalton) == 0)
            {
                _flow.Conversation.Ask(Strings.Lines("notes.dalton.prompt"),
                    Strings.Get("notes.dalton.keep"), Strings.Get("notes.dalton.report"), choice =>
                    {
                        BeginAloneTime(guest, null);
                        HologramRecords.ChooseNote(_dalton, choice == 0 ? "holo.record.dalton.keep" : "holo.record.dalton.report");
                    });
            }
            return true;
        }

        /// <summary>
        /// 이번 프레임에 모니터 그림을 눌렀는지 확인한다.
        /// 마우스, 흐름의 카메라, _monitorBody의 영역을 사용하며, 눌렀으면 true를 반환한다.
        /// 원근 카메라에서도 맞도록 눌린 자리의 카메라 광선이 모니터 그림 면과 만나는 점으로 판정한다.
        /// </summary>
        private bool ReadMonitorClick()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            // 창 전체가 아니라 게임을 그리는 16:9 칸 기준으로 눌린 자리를 잰다.
            Vector2 f = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            // 필드 따라가기로 밀린 카메라로 판정하거나 확대 끝을 재지 않게 책상 자리로 되돌림
            if (_flow.HologramCanOpen) _flow.SnapDeskCamera();
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(f.x, f.y, 0f));
            Transform body = _monitorBody.transform;
            Plane plane = new Plane(body.forward, body.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 p = ray.GetPoint(distance);
            Bounds b = _monitorBody.bounds;
            return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
        }

        /// <summary>
        /// 모니터를 확대할 수 있으면 연다. 보일 사람이 있고, 책상 화면에서 열 수 있는 때이고, 대화 칸과 다른 창이 떠 있지 않아야 한다.
        /// _selected, 흐름 상태, 다른 창의 입력 막기를 사용하며, 창 열림 상태(ModalInput), 시간 흐름, 확대, 쓰기 상태를 바꾼다.
        /// </summary>
        private void TryOpen()
        {
            // 여는 동안 시간이 멈춰 페이드가 굳으므로 화면이 다 밝아진 뒤에만 열게 함
            if (IsOpen || _selected == null || !_flow.HologramCanOpen || _flow.Fade > 0f || _flow.DialogueBoxShown) return;
            if (ModalInput.Blocks(Modal.DialogueLog | Modal.Situation)) return;
            BeginZoom();
        }

        /// <summary>
        /// 현재 모니터와 시간 배율을 사용해 확대를 시작하고 조작을 컴퓨터로 넘긴다.
        /// 대화 중 개인 조회와 일반 모니터 열기가 같은 종료 절차를 사용한다.
        /// </summary>
        private void BeginZoom()
        {
            ModalInput.Open(Modal.Hologram);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _board.ResetScroll();
            _hintTimer = 0f;
            // 혼자 남아 프로그램 창이 열린 모니터를 보면 이번 상담 기록 쓰기가 시작된다.
            if (Writable && _desktop.ProgramOpen) _writingStarted = true;
            _zoom.Begin();
            // 모니터로 다가가며 여는 소리를 낸다.
            GameSound.Play(SoundCue.MonitorOpen);
            // 쓰기로 치는 Enter나 Space가 다른 UI 버튼을 누르지 않게 고른 버튼을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 확대를 한 프레임 진행하고, 확대가 끝난 동안에는 입력을 읽는다.
        /// dt와 확대 상태를 사용하며, 카메라, 확대 단계, 기록 상태를 바꾼다.
        /// </summary>
        private void UpdateZoom(float dt)
        {
            if (_zoom.IsFullyOpen) ReadOpenInput();
            else if (_zoom.Tick(dt)) EndZoom();
        }

        /// <summary>
        /// 확대를 끝내고 방 화면으로 돌린다. 혼자 남은 시간의 기록을 다 썼으면 기록이 끝났다고 알린다.
        /// _savedTimeScale을 사용하며, 카메라, 창 열림 상태(ModalInput), 시간 흐름, 쓰기 상태를 바꾼다.
        /// </summary>
        private void EndZoom()
        {
            if (!IsOpen) return;
            // 저장 중에 확대가 끝나면 닫힘 예약 없이 저장부터 마친다.
            _closeAfterSave = false;
            if (_saving) FinishSave();
            _zoom.Restore();
            ModalInput.Close(Modal.Hologram);
            Time.timeScale = _savedTimeScale;
            if (_firstConsultation != null && _firstConsultation.ConsumeArrival()) _flow.AnnounceVisitor();
            if (_visitors.TryFinishRecord())
            {
                _writingStarted = false;
                _closeWhenRecorded = false;
                _stayWhenRecorded = false;
            }
        }

        /// <summary>
        /// 기록이 끝난 뒤 그대로 둔 확대 화면을 닫는 확대 없이 바로 닫고 방 화면으로 돌린다. 열려 있지 않으면 아무것도 하지 않는다.
        /// 입력값은 없으며, 카메라, 창 열림 상태, 시간 흐름, _finishedOnScreen을 바꾼다.
        /// </summary>
        public void CloseNow()
        {
            if (!IsOpen) return;
            _finishedOnScreen = false;
            EndZoom();
        }

        /// <summary>
        /// 혼자 남아 기록을 다 쓰기 전에 모니터 말고 다른 행동을 하려 하면 기록 안내 한 줄을 잠깐 띄운다. 기다리기만 해서는 띄우지 않는다.
        /// dt, clickedMonitor, 키와 마우스 입력, _needHintSeconds를 사용하며, _hintTimer와 _needHint를 바꾼다.
        /// </summary>
        private void UpdateNeedHint(float dt, bool clickedMonitor)
        {
            bool waiting = _visitors.WaitingForRecord && !IsOpen;
            if (!waiting)
            {
                _hintTimer = 0f;
                if (_needHint.enabled) _needHint.enabled = false;
                return;
            }
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool keyAction = kb != null && kb.anyKey.wasPressedThisFrame;
            // 검은 띠 클릭으로는 안내를 띄우지 않도록 16:9 칸 안인지 확인 추가
            bool clickAction = mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) && !clickedMonitor
                               && CameraAspectFit.InFrame(mouse.position.ReadValue());
            if (keyAction || clickAction) _hintTimer = _needHintSeconds;
            else _hintTimer = Mathf.Max(0f, _hintTimer - dt);
            _needHint.text = Strings.Get("holo.need_record");
            bool on = _hintTimer > 0f;
            if (_needHint.enabled != on) _needHint.enabled = on;
        }

        /// <summary>
        /// 확대가 끝난 화면의 입력을 읽는다. Esc는 돌아오기이고, 클릭은 바탕 화면과 창 틀이 먼저 받는다. 상담 기록 창을 잠근 모니터는 혼자 남아 기록을 다 쓰기 전에는 Esc를 받지 않는다.
        /// 프로그램 창이 열려 있으면 ← →와 사람 칸 클릭은 사람 고르기, 마우스 휠은 기록 목록 올려 보기이고, 쓸 수 있으면 쓰기 입력을 읽는다.
        /// 입력을 사용하며, 확대 단계, 창 열림, 고른 사람, 목록을 올려 본 양, 쓴 글자 수를 바꾼다. 다 써도 플레이어가 닫을 때까지 확대를 그대로 둔다.
        /// </summary>
        private void ReadOpenInput()
        {
            // 기록이 끝나 화면을 그대로 둔 동안에는 닫기와 쓰기를 받지 않는다.
            if (_finishedOnScreen) return;
            if (_firstConsultation != null && _firstConsultation.Active && (_firstConsultation.LookingUp || _desktop.ProgramOpen))
            {
                if (_firstConsultation.Read()) _zoom.BeginClose();
                return;
            }
            Keyboard kb = Keyboard.current;
            // 닫기는 Esc로만 한다. 잠근 모니터는 써야 할 기록이 남은 동안 떠날 수 없다.
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !EscLocked)
            {
                // 다 쓰고 저장하기 전이면 저장을 거친 뒤 닫는다.
                if (_saving || (WritingNow && HologramRecordText.TypedAll(_selected)))
                {
                    // 머무는 시간이 0이면 BeginSave 안에서 바로 저장을 마치므로 닫기 예약을 먼저 둔다.
                    _closeAfterSave = true;
                    if (!_saving)
                    {
                        // 마지막 타자 소리가 저장 소리와 겹치지 않게 끊음
                        GameSound.Cut(SoundCue.RecordType);
                        GameSound.Cut(SoundCue.RecordReturn);
                        GameSound.Play(SoundCue.RecordSave);
                        BeginSave();
                    }
                    return;
                }
                // 저장 뒤 닫기를 기다리는 중에 다시 누른 Esc는 바로 닫고 예약을 지운다.
                _closeAfterSave = false;
                _zoom.BeginClose();
                return;
            }
            // 저장 중에는 창을 닫지 못하게 한다.
            DesktopClick click = _desktop.ReadClick(!_saving && !(_stayWhenRecorded && _writingStarted));
            // 혼자 남아 프로그램 창을 열면 이번 상담 기록 쓰기가 시작된다.
            if (click == DesktopClick.Opened && _desktop.ProgramOpen && Writable) _writingStarted = true;
            if (!_desktop.ProgramOpen || click == DesktopClick.Opened) return;
            int step = 0;
            if (kb != null && kb.leftArrowKey.wasPressedThisFrame) step = -1;
            if (kb != null && kb.rightArrowKey.wasPressedThisFrame) step = 1;
            if (step != 0) StepSelection(step);
            Mouse mouse = Mouse.current;
            bool overCall = CallButtonShown() && _desktop.IsUnderMouse(_callButton.Root, mouse);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                int tab = _profileView.TabUnderMouse(mouse);
                if (tab >= 0) SelectMet(tab);
                if (overCall && _callButton.Press(_selected)) _calling = _selected;
            }
            if (mouse != null) _board.Scroll(mouse.scroll.ReadValue().y);

            // 저장 중에는 누름을 받지 않고, 끝 글자 뒤의 누름은 저장을 시작한다.
            if (Writable && !_saving && !HologramRecordText.Complete(_selected)
                && _typing.Read(_selected) == RecordPress.Save)
                BeginSave();
        }

        /// <summary>
        /// 넘겨 보는 사람 목록에서 다음이나 앞 사람으로 고른 사람을 옮긴다.
        /// step(-1 앞, 1 뒤)과 _visitors.Roster를 사용하며, _selected를 바꾼다.
        /// </summary>
        private void StepSelection(int step)
        {
            IReadOnlyList<HologramProfile> roster = _visitors.Roster();
            if (roster.Count == 0) return;
            int index = 0;
            for (int i = 0; i < roster.Count; i++)
                if (roster[i] == _selected) index = i;
            index = (index + step + roster.Count) % roster.Count;
            _selected = roster[index];
        }

        /// <summary>
        /// 사람 칸을 눌러 그 사람을 고른다.
        /// index(칸 순서)와 _visitors.Roster를 사용하며, _selected를 바꾼다.
        /// </summary>
        private void SelectMet(int index)
        {
            IReadOnlyList<HologramProfile> roster = _visitors.Roster();
            if (!IsOpen || index >= roster.Count) return;
            _selected = roster[index];
        }

        /// <summary>
        /// 프로그램 화면을 고른 사람에 맞게 그린다. 방 안 작은 화면과 확대 화면은 같은 그림이다.
        /// _selected, 쓰기 상태, dt(지난 프레임부터 흐른 시간)를 사용하며, 프로그램 화면의 글, 그림, 켜짐, 자리를 바꾼다.
        /// </summary>
        private void DrawProgram(float dt)
        {
            HologramProfile p = _selected;
            bool writing = p != null && WritingNow;
            IReadOnlyList<HologramProfile> roster = _visitors.Roster();
            _profileView.DrawFrame(p, writing, roster);
            bool callShown = CallButtonShown();
            _callButton.Draw(p, callShown, callShown && IsOpen && _zoom.IsFullyOpen && _desktop.IsUnderMouse(_callButton.Root, Mouse.current));
            if (p == null) return;
            int done = HologramRecordText.DoneSlots(p);
            int consults = HologramRecords.Consulted(p) + (_visitors.InRoom(p) ? 1 : 0);
            _profileView.DrawPerson(p, _writeBlend, done, consults, roster);
            // 저장하면 저장 점을 밝게 켰다가 원래 밝기로 돌린다.
            if (_saveDotTimer > 0f) _saveDot.color = Color.Lerp(_saveDot.color, _saveDotLit, _saveDotTimer / _saveDotSeconds);
            // 줄 끝과 끝 글자 뒤에서 엔터를 기다리는 동안은 쓰는 자리 대신 엔터 표시를 보인다. 저장 중에는 보이지 않는다.
            // 누름을 받을 수 있게 된 뒤에 줄 넘김 표시를 보임
            bool awaitingReturn = writing && !_saving && HologramRecordText.WaitingForReturn(p) && _typing.ReturnReady;
            _board.Draw(p, done, writing, IsOpen, Strings.Get(EditStatusKey()), awaitingReturn, _saving, dt);
        }

        /// <summary>
        /// 상담 호출 버튼을 보일지 정한다. 관리자 목록에 있는 사람을 볼 때, 기록을 쓰지 않는 동안 보인다. 상담 기록만 쓰는 모니터에서는 보이지 않는다.
        /// _selected, _managers, 쓰기 상태, 바탕 화면의 상담 기록만 쓰기를 사용하며, 보이면 true를 반환한다.
        /// </summary>
        private bool CallButtonShown()
        {
            return !_desktop.RecordOnly && _selected != null && _selected != _dalton && Array.IndexOf(_managers, _selected) >= 0 && !WritingNow
                   && !_visitors.WaitingForRecord && _flow.CanLeaveByCall;
        }

        /// <summary>
        /// 호출 중이 끝난 관리자에게 상담 씬이 있으면 그 씬으로 넘어간다. 모니터가 열려 있으면 먼저 닫고, 닫힌 뒤 화면을 어둡게 하며 씬을 부른다.
        /// _calling, 호출 버튼의 씬 연결, 확대 상태, 흐름 상태를 사용하며, 확대 단계와 _calling을 바꾸고 흐름에 씬 전환을 시작시킨다.
        /// </summary>
        private void UpdateCall()
        {
            if (_calling == null || !_callButton.CallingDone(_calling)) return;
            string scene = _callButton.SceneOf(_calling);
            if (scene == null || !_flow.CanLeaveByCall)
            {
                _calling = null;
                return;
            }
            // 모니터가 열린 동안은 시간이 멈춰 화면 전환이 진행되지 않으므로 먼저 닫는다.
            if (IsOpen)
            {
                if (_zoom.IsFullyOpen) _zoom.BeginClose();
                return;
            }
            _calling = null;
            _flow.BeginCallScene(scene);
        }

        /// <summary>
        /// 쓰는 칸 상태 글의 key를 고른다. 저장 중이면 저장 중, 끝 글자까지 썼으면 작성 끝, 아니면 작성 중이다.
        /// _saving과 _selected의 쓴 글자 수를 사용하며, 글 key를 반환한다.
        /// </summary>
        private string EditStatusKey()
        {
            if (_saving) return "holo.saving";
            if (_stayWhenRecorded && _firstConsultation != null && _writingStarted)
                return HologramRecordText.TypedAll(_selected) ? "notes.save" : "notes.type";
            return HologramRecordText.TypedAll(_selected) ? "holo.typed_done" : "holo.writing";
        }

        /// <summary>
        /// 저장 누름을 받아 "저장 중" 머무름을 시작한다. 머무는 시간이 0이면 바로 저장한다.
        /// _selected와 _saveHoldSeconds를 사용하며, 저장 상태와 저장할 사람을 바꾼다.
        /// </summary>
        private void BeginSave()
        {
            _saving = true;
            _savingProfile = _selected;
            _saveTimer = _saveHoldSeconds;
            if (_saveTimer <= 0f) FinishSave();
        }

        /// <summary>
        /// 저장 머무름을 한 프레임 진행하고, 다 머물렀으면 저장을 마친다.
        /// dt와 _saveTimer를 사용하며, 저장 상태를 바꾼다.
        /// </summary>
        private void UpdateSave(float dt)
        {
            if (!_saving) return;
            _saveTimer -= dt;
            if (_saveTimer <= 0f) FinishSave();
        }

        /// <summary>
        /// 저장을 마친다. 쓴 글을 저장한 것으로 적어 쓰는 칸이 저장된 칸으로 바뀌게 하고, 저장 점을 켜고 덮개 걷힘을 시작한다. 다 쓰면 닫기로 한 혼자 남은 시간의 기록을 다 썼으면 닫기를 예약한다.
        /// _savingProfile, _saveDotSeconds, _closeWhenRecorded를 사용하며, 저장한 글자 수, 저장 상태, 저장 점 시간, 덮개 걷힘 상태, 닫기 예약을 바꾼다.
        /// </summary>
        private void FinishSave()
        {
            _saving = false;
            HologramRecords.Save(_savingProfile);
            // 혼자 남은 시간의 기록을 다 썼으면 저장 연출 뒤 창을 닫아 기록이 끝났다고 알리게 한다.
            if ((_closeWhenRecorded || _stayWhenRecorded) && _visitors.CanWrite(_savingProfile) && HologramRecordText.Complete(_savingProfile)) _closeAfterSave = true;
            _savingProfile = null;
            _saveDotTimer = _saveDotSeconds;
            _fadeAfterSave = true;
        }

        /// <summary>
        /// Esc로 저장 뒤 닫기를 예약했으면, 저장 머무름과 덮개 걷힘이 다 끝난 뒤에 닫기 시작한다.
        /// 다 써도 그대로 두기로 했으면 닫지 않고 기록이 끝났다고 알린 뒤 입력을 막는다.
        /// _closeAfterSave, _saving, _fadeAfterSave, _stayWhenRecorded를 사용하며, 닫기 예약, 확대 단계, 쓰기 상태, _finishedOnScreen을 바꾼다.
        /// </summary>
        private void UpdateCloseAfterSave()
        {
            // 저장 연출이 닫히는 확대와 겹치지 않도록 덮개가 다 걷힐 때까지 기다린다.
            if (!_closeAfterSave || _saving || _fadeAfterSave) return;
            _closeAfterSave = false;
            if (_stayWhenRecorded && _visitors.CanWrite(_selected) && HologramRecordText.Complete(_selected))
            {
                _finishedOnScreen = true;
                _stayWhenRecorded = false;
                _writingStarted = false;
                _visitors.TryFinishRecord();
                return;
            }
            _zoom.BeginClose();
        }

        /// <summary>
        /// 쓰기 덮개와 쓰는 동안 색의 섞음 정도를 쓰는 중이면 1, 아니면 0으로 맞추고 저장 점 시간을 줄인다. 저장한 직후에만 정한 시간 동안 서서히 0으로 간다.
        /// dt, 쓰기 상태, _writeFadeSeconds, _fadeAfterSave를 사용하며, _writeBlend, _fadeAfterSave, _saveDotTimer를 바꾼다.
        /// </summary>
        private void UpdateWriteBlend(float dt)
        {
            float target = _selected != null && WritingNow ? 1f : 0f;
            if (target > 0f || !_fadeAfterSave || _writeFadeSeconds <= 0f) _fadeAfterSave = false;
            _writeBlend = _fadeAfterSave ? Mathf.MoveTowards(_writeBlend, target, dt / _writeFadeSeconds) : target;
            if (_writeBlend <= 0f) _fadeAfterSave = false;
            _saveDotTimer = Mathf.Max(0f, _saveDotTimer - dt);
        }
    }
}
