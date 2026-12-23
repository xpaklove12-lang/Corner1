using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 책상 위의 터미널. 나디아의 메시지가 올 때가 되면 판독기에서 물러나게 하고 화면을 깜빡여 알린다. 누르면 대화 창을 열고, 다 읽고 닫으면 판독기를 다시 쓰게 한다. 첫 대화와 새 눈의 대화는 창을 닫으면 투입구로 눈이 든 상자를 떨어뜨린다.
    /// 눈에서 죽기 전 기억을 보고 책상으로 돌아오면 두 기계를 이은 전선으로 신호가 흘러온 뒤 화면이 깜빡이고, 누르면 지도가 열린다. 이름부터 찾는 눈을 들여다보고 책상으로 돌아오면 그 눈에서 읽은 단서도 같은 길로 와서, 누르면 명단이 열린다. 터미널을 보는 동안 온 대화는 그 자리에서 이어진다.
    /// 터미널에서 이름을 보내면 창을 닫고 전선의 빛을 거꾸로 흘린 뒤 판독기로 다가가 판정을 보인다. 틀렸으면 이름을 보냈던 쪽으로 돌아온다.
    /// 첫 대화는 게임을 시작할 때, 시신의 보고는 정한 사건의 장소를 맞혀 시신을 찾은 장면이 끝난 뒤에, 주인을 찾은 대화는 그 눈의 주인까지 맞힌 뒤에 온다. 주인을 찾은 대화를 닫으면 다음 날로 넘어가는 장면이 나오고, 새 신문이 투입구에 와 있으며, 새 눈의 대화가 이어서 온다. 장소를 정해 둔 횟수만큼 틀리면 협력이 끝나는 대화가 오고, 접속이 끊긴 뒤 게임오버로 넘어간다. 올 메시지가 없으면 지난 대화를 다시 읽을 수 있다.
    /// </summary>
    public class TerminalConsole : FieldInteractable
    {
        /// <summary>메시지를 받는 순서</summary>
        private enum Step { Waiting, SteppingBack, Signalling, Ringing, Talking, NextDay, Sending, Approaching, Judging, Returning }

        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("책상 위의 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("대화가 나오는 창")]
        [SerializeField] private TerminalScreen _screen;

        [Tooltip("판독기와 터미널을 이은 전선의 빛. 단서가 오거나 이름을 보낼 때 흐른다")]
        [SerializeField] private WireSignal _wire;
        [Tooltip("터미널의 명단 쪽. 눈에서 읽은 단서가 새로 왔는지 알려 준다")]
        [SerializeField] private RosterPage _roster;
        [Tooltip("판독기로 보낼 이름 칸")]
        [SerializeField] private TerminalNameBar _nameBar;
        [Tooltip("눈이 든 상자와 새 신문이 오는 투입구")]
        [SerializeField] private EvidenceSlot _slot;

        [Header("첫 대화")]
        [Tooltip("게임을 시작하면 오는 대화. 다 읽어야 판독기를 쓸 수 있다")]
        [SerializeField] private TerminalTalk _firstTalk;

        [Header("시신의 보고")]
        [Tooltip("시신을 찾은 뒤 나디아가 시신에서 알아낸 것을 알리는 대화. 다 읽어야 이름을 보낼 수 있다")]
        [SerializeField] private TerminalTalk _bodyTalk;

        [Header("주인을 찾은 대화와 다음 날")]
        [Tooltip("처음 온 눈의 주인을 맞힌 뒤 오는 대화. 닫으면 다음 날로 넘어간다")]
        [SerializeField] private TerminalTalk _ownerTalk;
        [Tooltip("다음 날로 넘어가는 장면")]
        [SerializeField] private FoundCutscene _nextDay;

        [Header("새 눈의 대화")]
        [Tooltip("다음 날 새 눈을 보낸다는 대화. 닫으면 투입구로 상자가 떨어진다")]
        [SerializeField] private TerminalTalk _newEyeTalk;
        [Tooltip("이 사건의 장소를 맞혀야 시신의 보고와 그 뒤의 대화가 온다")]
        [SerializeField] private CrowCase _crowCase;
        [Tooltip("장소를 맞혔을 때 재생하는 장면. 이 장면이 끝난 뒤에 대화가 온다")]
        [SerializeField] private FoundCutscene _foundCutscene;

        [Header("협력이 끝나는 대화")]
        [Tooltip("장소를 여러 번 틀려 협력이 끝날 때 오는 대화. 접속이 끊기는 줄로 끝나야 한다")]
        [SerializeField] private TerminalTalk _cutoffTalk;
        [Tooltip("터미널의 지도. 새 단서가 왔는지와 협력이 끝났는지 알려 주고 게임오버 창을 띄운다")]
        [SerializeField] private CrowMapWindow _map;

        [Header("새 메시지 알림")]
        [Tooltip("읽지 않은 메시지가 있는 동안 깜빡이는 그림")]
        [SerializeField] private SpriteRenderer _alert;
        [Tooltip("한 번 켜졌다 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _blinkSeconds = 1f;
        [Tooltip("메시지가 왔을 때 나는 소리")]
        [SerializeField] private SoundCue _ringSound = SoundCue.MonitorOpen;

        private Step _step = Step.Waiting;
        // 온 대화. 판독기에서 단서가 왔으면 null이다
        private TerminalTalk _talk;
        private float _ringTime;
        // 판독기로 보낸 이름과, 틀렸을 때 돌아올 쪽. 보내는 중이 아니면 이름이 null이다
        private string _sentName;
        private TerminalView _sentFrom;

        public override string Verb => Strings.Get("verb.use");
        public override bool Available => !_screen.IsOpen && _reader.IsAtDesk && (_step == Step.Ringing || (_step == Step.Waiting && FirstRead));
        /// <summary>읽을 메시지가 없으면 직접 가리켰을 때만 고른다</summary>
        public override bool PointOnly => _step != Step.Ringing;

        /// <summary>판독기에서 단서가 와 알릴 때인지. 플레이어가 죽기 전 기억을 보고 책상으로 돌아온 뒤다</summary>
        private bool HasClueSignal => _map.HasNewClues && _reader.IsAtDesk;

        /// <summary>눈에서 읽은 단서가 와 알릴 때인지. 플레이어가 판독기를 다 보고 책상으로 돌아온 뒤다</summary>
        private bool HasReadingSignal => _roster.HasNews && _reader.IsAtDesk;

        /// <summary>첫 대화를 다 읽었는지</summary>
        private static bool FirstRead => EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Done;

        void Start()
        {
            // 첫 대화를 읽기 전에 판독기를 먼저 누르지 못하게 처음부터 잡아 둔다.
            if (!FirstRead) _reader.SetHeld(true);
            _nameBar.Sent += SendName;
        }

        void OnDestroy() => _nameBar.Sent -= SendName;

        void Update()
        {
            ReceiveInPlace();
            switch (_step)
            {
                case Step.Waiting:
                    if (_flow.Fade > 0f || OpeningMonologue.IsPlaying || _screen.IsOpen) break;
                    if (_sentName != null)
                    {
                        BeginSending();
                        break;
                    }
                    _talk = DueTalk();
                    if (_talk == null && !HasClueSignal && !HasReadingSignal) break;
                    _reader.SetHeld(true);
                    _step = Step.SteppingBack;
                    break;
                case Step.SteppingBack:
                    if (!_reader.IsAtDesk) break;
                    if (_talk == null)
                    {
                        _wire.Play();
                        _step = Step.Signalling;
                    }
                    else Ring();
                    break;
                case Step.Signalling:
                    if (!_wire.IsPlaying) Ring();
                    break;
                case Step.Ringing:
                    _ringTime += Time.deltaTime;
                    break;
                case Step.Talking:
                    // 창을 닫지 않고도 기록과 이름 칸을 쓸 수 있게, 보고를 다 읽은 때 바로 적는다.
                    if (_talk == _bodyTalk && _screen.CanReceive) CrowCaseProgress.MarkBodyExamined(_crowCase);
                    if (_screen.IsOpen) break;
                    EndTalk();
                    break;
                case Step.NextDay:
                    // 화면이 다 가려진 동안 앞의 눈을 빼고 신문을 놓아 둔다.
                    if (_nextDay.IsCovering)
                    {
                        _reader.RemoveEyes();
                        _slot.PlacePaper();
                    }
                    if (_nextDay.IsPlaying) break;
                    ParcelProgress.NextDaySeen = true;
                    _reader.SetHeld(false);
                    _step = Step.Waiting;
                    break;
                case Step.Sending:
                    if (_wire.IsPlaying) break;
                    _reader.SetHeld(false);
                    _reader.PresentName(_sentName);
                    _step = Step.Approaching;
                    break;
                case Step.Approaching:
                    if (_reader.IsFacing) Judge();
                    break;
                case Step.Judging:
                    if (!_reader.ShowsVerdict) EndJudging();
                    break;
                case Step.Returning:
                    if (!_reader.IsAtDesk) break;
                    _reader.SetHeld(false);
                    _screen.Open(PastTalks(), null, null, _sentFrom);
                    _step = Step.Waiting;
                    break;
            }
            _alert.enabled = _step == Step.Ringing && Mathf.Repeat(_ringTime / _blinkSeconds, 1f) < 0.5f;
        }

        /// <summary>
        /// 터미널 창을 연다. 온 메시지가 있으면 그 대화를 시작하고, 없으면 지난 대화를 보인다. 아직 찾을 장소가 있으면 지도로, 읽은 눈의 이름을 찾아야 하면 명단으로 연다.
        /// flow는 쓰지 않으며, 창의 상태와 _step을 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            bool ringing = _step == Step.Ringing;
            TerminalTalk talk = ringing ? _talk : null;
            _screen.Open(PastTalks(), talk, EventOf(talk), talk != null ? TerminalView.Talk : _map.HasOpenCase ? TerminalView.Map : _roster.HasOpenEye ? TerminalView.Roster : TerminalView.Talk);
            if (ringing) _step = Step.Talking;
        }

        /// <summary>
        /// 대화 창이 닫힌 뒤 읽은 대화에 맞는 일을 한다. 눈을 보낸다는 대화면 상자를 떨어뜨리고, 주인을 찾은 대화면 다음 날로 넘어가고, 보낸 이름이 있으면 판독기로 보낸다.
        /// _talk과 _sentName을 사용하며, 읽은 대화의 기억, 투입구와 장면, 판독기의 상태, _step을 바꾼다.
        /// </summary>
        private void EndTalk()
        {
            if (_talk == _ownerTalk)
            {
                ParcelProgress.OwnerTalkRead = true;
                _nextDay.Play();
                _step = Step.NextDay;
                return;
            }
            if (_talk == _firstTalk) EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Done;
            if (_talk == _newEyeTalk) ParcelProgress.NewEyeTalkRead = true;
            if (_talk == _firstTalk || _talk == _newEyeTalk) _slot.DropParcel();
            if (_sentName != null)
            {
                BeginSending();
                return;
            }
            _reader.SetHeld(false);
            _step = Step.Waiting;
        }

        /// <summary>
        /// 이름 칸에서 보내기를 눌렀을 때 그 이름을 기억하고 창을 닫는다.
        /// person(보낼 이름)과 창에 보이는 쪽을 사용하며, _sentName, _sentFrom, 창의 상태를 바꾼다.
        /// </summary>
        private void SendName(string person)
        {
            _sentName = person;
            _sentFrom = _screen.View;
            _screen.Close();
        }

        /// <summary>
        /// 창이 닫힌 뒤 판독기를 잠시 잡아 두고 전선의 빛을 판독기 쪽으로 흘린다.
        /// 입력값은 없으며, 판독기와 전선의 상태, _step을 바꾼다.
        /// </summary>
        private void BeginSending()
        {
            _reader.SetHeld(true);
            _wire.Play(true);
            _step = Step.Sending;
        }

        /// <summary>
        /// 판독기 앞에 다 다가갔을 때 보낸 이름을 판정받는다. 맞든 틀리든 이름 칸을 비운다.
        /// _sentName을 사용하며, 판독기의 판정과 이름 칸, _sentName, _step을 바꾼다.
        /// </summary>
        private void Judge()
        {
            bool approved = _reader.SubmitOwner(_sentName);
            // 이름을 찾은 순간의 장면이 나오면 맞은 소리는 그 장면이 낸다.
            if (!_reader.IsRevealing) GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
            _nameBar.Clear();
            _sentName = null;
            _step = Step.Judging;
        }

        /// <summary>
        /// 판정을 다 알린 뒤 판독기를 돌려준다. 틀렸으면 판독기에서 물러나 이름을 보냈던 쪽으로 돌아가기 시작한다.
        /// 보이는 눈의 주인을 맞혔는지를 사용하며, 판독기의 상태와 _step을 바꾼다.
        /// </summary>
        private void EndJudging()
        {
            _reader.EndPresenting();
            if (_reader.SelectedApproved)
            {
                _step = Step.Waiting;
                return;
            }
            _reader.SetHeld(true);
            _step = Step.Returning;
        }

        /// <summary>
        /// 수신음을 내고 새 메시지가 왔다고 깜빡이기 시작한다.
        /// _ringSound를 사용하며, _ringTime과 _step을 바꾼다.
        /// </summary>
        private void Ring()
        {
            _ringTime = 0f;
            GameSound.Play(_ringSound);
            _step = Step.Ringing;
        }

        /// <summary>
        /// 터미널을 보는 동안 올 때가 된 대화를 그 자리에서 이어 시작한다. 이미 온 대화를 읽는 중이면 하지 않는다.
        /// 창의 상태와 _step, _talk을 사용하며, 판독기를 잡아 두고 _talk, _step, 창의 대화를 바꾼다.
        /// </summary>
        private void ReceiveInPlace()
        {
            bool idle = _step == Step.Waiting || (_step == Step.Talking && _talk == null);
            if (!idle || !_screen.CanReceive) return;
            TerminalTalk talk = DueTalk();
            if (talk == null) return;
            _talk = talk;
            _reader.SetHeld(true);
            GameSound.Play(_ringSound);
            _screen.Receive(talk, EventOf(talk));
            _step = Step.Talking;
        }

        /// <summary>
        /// 접속이 끊긴 뒤 부를 일을 고른다. 협력이 끝나는 대화만 게임오버로 넘어간다.
        /// talk를 사용하며, 부를 일이나 없으면 null을 반환한다.
        /// </summary>
        private Action EventOf(TerminalTalk talk) => talk != null && talk == _cutoffTalk ? _map.EndCooperation : (Action)null;

        /// <summary>
        /// 지금 올 때가 된 대화를 고른다.
        /// 첫 대화를 읽었는지, 협력이 끝났는지, 사건의 장소를 맞혔는지, 시신을 찾은 장면이 끝났는지, 시신의 보고를 읽었는지, 판독기가 새 눈을 받을 때인지, 다음 날 장면을 봤는지를 사용하며, 대화나 없으면 null을 반환한다.
        /// </summary>
        private TerminalTalk DueTalk()
        {
            if (!FirstRead) return _firstTalk;
            if (_map.IsDismissed) return _cutoffTalk;
            if (!CrowCaseProgress.IsSolved(_crowCase) || _foundCutscene.IsPlaying) return null;
            if (!CrowCaseProgress.IsBodyExamined(_crowCase)) return _bodyTalk;
            if (!_reader.NeedsNewEye) return null;
            if (!ParcelProgress.OwnerTalkRead) return _ownerTalk;
            return ParcelProgress.NextDaySeen && !ParcelProgress.NewEyeTalkRead ? _newEyeTalk : null;
        }

        /// <summary>
        /// 이미 읽은 대화들을 온 순서대로 모은다.
        /// 첫 대화, 시신의 보고, 주인을 찾은 대화, 새 눈의 대화를 읽었는지를 사용하며, 대화 목록을 반환한다.
        /// </summary>
        private List<TerminalTalk> PastTalks()
        {
            var past = new List<TerminalTalk>();
            if (FirstRead) past.Add(_firstTalk);
            if (CrowCaseProgress.IsBodyExamined(_crowCase)) past.Add(_bodyTalk);
            if (ParcelProgress.OwnerTalkRead) past.Add(_ownerTalk);
            if (ParcelProgress.NewEyeTalkRead) past.Add(_newEyeTalk);
            return past;
        }
    }
}
