using System;
using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>달튼의 칩 질문에서 열린 제조판의 입력과 각인한 기억, 배합 수치 표시를 맡는다.</summary>
    public sealed class MedicineBoard : MonoBehaviour
    {
        [Header("상담실과 제조판")]
        [SerializeField] private RectTransform _prompt;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TextMeshProUGUI _close;
        [SerializeField] private MedicineHexagon _chart;
        [SerializeField] private TextMeshProUGUI[] _axes;
        [SerializeField] private TextMeshProUGUI _range;
        [SerializeField] private TextMeshProUGUI _status;

        [Header("각인한 조각")]
        [SerializeField] private Material _light;
        [SerializeField] private UnityEngine.UI.RawImage[] _gems;
        [SerializeField] private TextMeshProUGUI[] _notes;
        private readonly Material[] _lights = new Material[3];

        [Header("배합")]
        [SerializeField] private MedicineMixture _mix = new MedicineMixture();
        [SerializeField] private TextMeshProUGUI[] _ingredients;
        [SerializeField] private UnityEngine.UI.Image[] _plates;
        [SerializeField] private TextMeshProUGUI _undo;
        [SerializeField] private TextMeshProUGUI _reset;
        [SerializeField] private TextMeshProUGUI _finish;
        [SerializeField] private TextMeshProUGUI _previewHint;
        [SerializeField, Min(0f)] private float _confirmationSeconds = 0.75f;
        [SerializeField] private Color _paper = new Color(0.97f, 0.93f, 0.84f);
        [SerializeField] private Color _dark = new Color(0.08f, 0.07f, 0.06f);
        [SerializeField] private Color _ready = new Color(0.48f, 0.93f, 0.75f);
        private readonly string[] _names = { "불안", "우울", "분노", "무기력", "환각", "자책감" };
        private Camera _camera;
        private int _selected;
        private bool _completed;

        internal event Action Manufactured;

        void Start()
        {
            _camera = _prompt.GetComponentInParent<Canvas>().worldCamera;
            for (int i = 0; i < _gems.Length; i++)
            {
                bool owned = i < ConsultationMemories.Notes.Count;
                _gems[i].gameObject.SetActive(owned);
                if (!owned) continue;
                _lights[i] = IrisMemoryGem.CreateLight(i, _light);
                _gems[i].material = _lights[i];
                _notes[i].text = ConsultationMemories.Notes[i];
            }
            _range.text = $"{Strings.Scene("안정 범위")}   {_mix.Low} – {_mix.High}";
            Refresh();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>바로 가기의 mixing 여부에 따라 배합판을 열거나 이미 제조된 상태로 안내와 입력을 끈다.</summary>
        internal void JumpToTreatment(bool mixing)
        {
            _completed = !mixing;
            if (mixing) Open(true);
            else _prompt.gameObject.SetActive(false);
        }
#endif

        void OnDisable()
        {
            if (_panel.gameObject.activeSelf) ModalInput.Clear(Modal.Hologram);
        }

        void OnDestroy()
        {
            foreach (Material light in _lights)
                if (light != null) Destroy(light);
        }

        void Update()
        {
            if (_completed || ModalInput.Blocks(Modal.DialogueLog | Modal.Situation | Modal.Call)) return;
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool tab = keys?.tabKey.wasPressedThisFrame == true;
            bool click = mouse?.leftButton.wasPressedThisFrame == true;
            if (!_panel.gameObject.activeSelf)
            {
                if (!ModalInput.Blocks(Modal.Hologram) && (tab || (click && PointsAt(_prompt)))) Open(true);
                return;
            }
            if (tab || keys?.escapeKey.wasPressedThisFrame == true || (click && PointsAt(_close.rectTransform)))
            {
                Open(false);
                return;
            }
            if (keys?.backspaceKey.wasPressedThisFrame == true || (click && PointsAt(_undo.rectTransform)))
                _mix.Undo(false);
            else if (keys?.rKey.wasPressedThisFrame == true || (click && PointsAt(_reset.rectTransform)))
                _mix.Undo(true);
            else if (keys?.fKey.wasPressedThisFrame == true || (click && PointsAt(_finish.rectTransform)))
            {
                _completed = _mix.Ready;
                GameSound.Play(_completed ? SoundCue.OrbMerge : SoundCue.OrbWrong);
            }
            else if (!ChooseIngredient(keys, mouse, click)) return;
            Refresh();
            if (_completed) StartCoroutine(Finish());
        }

        /// <summary>완료 표시 시간 동안 제조판 입력을 잠그고, 창과 안내를 닫은 뒤 제조 완료를 한 번 알린다.</summary>
        private IEnumerator Finish()
        {
            float elapsed = 0f;
            do
            {
                yield return null;
                if (!ModalInput.Blocks(Modal.DialogueLog | Modal.Situation | Modal.Call))
                    elapsed += Time.unscaledDeltaTime;
            } while (elapsed < _confirmationSeconds);
            _panel.gameObject.SetActive(false);
            ModalInput.Close(Modal.Hologram);
            Manufactured?.Invoke();
        }

        /// <summary>visible이 참이면 제조판을 열어 상담 입력을 막고 거짓이면 배합을 유지한 채 안내로 돌아간다.</summary>
        private void Open(bool visible)
        {
            _panel.gameObject.SetActive(visible);
            _prompt.gameObject.SetActive(!visible);
            if (visible) ModalInput.Open(Modal.Hologram);
            else ModalInput.Close(Modal.Hologram);
            GameSound.Play(visible ? SoundCue.PanelOpen : SoundCue.PanelClose);
        }

        /// <summary>화면의 마우스 위치가 제조판의 target 안에 있는지 현재 UI 카메라로 계산해 반환한다.</summary>
        private bool PointsAt(RectTransform target) =>
            RectTransformUtility.RectangleContainsScreenPoint(target, Mouse.current.position.ReadValue(), _camera);

        /// <summary>keys와 mouse의 이동으로 미리 볼 약품을 선택하고 click 또는 Space로 추가한다. 표시를 갱신해야 하면 참이다.</summary>
        private bool ChooseIngredient(Keyboard keys, Mouse mouse, bool click)
        {
            int previous = _selected;
            bool add = keys?.spaceKey.wasPressedThisFrame == true;
            if (mouse != null && (click || mouse.delta.ReadValue() != Vector2.zero))
            {
                for (int i = 0; i < _plates.Length; i++)
                {
                    if (!PointsAt(_plates[i].rectTransform)) continue;
                    _selected = i;
                    add |= click;
                    break;
                }
            }
            if (keys != null)
            {
                int step = (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame ? 1 : 0)
                    - (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                _selected = (_selected + step + _plates.Length) % _plates.Length;
            }
            if (add)
            {
                GameSound.Play(_mix.Full ? SoundCue.OrbWrong : SoundCue.OrbSeat);
                _mix.Add(_selected);
            }
            return add || _selected != previous;
        }

        /// <summary>현재 배합과 선택 재료에서 여섯 축의 수치, 다음 방울의 변화, 투입 횟수와 제조 가능 여부를 갱신한다.</summary>
        private void Refresh()
        {
            _mix.Preview(_selected);
            bool preview = !_mix.Full && !_completed;
            _previewHint.gameObject.SetActive(preview);
            _close.gameObject.SetActive(!_completed);
            _chart.Draw(_mix, preview);
            for (int i = 0; i < _axes.Length; i++)
            {
                int value = _mix.Current[i];
                int delta = _mix.Next[i] - value;
                string next = preview && delta != 0 ? $"  <color=#8FD5FF>{delta:+0;-0}</color>" : "";
                _axes[i].text = $"{Strings.Scene(_names[i])}  {value}{next}";
                _axes[i].color = value >= _mix.Low && value <= _mix.High ? _ready : _paper;
            }
            for (int i = 0; i < _ingredients.Length; i++)
            {
                bool highlight = _selected == i && preview;
                _plates[i].color = highlight ? _paper : _dark;
                _ingredients[i].color = highlight ? _dark : _paper;
                _ingredients[i].text = $"{_mix.Name(i)}    × {_mix.Amount(i)}";
            }
            _status.text = $"{Strings.Scene("안정")}   {_mix.StableAxes} / {MedicineMixture.AXES}     {Strings.Scene("배합")}   {_mix.Count} / {_mix.Capacity}";
            _finish.text = _completed ? Strings.Scene("제조 완료") : _mix.Ready ? Strings.Scene("F   약품 제조") :
                _mix.Full ? Strings.Scene("한 방울을 빼세요") : Strings.Scene("여섯 축을 안정시키세요");
            _finish.color = _mix.Ready ? _ready : _paper;
            _undo.gameObject.SetActive(!_completed);
            _reset.gameObject.SetActive(!_completed);
        }
    }
}
