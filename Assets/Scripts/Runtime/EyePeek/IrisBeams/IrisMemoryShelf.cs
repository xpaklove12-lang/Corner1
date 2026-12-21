using System;
using System.Collections;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>판마다 맞힌 해석을 조각에 새기고 오른쪽 수집창에 순서대로 남긴다.</summary>
    [Serializable]
    internal sealed class IrisMemoryShelf
    {
        [Serializable]
        private sealed class Slot
        {
            [SerializeField] private RectTransform _row;
            [SerializeField] private UnityEngine.UI.RawImage _gem;
            [SerializeField] private TextMeshProUGUI _note;

            internal RectTransform Row => _row;
            internal UnityEngine.UI.RawImage Gem => _gem;
            internal TextMeshProUGUI Note => _note;
        }

        [Header("기억 조각 수집창")]
        [SerializeField] private TextMeshProUGUI _inscription;
        [SerializeField] private RectTransform _window;
        [SerializeField] private TextMeshProUGUI _heading;
        [SerializeField] private Slot[] _slots;

        [Header("각인과 이동 시간 (초)")]
        [SerializeField, Min(0.1f)] private float _inscribeSeconds = 1.35f;
        [SerializeField, Min(0.1f)] private float _travelSeconds = 0.65f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>바로 가기로 얻은 index번째 조각과 answer를 view의 같은 재질로 이동 연출 없이 표시한다.</summary>
        internal void Restore(int index, string answer, IrisView view)
        {
            Slot slot = _slots[index];
            _window.gameObject.SetActive(true);
            slot.Row.gameObject.SetActive(true);
            slot.Note.text = answer;
            slot.Gem.material = view.RestoreGem(index);
            _heading.text = $"{Strings.Scene("기억 조각")}    {index + 1:00} / {_slots.Length:00}";
        }
#endif

        /// <summary>맞힌 문장 answer를 중앙에 새긴다. view에 보이는 조각을 index 칸으로 옮기고 같은 문장과 수집 수를 표시한다.</summary>
        internal IEnumerator Inscribe(int index, string answer, IrisView view)
        {
            _inscription.text = answer;
            _inscription.gameObject.SetActive(true);
            GameSound.Play(SoundCue.RingSelect);
            for (float elapsed = 0f; elapsed < _inscribeSeconds; elapsed += Time.unscaledDeltaTime)
            {
                _inscription.canvasRenderer.SetAlpha(Mathf.SmoothStep(0f, 1f, elapsed * 4f / _inscribeSeconds));
                yield return null;
            }

            Slot slot = _slots[index];
            _window.gameObject.SetActive(true);
            slot.Note.text = answer.Replace('\n', ' ');
            slot.Note.canvasRenderer.SetAlpha(0f);
            slot.Row.gameObject.SetActive(true);
            slot.Gem.material = view.TransferGem(out Vector2 center, out float pixels);
            _heading.text = $"{Strings.Scene("기억 조각")}    {index + 1:00} / {_slots.Length:00}";
            yield return MoveGem(slot, center, pixels);
            ConsultationMemories.Store(index, slot.Note.text);
            _inscription.gameObject.SetActive(false);
        }

        /// <summary>화면 좌표 center와 크기 pixels에서 출발해 slot에 저장된 위치와 크기로 조각을 옮기고 문장을 교차 표시한다.</summary>
        private IEnumerator MoveGem(Slot slot, Vector2 center, float pixels)
        {
            RectTransform gem = slot.Gem.rectTransform;
            Camera camera = slot.Gem.canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(slot.Row, center, camera, out Vector2 start);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(slot.Row, center + Vector2.right * pixels, camera, out Vector2 edge);
            Vector3 end = gem.localPosition;
            Vector3 scale = gem.localScale;
            float size = Vector2.Distance(start, edge) / gem.rect.width;
            for (float elapsed = 0f; elapsed < _travelSeconds; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _travelSeconds);
                gem.localPosition = Vector3.Lerp(start, end, t);
                gem.localScale = Vector3.Lerp(Vector3.one * size, scale, t);
                _inscription.canvasRenderer.SetAlpha(1f - t);
                slot.Note.canvasRenderer.SetAlpha(t);
                yield return null;
            }
            gem.localPosition = end;
            gem.localScale = scale;
            slot.Note.canvasRenderer.SetAlpha(1f);
        }
    }
}
