using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 벽의 증거 투입구. 눈이 든 상자와 새 신문이 이리로 떨어진다. 떨어질 때 투입구가 덜컹거리고, 상자는 꺼낼 때까지 깜빡인다.
    /// 누르면 상자를 먼저 꺼내 열고, 상자가 없으면 신문을 꺼내 펼친다. 언제 떨어질지는 부르는 쪽이 정한다.
    /// </summary>
    public class EvidenceSlot : FieldInteractable
    {
        [Header("연결")]
        [Tooltip("책상 위의 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("상자를 열어 보는 화면")]
        [SerializeField] private ParcelWindow _parcelWindow;
        [Tooltip("신문이 크게 펼쳐지는 창")]
        [SerializeField] private NewspaperWindow _newspaper;
        [Tooltip("다음 날로 넘어가는 장면. 재생하는 동안에는 꺼낼 수 없다")]
        [SerializeField] private FoundCutscene _nextDay;

        [Header("그림")]
        [Tooltip("덜컹거릴 투입구 그림")]
        [SerializeField] private Transform _slot;
        [Tooltip("받침에 놓인 상자 그림. 놓인 자리가 다 떨어진 자리다")]
        [SerializeField] private SpriteRenderer _parcel;
        [Tooltip("받침에 놓인 접힌 신문 그림. 놓인 자리가 다 떨어진 자리다")]
        [SerializeField] private SpriteRenderer _paper;

        [Header("상자 깜빡임")]
        [Tooltip("평소의 상자")]
        [SerializeField] private Sprite _idleLook;
        [Tooltip("깜빡일 때 번갈아 보이는 상자")]
        [SerializeField] private Sprite _blinkLook;
        [Tooltip("한 번 깜빡이는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _blinkSeconds = 1f;

        [Header("떨어지는 모습")]
        [Tooltip("떨어지기 전에 투입구가 덜컹거리는 시간(초)")]
        [SerializeField, Min(0f)] private float _rattleSeconds = 0.4f;
        [Tooltip("덜컹거릴 때 좌우로 움직이는 거리")]
        [SerializeField, Min(0f)] private float _rattleShift = 0.0625f;
        [Tooltip("1초에 덜컹거리는 횟수")]
        [SerializeField, Min(1f)] private float _rattleRate = 12f;
        [Tooltip("떨어지기 시작하는 높이. 놓인 자리에서 잰다")]
        [SerializeField, Min(0f)] private float _fallHeight = 0.9f;
        [Tooltip("떨어지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fallSeconds = 0.22f;
        [Tooltip("받침에 닿고 튀어 오르는 높이")]
        [SerializeField, Min(0f)] private float _bounceHeight = 0.125f;
        [Tooltip("튀어 올랐다 내려앉는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _bounceSeconds = 0.14f;

        [Header("소리")]
        [Tooltip("투입구가 덜컹거릴 때")]
        [SerializeField] private SoundCue _rattleSound = SoundCue.MetalTap;
        [Tooltip("받침에 떨어졌을 때")]
        [SerializeField] private SoundCue _dropSound = SoundCue.OrbSeat;
        [Tooltip("꺼낼 때")]
        [SerializeField] private SoundCue _takeSound = SoundCue.PanelOpen;

        private bool _falling;
        private float _time;

        private static bool HasParcel => ParcelProgress.Eye == ParcelProgress.EyeStage.InSlot;
        private static bool HasPaper => ParcelProgress.Paper == ParcelProgress.PaperStage.InSlot;

        public override string Verb => Strings.Get("verb.take");
        public override bool Available => !_falling && (HasParcel || HasPaper) && _reader.IsAtDesk && !_nextDay.IsPlaying;
        /// <summary>신문은 읽지 않아도 되는 물건이라, 신문만 남았으면 직접 가리켰을 때만 고른다</summary>
        public override bool PointOnly => !HasParcel;

        void Start()
        {
            _parcel.enabled = HasParcel;
            _paper.enabled = HasPaper;
        }

        void Update()
        {
            if (!HasParcel || _falling) return;
            _time += Time.deltaTime;
            _parcel.sprite = Mathf.Repeat(_time / _blinkSeconds, 1f) < 0.5f ? _idleLook : _blinkLook;
        }

        /// <summary>
        /// 눈이 든 상자를 받침에 떨어뜨린다.
        /// 입력값은 없으며, 상자가 왔다는 기억과 상자 그림을 바꾸고 떨어지는 모습을 시작한다.
        /// </summary>
        public void DropParcel()
        {
            ParcelProgress.Eye = ParcelProgress.EyeStage.InSlot;
            _time = 0f;
            _parcel.sprite = _idleLook;
            StartCoroutine(Fall(_parcel));
        }

        /// <summary>
        /// 새 신문을 받침에 놓아 둔다. 화면이 가려진 동안 불러 떨어지는 모습은 보이지 않는다. 이미 왔으면 그대로 둔다.
        /// 신문을 받았다는 기억을 사용하며, 그 기억과 신문 그림을 바꾼다.
        /// </summary>
        public void PlacePaper()
        {
            if (ParcelProgress.Paper != ParcelProgress.PaperStage.None) return;
            ParcelProgress.Paper = ParcelProgress.PaperStage.InSlot;
            _paper.enabled = true;
        }

        /// <summary>
        /// 상자가 있으면 꺼내 열고, 없으면 신문을 꺼내 펼친다.
        /// flow는 쓰지 않으며, 받은 눈과 신문의 기억, 그림, 여는 창의 상태를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            GameSound.Play(_takeSound);
            if (HasParcel)
            {
                ParcelProgress.Eye = ParcelProgress.EyeStage.OnDesk;
                _parcel.enabled = false;
                _parcelWindow.Open();
                return;
            }
            ParcelProgress.Paper = ParcelProgress.PaperStage.Taken;
            _paper.enabled = false;
            _newspaper.Open();
        }

        /// <summary>
        /// 투입구를 덜컹거리게 한 뒤 물건이 위에서 떨어져 한 번 튀고 놓이게 한다. 놓이는 자리는 씬에 놓인 자리다.
        /// item(떨어질 그림)과 시간, 높이 설정들을 사용하며, 투입구와 물건의 자리, _falling을 바꾸고 소리를 낸다.
        /// </summary>
        private IEnumerator Fall(SpriteRenderer item)
        {
            _falling = true;
            GameSound.Play(_rattleSound);
            Vector3 slotAt = _slot.localPosition;
            for (float t = 0f; t < _rattleSeconds; t += Time.deltaTime)
            {
                _slot.localPosition = slotAt + (Mathf.Repeat(t * _rattleRate, 1f) < 0.5f ? Vector3.right : Vector3.left) * _rattleShift;
                yield return null;
            }
            _slot.localPosition = slotAt;

            Vector3 rest = item.transform.localPosition;
            item.transform.localPosition = rest + Vector3.up * _fallHeight;
            item.enabled = true;
            for (float t = 0f; t < _fallSeconds; t += Time.deltaTime)
            {
                float part = t / _fallSeconds;
                item.transform.localPosition = rest + Vector3.up * (_fallHeight * (1f - part * part));
                yield return null;
            }
            GameSound.Play(_dropSound);
            for (float t = 0f; t < _bounceSeconds; t += Time.deltaTime)
            {
                item.transform.localPosition = rest + Vector3.up * (_bounceHeight * Mathf.Sin(t / _bounceSeconds * Mathf.PI));
                yield return null;
            }
            item.transform.localPosition = rest;
            _falling = false;
        }
    }
}
