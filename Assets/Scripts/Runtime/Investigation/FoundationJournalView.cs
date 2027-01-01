using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

using static EyeMaze.FoundationExit;

namespace EyeMaze
{
    /// <summary>신원 확정이 끝난 뒤 회수물 사진 칸과 메모장 용지를 수첩과 흰 복도에 사용한다.</summary>
    internal sealed class FoundationJournalView
    {
        private static readonly int _encounterId = Shader.PropertyToID("_Encounter");
        private static readonly int _secondsId = Shader.PropertyToID("_Seconds");
        private readonly TMP_Text _body;
        private readonly RawImage _picture;
        private readonly CrtDocumentField _paper;
        private readonly RectTransform _sheet;
        private readonly RectTransform _scroll;
        private readonly Vector2 _bodyEdge;
        private readonly Material _passage;
        private readonly FacilityAtlas _atlas;
        private Texture2D _guide;
        private Texture2D _route;
        private int _routeFloor;
        private float _started;
        private bool _drain;
        private float _tilt;
        private bool _playing;
        private string _prompt;
        private string _controls;
        private string _gaze;
        private string _signal;
        private int _level;
        private bool _lookingDown;

        internal bool Muted { get; private set; }
        internal bool SafeToCross => _drain ? Muted && !_lookingDown : !Muted && _lookingDown;
        internal string FailureKey => _drain
            ? Muted ? "gaugeWarning" : "songWarning"
            : _lookingDown ? "guidanceWarning" : "gazeWarning";

        /// <summary>기록 창 body 옆으로 기존 picture, paper와 스크롤바를 옮기고 shader로 복도 장면을 준비한다.</summary>
        internal FoundationJournalView(TMP_Text body, RawImage picture, CrtDocumentField paper, Shader shader, FacilityAtlas atlas)
        {
            _atlas = atlas;
            _body = body;
            _bodyEdge = body.rectTransform.offsetMax;
            _picture = picture;
            _paper = paper;
            _sheet = (RectTransform)paper.transform;
            _scroll = (RectTransform)paper.verticalScrollbar.transform;
            _passage = new Material(shader);
            _picture.GetComponent<AspectRatioFitter>().enabled = false;
            _picture.raycastTarget = false;
            _picture.color = Color.white;
            _paper.onFocusSelectAll = false;
            _paper.readOnly = true;
            _paper.targetGraphic.color = new Color32(255, 245, 197, 255);
            _paper.textComponent.margin = new Vector4(12f, 8f, 12f, 8f);
            Clear();
            Transform parent = body.rectTransform.parent;
            _picture.transform.SetParent(parent, false);
            _sheet.SetParent(parent, false);
            _scroll.SetParent(parent, false);
        }

        /// <summary>조사가 끝난 records의 위험 지역을 현재 층 도면에 표시해 사진 칸에 펼친다.</summary>
        internal void ShowGuide(CaseDay[] records)
        {
            if (_guide == null) _guide = _atlas.GuideMap(records);
            ShowPicture(_guide);
        }

        /// <summary>현재 층 floor가 달라지면 대피 지도를 교체하고 사진 칸에 표시한다.</summary>
        internal void ShowFloor(int floor)
        {
            if (_routeFloor != floor)
            {
                if (_route != null) Object.Destroy(_route);
                _route = _atlas.RouteMap(floor);
                _routeFloor = floor;
            }
            ShowPicture(_route);
        }

        /// <summary>기록 창 사진 칸에 원본 사진이나 회수물 photo를 표시한다.</summary>
        internal void ShowPicture(Texture photo)
        {
            _picture.texture = photo;
            _picture.material = null;
            _picture.gameObject.SetActive(true);
        }

        /// <summary>경위서의 증거 사진 shot을 용지 왼쪽 위에 표시하고 focus가 있으면 판독 때 살펴본 부분을 확대한다.</summary>
        internal void ShowEvidence(CaseDay.Shot shot, CaseDay.Look focus, float width, float height)
        {
            ShowPicture(shot.Photo);
            float side = focus == null ? 1f : Mathf.Clamp01(focus.Size);
            Vector2 size = Vector2.one * side;
            Vector2 center = focus == null ? Vector2.one * .5f : focus.Center;
            Vector2 origin = Vector2.Max(Vector2.zero, Vector2.Min(center - size * .5f, Vector2.one - size));
            _picture.uvRect = new Rect(origin, size);
            ResponsiveWindowLayout.SetRect(_picture.rectTransform, 18f, 18f, width, height);
        }

        /// <summary>마지막 사진 photo 옆에 수첩 문장 note를 읽기 전용으로 표시한다.</summary>
        internal void ShowNote(Texture photo, string note)
        {
            ShowPicture(photo);
            _paper.gameObject.SetActive(true);
            _paper.ShowText(note, false);
        }

        /// <summary>구간 index에 맞춰 복도 화면과 안내를 바꾸고 이전 구간에서 정한 시선과 스피커 상태를 유지한다.</summary>
        internal void BeginPassage(int index)
        {
            _started = Time.unscaledTime;
            _drain = index == 1;
            _passage.SetFloat(_encounterId, index);
        }

        /// <summary>휴대 스피커를 켜거나 끄고 계단에서 켜면 대피 유도음을 들려준다.</summary>
        internal void ToggleSpeaker()
        {
            Muted = !Muted;
            if (!_drain && !Muted) GameSound.Play(SoundCue.ScopeRingPick);
        }

