using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 층 맞추기 퍼즐이 열릴 때 눈동자 안(미로와 함께 확대할 오브젝트)을 파편 쪽으로 확대하고, 눈동자 원 밖으로 넘치지 않게 가린다.
    /// 열기 전 자리, 크기, 선 두께, 가림 설정을 기억했다가 닫을 때 되돌린다. 가림 오브젝트는 씬에 저장하지 않는 숨은 자식이다.
    /// </summary>
    public class RingPuzzleZoom
    {
        private const int MASK_TEXTURE_SIZE = 256;

        private static Sprite _circleSprite;

        private readonly Transform _owner;
        private readonly List<LineRenderer> _mazeLines = new List<LineRenderer>();
        private readonly List<SpriteMaskInteraction> _mazeLineMasks = new List<SpriteMaskInteraction>();
        private readonly List<SpriteRenderer> _mazeSprites = new List<SpriteRenderer>();
        private readonly List<SpriteMaskInteraction> _mazeSpriteMasks = new List<SpriteMaskInteraction>();
        // 함께 확대하는 오브젝트의 원래 위치와 그 선들의 원래 두께
        private readonly List<Vector3> _extraPosBefore = new List<Vector3>();
        private readonly List<LineRenderer> _extraLines = new List<LineRenderer>();
        private readonly List<float> _extraWidthBefore = new List<float>();
        private Vector3 _mazePosBefore;
        private Vector3 _mazeScaleBefore;
        private SpriteMask _mask;

        /// <summary>
        /// 퍼즐 오브젝트를 받아 만든다. 가림 오브젝트는 그 아래에 만든다.
        /// owner(퍼즐 Transform)를 사용하며, 가림을 붙일 곳을 정한다.
        /// </summary>
        public RingPuzzleZoom(Transform owner) => _owner = owner;

        /// <summary>
        /// 미로와 함께 확대할 오브젝트의 열기 전 값을 기억하고, 그 선과 그림이 눈동자 원 안에서만 보이게 한 뒤 가림을 켠다.
        /// maze, zoomWith(함께 확대할 오브젝트), clipRadius(눈동자 반지름)를 사용하며, 기억 목록, 렌더러의 가림 설정, 가림 오브젝트를 바꾼다.
        /// </summary>
        public void Begin(IrisMaze maze, Transform[] zoomWith, float clipRadius)
        {
            _mazePosBefore = maze.transform.localPosition;
            _mazeScaleBefore = maze.transform.localScale;
            SaveExtras(zoomWith);
            ClipMaze(maze);
            EnsureMask(clipRadius);
            _mask.enabled = true;
        }

        /// <summary>
        /// 미로와 함께 확대할 오브젝트들을 확대 중심에 고정한 채 배율만큼 키운다. 배율 1이면 열기 전 자리와 크기 그대로다.
        /// 함께 확대하는 오브젝트는 Transform 크기로 커지지 않는 선 두께도 배율만큼 키운다.
        /// maze, zoomWith, pivotLocal(퍼즐 기준 확대 중심), m(배율)을 사용하며, 위치, 크기, 선 두께를 바꾼다.
        /// </summary>
        public void Apply(IrisMaze maze, Transform[] zoomWith, Vector3 pivotLocal, float m)
        {
            Transform t = maze.transform;
            t.localPosition = ZoomedPosition(t, _mazePosBefore, pivotLocal, m);
            t.localScale = new Vector3(_mazeScaleBefore.x * m, _mazeScaleBefore.y * m, _mazeScaleBefore.z);
            for (int i = 0; i < zoomWith.Length; i++)
                if (zoomWith[i] != null) zoomWith[i].localPosition = ZoomedPosition(zoomWith[i], _extraPosBefore[i], pivotLocal, m);
            for (int i = 0; i < _extraLines.Count; i++)
                if (_extraLines[i] != null) _extraLines[i].widthMultiplier = _extraWidthBefore[i] * m;
        }

        /// <summary>
        /// 미로를 열기 전 자리, 크기, 가림 설정으로 되돌리고 눈동자 가림을 끈다.
        /// maze, zoomWith와 기억해 둔 값을 사용하며, Transform, 선 두께, 렌더러의 가림 설정, 가림 오브젝트를 바꾸고 기억을 비운다.
        /// </summary>
        public void Restore(IrisMaze maze, Transform[] zoomWith)
        {
            maze.transform.localPosition = _mazePosBefore;
            maze.transform.localScale = _mazeScaleBefore;
            for (int i = 0; i < zoomWith.Length && i < _extraPosBefore.Count; i++)
                if (zoomWith[i] != null) zoomWith[i].localPosition = _extraPosBefore[i];
            for (int i = 0; i < _extraLines.Count; i++)
                if (_extraLines[i] != null) _extraLines[i].widthMultiplier = _extraWidthBefore[i];
            _extraPosBefore.Clear();
            _extraLines.Clear();
            _extraWidthBefore.Clear();
            for (int i = 0; i < _mazeLines.Count; i++) if (_mazeLines[i] != null) _mazeLines[i].maskInteraction = _mazeLineMasks[i];
            for (int i = 0; i < _mazeSprites.Count; i++) if (_mazeSprites[i] != null) _mazeSprites[i].maskInteraction = _mazeSpriteMasks[i];
            _mazeLines.Clear();
            _mazeSprites.Clear();
            _mazeLineMasks.Clear();
            _mazeSpriteMasks.Clear();
            if (_mask != null) _mask.enabled = false;
        }

        /// <summary>
        /// 가림 오브젝트를 지운다. 에디트 모드에서는 바로 지운다.
        /// 입력값은 없으며, 가림 오브젝트를 바꾼다.
        /// </summary>
        public void DestroyMask()
        {
            if (_mask == null) return;
            if (Application.isPlaying) Object.Destroy(_mask.gameObject);
            else Object.DestroyImmediate(_mask.gameObject);
            _mask = null;
        }

        /// <summary>
        /// 확대 중심을 고정한 채 배율만큼 키웠을 때의 위치를 구한다. 확대 중심을 대상의 부모 기준 좌표로 옮겨 계산한다.
        /// target(옮길 Transform), before(열기 전 부모 기준 위치), pivotLocal(퍼즐 기준 확대 중심), m(배율)을 사용하며, 부모 기준 위치를 반환한다.
        /// </summary>
        private Vector3 ZoomedPosition(Transform target, Vector3 before, Vector3 pivotLocal, float m)
        {
            Vector3 world = _owner.TransformPoint(pivotLocal);
            Vector3 pivot = target.parent != null ? target.parent.InverseTransformPoint(world) : world;
            Vector3 pos = pivot + (before - pivot) * m;
            pos.z = before.z;
            return pos;
        }

        /// <summary>
        /// 함께 확대할 오브젝트의 위치와 선 두께를 기억한다.
        /// zoomWith를 사용하며, 기억 목록을 바꾼다.
        /// </summary>
        private void SaveExtras(Transform[] zoomWith)
        {
            _extraPosBefore.Clear();
            _extraLines.Clear();
            _extraWidthBefore.Clear();
            var lines = new List<LineRenderer>();
            foreach (Transform t in zoomWith)
            {
                _extraPosBefore.Add(t != null ? t.localPosition : Vector3.zero);
                if (t == null) continue;
                t.GetComponentsInChildren(true, lines);
                foreach (LineRenderer lr in lines)
                {
                    _extraLines.Add(lr);
                    _extraWidthBefore.Add(lr.widthMultiplier);
                }
            }
        }

        /// <summary>
        /// 미로와 함께 확대하는 오브젝트의 선과 그림이 눈동자 원 안에서만 보이게 한다. 원래 가림 설정은 기억해 둔다.
        /// maze의 LineRenderer, SpriteRenderer와 함께 확대하는 선을 사용하며, 그 가림 설정과 기억 목록을 바꾼다.
        /// </summary>
        private void ClipMaze(IrisMaze maze)
        {
            maze.GetComponentsInChildren(true, _mazeLines);
            maze.GetComponentsInChildren(true, _mazeSprites);
            _mazeLineMasks.Clear();
            _mazeSpriteMasks.Clear();
            foreach (LineRenderer lr in _mazeLines)
            {
                _mazeLineMasks.Add(lr.maskInteraction);
                lr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            foreach (SpriteRenderer sr in _mazeSprites)
            {
                _mazeSpriteMasks.Add(sr.maskInteraction);
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            // 함께 확대하는 오브젝트의 선도 같은 목록으로 가리고 되돌린다.
            foreach (LineRenderer lr in _extraLines)
            {
                _mazeLines.Add(lr);
                _mazeLineMasks.Add(lr.maskInteraction);
                lr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
        }

        /// <summary>
        /// 눈동자 원 모양의 가림(SpriteMask)을 저장하지 않는 숨은 자식으로 준비한다. 원 그림은 한 번 만들어 함께 쓴다.
        /// clipRadius를 사용하며, 가림 오브젝트와 원 그림을 바꾼다.
        /// </summary>
        private void EnsureMask(float clipRadius)
        {
            if (_circleSprite == null) _circleSprite = CreateCircleSprite();
            if (_mask == null)
            {
                var go = new GameObject("눈동자 가림") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(_owner, false);
                _mask = go.AddComponent<SpriteMask>();
                _mask.sprite = _circleSprite;
            }
            // 원 그림은 지름 2단위라 반지름만큼 키우면 눈동자 원이 된다.
            _mask.transform.localScale = new Vector3(clipRadius, clipRadius, 1f);
        }

        /// <summary>
        /// 지름 2단위의 꽉 찬 원 Sprite를 만든다.
        /// 입력값은 없으며, 만든 Sprite를 반환한다.
        /// </summary>
        private static Sprite CreateCircleSprite()
        {
            int n = MASK_TEXTURE_SIZE;
            var tex = new Texture2D(n, n, TextureFormat.Alpha8, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(d <= c ? 255 : 0));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n * 0.5f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