        /// <summary>시선 전환 단추나 숫자 키로 정면과 바닥 사이에서 고개를 움직인다.</summary>
        internal void ToggleGaze() => _tilt = _lookingDown ? 0f : 1f;

        /// <summary>장비 상태에 따라 복도 영상과 수중 신호를 복원하고 상황 prompt와 계기판을 합친 본문을 반환한다.</summary>
        internal string ShowPassage(string prompt)
        {
            _controls = Text("hallControls");
            _prompt = prompt;
            _picture.texture = Texture2D.whiteTexture;
            _picture.material = _passage;
            _picture.gameObject.SetActive(true);
            bool audible = _drain && !Muted;
            if (audible && !_playing) GameSound.StartLoop(SoundLoop.ScopeDeep);
            if (!audible) Silence();
            _playing = audible;
            _level = -1;
            RefreshPassage();
            return _body.text;
        }

        /// <summary>복도에서 마우스 오른쪽 끌기의 세로 이동량을 화면 높이로 환산해 시선을 조절한다.</summary>
        internal void Animate()
        {
            if (_picture.material != _passage) return;
            Mouse mouse = Mouse.current;
            if (Application.isFocused && !OptionsWindow.BlocksInput && mouse != null && mouse.rightButton.isPressed)
                _tilt = Mathf.Clamp01(_tilt - mouse.delta.ReadValue().y / (Screen.height * .18f));
            RefreshPassage();
        }

        /// <summary>시선에 따라 복도 구도를 바꾸고 수위 경보와 유도음 수신 여부를 음량계와 함께 표시한다.</summary>
        private void RefreshPassage()
        {
            float seconds = Time.unscaledTime - _started;
            _passage.SetFloat(_secondsId, seconds);
            float crop = _tilt * .65f;
            _picture.uvRect = new Rect(crop * .5f, 0f, 1f - crop, 1f - crop);
            float volume = _playing ? .7f + .3f * Mathf.Sin(seconds * 4f) : 0f;
            if (_playing) GameSound.DriveLoop(SoundLoop.ScopeDeep, volume, 1f);

            int level = _drain ? Mathf.RoundToInt(volume * 8f) : Muted ? 0 : 4;
            bool down = _tilt >= .8f;
            if (level == _level && down == _lookingDown) return;
            if (_level < 0 || down != _lookingDown)
            {
                _gaze = Text(down ? "eyesDown" : "eyesAhead");
                _signal = _drain
                    ? Text(down ? "gaugeHidden" : "gaugeVisible")
                    : Text(Muted ? "guidanceSilent" : "guidanceOn");
            }
            _level = level;
            _lookingDown = down;
            string meter = new string('|', level) + new string('-', 8 - level);
            _body.text = _prompt + "\n\n" + string.Format(_controls, _gaze, meter, _signal);
        }

        /// <summary>차단하거나 복도 화면을 떠날 때 이 구간에서 켠 소리만 즉시 끈다.</summary>
        private void Silence()
        {
            if (!_playing) return;
            GameSound.StopLoop(SoundLoop.ScopeDeep, 0f);
            _playing = false;
        }

        /// <summary>현재 기록 창 폭에 맞춰 본문과 사진, 메모를 배치하고 선택지 앞에 필요한 높이를 반환한다.</summary>
        internal float Arrange()
        {
            if (!_picture.gameObject.activeSelf) return 0f;
            RectTransform text = _body.rectTransform;
            float width = ((RectTransform)text.parent).rect.width;
            float imageWidth = width * .45f;
            Texture source = _picture.texture;
            float aspect = _picture.material == _passage ? 16f / 9f : (float)source.width / source.height;
            float imageHeight = imageWidth / aspect;
            text.offsetMax = _bodyEdge - new Vector2(imageWidth + 20f, 0f);
            ResponsiveWindowLayout.SetRect(_picture.rectTransform, width - imageWidth - 16f, 14f, imageWidth, imageHeight);
            float height = Mathf.Max(imageHeight, _body.GetPreferredValues(_body.text, text.rect.width, Mathf.Infinity).y);
            if (!_paper.gameObject.activeSelf) return height;

            float top = height + 30f;
            const float NOTE_HEIGHT = 118f;
            ResponsiveWindowLayout.SetRect(_sheet, 16f, top, width - 54f, NOTE_HEIGHT);
            ResponsiveWindowLayout.SetRect(_scroll, width - 38f, top, 22f, NOTE_HEIGHT);
            _paper.ForceLabelUpdate();
            return height + NOTE_HEIGHT + 16f;
        }

        /// <summary>수첩과 그림을 닫고 일반 기록의 본문 너비를 복구한다.</summary>
        internal void Clear()
        {
            Silence();
            _picture.color = Color.white;
            _picture.uvRect = new Rect(0f, 0f, 1f, 1f);
            if (_paper.isFocused) _paper.DeactivateInputField();
            _paper.gameObject.SetActive(false);
            _scroll.gameObject.SetActive(false);
            _picture.gameObject.SetActive(false);
            _picture.material = null;
            _body.rectTransform.offsetMax = _bodyEdge;
        }

        /// <summary>판독실을 떠날 때 이 창이 만든 복도 재질과 도감 지도를 해제한다.</summary>
        internal void Release()
        {
            Silence();
            Object.Destroy(_passage);
            if (_guide != null) Object.Destroy(_guide);
            if (_route != null) Object.Destroy(_route);
        }
    }
}
