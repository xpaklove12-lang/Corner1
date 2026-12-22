using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기의 화면 판. Play 중 멈춘 게임 화면을 찍어 보여 주고, 그 위에서 효과를 걸 요소를 고르고 효과 위치를 끌어 정한다.
    /// 요소 테두리와 위치는 찍은 그림이 아니라 지금 씬의 요소로 계산하므로 멈춘 화면에서 맞는다.
    /// </summary>
    public class FxScreenPicker
    {
        private const float MAX_HEIGHT = 340f;
        private const float HANDLE_RADIUS = 7f;
        private const float GRAB_RADIUS = 11f;
        private const double CAPTURE_TIMEOUT_SECONDS = 3.0;
        private const double SETTLE_SECONDS = 1.0;
        private const double SETTLE_WAIT_LIMIT_SECONDS = 3.0;

        private static readonly Color[] COLORS =
        {
            new Color(1f, 0.55f, 0.1f), new Color(0.2f, 0.8f, 1f), new Color(0.6f, 1f, 0.3f),
            new Color(1f, 0.35f, 0.75f), new Color(1f, 0.9f, 0.2f), new Color(0.7f, 0.55f, 1f),
        };

        [Header("찍은 화면")]
        private Texture2D _shot;
        private Rect _frame = new Rect(0f, 0f, 1f, 1f);
        private int _undoGroup;

        /// <summary>위치를 옮기거나 요소를 고를 때 실행 취소 기록을 남길 편집 사본. 없으면 기록하지 않는다</summary>
        public UnityEngine.Object UndoTarget { get; set; }
        private bool _capturing;
        // 화면을 찍기 시작한 때. Game 창이 그려지지 않아 찍기가 끝나지 않으면 잠시 뒤 다시 찍을 수 있게 한다.
        private double _captureStartedAt;
        // 찍은 화면의 씬. 게임이 씬을 바꾸면 앞 씬의 그림으로 새 씬의 요소를 고르지 않게 지운다.
        private int _shotScene;
        // 찍기 요청 번호. 늦게 끝난 앞 요청이 새 그림이나 지운 상태를 덮지 않게 한다.
        private int _captureRequest;
        // 멈춘 뒤 아직 화면을 찍지 못했는지. 읽는 창이 열려 있으면 닫힌 뒤에 찍는다.
        private bool _needShot;
        private string _shotLine = "";
        private string _shotPlace = "";
        private bool _wasPaused;
        private double _settledSince = -1.0;
        private double _needShotSince = -1.0;
        private bool _shotSettled;
        private Func<bool> _previewOn;
        private Action _stopPreview;

        [Header("고르기")]
        private readonly List<FxElement.Hit> _hits = new List<FxElement.Hit>();
        private int _pickIndex = -1;
        private int _activeIndex;
        private int _dragIndex = -1;

        /// <summary>요소를 고르는 중인 효과 상자 번호. 고르는 중이 아니면 -1</summary>
        public int PickIndex => _pickIndex;
        public bool HasShot => _shot != null;
        // 글자가 다 찍히고 선택지가 나타날 시간이 지나 화면이 더 바뀌지 않는지
        private bool Settled => _settledSince >= 0.0 && EditorApplication.timeSinceStartup - _settledSince >= SETTLE_SECONDS;
        // 사진은 읽는 창 없이 찍히므로, 멈춘 채 읽는 창이 없고 같은 씬·같은 줄일 때만 지금 화면과 같다.
        private bool ShotIsCurrent => _shot != null && FxSceneJump.Paused && !FxSceneJump.ReadingWindowOpen
            && UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle == _shotScene && GameFx.CurrentLine == _shotLine
            && FxSceneJump.CurrentPlaceKey() == _shotPlace;
        // 화면을 찍는 중인지. Game 창이 그려지지 않아 끝나지 않으면 잠시 뒤 다시 찍을 수 있게 풀린다.
        private bool Busy => _capturing && EditorApplication.timeSinceStartup - _captureStartedAt < CAPTURE_TIMEOUT_SECONDS;

        /// <summary>
        /// 효과 상자에 쓸 표시 색을 구한다. 화면 판의 테두리와 점이 같은 색이다.
        /// index(효과 상자 번호)를 사용하며, 색을 반환한다.
        /// </summary>
        public static Color ColorOf(int index)
        {
            return COLORS[index % COLORS.Length];
        }

        /// <summary>
        /// 효과가 화면 판에서 끌어 옮길 위치를 쓰는지 본다. 요소 대상이면 요소 안의 자리를, 화면 대상이면 화면 위치를 쓴다.
        /// effect를 사용하며, 위치를 쓰면 true를 반환한다.
        /// </summary>
        public static bool UsesPoint(FxEffect effect)
        {
            if (effect.Target == FxTarget.Element) return effect is FxCameraEffect || (effect.HasScreenPoint && !(effect is FxDepthOfField));
            return effect.HasScreenPoint;
        }

        /// <summary>
        /// 효과의 위치가 요소 안의 자리인지 본다. 요소 대상이거나 당길 곳을 요소에 붙인 줌이면 요소 안의 자리다.
        /// effect를 사용하며, 요소 안의 자리면 true를 반환한다.
        /// </summary>
        public static bool PointOnElement(FxEffect effect)
        {
            return effect.Target == FxTarget.Element || (effect is FxZoom zoom && zoom.FollowElement);
        }

        /// <summary>
        /// 효과 상자 하나의 요소를 화면 판에서 고르기 시작한다. 같은 상자를 다시 부르면 그만둔다.
        /// index를 사용하며, _pickIndex를 바꾼다.
        /// </summary>
        public void TogglePicking(int index)
        {
            _pickIndex = _pickIndex == index ? -1 : index;
            if (_pickIndex >= 0) _activeIndex = index;
        }

        /// <summary>
        /// 효과 상자 목록이 바뀌면 고르기와 끌기를 그만둔다.
        /// 입력값은 없으며, _pickIndex와 _dragIndex를 끈다.
        /// </summary>
        public void ResetSelection()
        {
            _pickIndex = -1;
            _dragIndex = -1;
        }

        /// <summary>
        /// 지금 게임 화면을 직접 찍는다. Play 중에만 되고, 미리보기 중이면 미리보기를 먼저 멈춘 뒤 찍는다.
        /// window를 사용하며, 찍은 그림을 _shot에 넣는다.
        /// </summary>
        public void Capture(EditorWindow window)
        {
            Capture(window, true);
        }

        /// <summary>
        /// 편집기 창의 미리보기 상태를 묻는 방법과 멈추는 방법을 받는다. 사진에 미리보기 효과가 찍히지 않게 하는 데 쓴다.
        /// previewOn과 stopPreview를 사용하며, _previewOn과 _stopPreview를 바꾼다.
        /// </summary>
        public void UsePreview(Func<bool> previewOn, Action stopPreview)
        {
            _previewOn = previewOn;
            _stopPreview = stopPreview;
        }

        /// <summary>
        /// 사진을 찍으려는 직접 조작이 있을 때 미리보기를 멈춘다. 고르기를 켜며 게임을 멈추는 때처럼 곧 저절로 찍힐 때도 쓴다.
        /// 편집기 창이 알려 준 미리보기 상태를 사용하며, 미리보기 중이면 창의 미리보기를 멈춘다.
        /// </summary>
        public void StopPreviewForShot()
        {
            if (Previewing) _stopPreview?.Invoke();
        }

        /// <summary>
        /// 미리보기가 돌거나 끝난 모습으로 화면을 붙잡고 있는지 본다.
        /// 편집기 창이 알려 준 미리보기 상태를 사용하며, 미리보기 중이면 true를 반환한다.
        /// </summary>
        private bool Previewing => _previewOn != null && _previewOn();

        /// <summary>
        /// 지금 게임 화면을 찍는다. 사진은 늘 미리보기 없는 게임 화면이어야 하므로, 직접 찍을 때는 미리보기를 먼저 멈추고 저절로 찍을 때는 미리보기가 끝날 때까지 미룬다.
        /// window, userAsked(버튼이나 고르기 켜기로 직접 찍는지)를 사용하며, 찍은 그림을 _shot에 넣는다.
        /// </summary>
        private void Capture(EditorWindow window, bool userAsked)
        {
            if (!Application.isPlaying || Busy) return;
            if (Previewing)
            {
                if (!userAsked)
                {
                    _needShot = true;
                    return;
                }
                StopPreviewForShot();
            }
            // 대화 기록이나 단서 창이 앞에 있으면 그 창이 사진에 들어가므로, 창이 닫힌 뒤에 찍도록 미룬다.
            if (FxSceneJump.ReadingWindowOpen)
            {
                _needShot = true;
                return;
            }
            // 새로 찍는 동안 옛 사진에서 요소를 고르지 않게 옛 사진은 먼저 지운다.
            if (_shot != null) Clear();
            _capturing = true;
            _captureStartedAt = EditorApplication.timeSinceStartup;
            int request = ++_captureRequest;
            string line = GameFx.CurrentLine;
            string place = FxSceneJump.CurrentPlaceKey();
            bool settled = Settled;
            int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            GameFx.CaptureScreen(texture =>
            {
                // 그 뒤에 다시 찍었거나 그림을 지웠으면 이 결과는 버린다.
                if (request != _captureRequest)
                {
                    if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
                    return;
                }
                _capturing = false;
                if (texture == null) return;
                // 찍는 사이에 씬이 바뀌었으면 앞 씬의 화면이라 버린다.
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != scene)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                    return;
                }
                Clear();
                texture.hideFlags = HideFlags.HideAndDontSave;
                _shot = texture;
                _shotScene = scene;
                _shotLine = line;
                _shotSettled = settled;
                _shotPlace = place;
                // Game 창이 16:9가 아니면 검은 띠를 빼고 게임이 그려진 칸만 판에 보여, 판의 자리와 효과의 화면 위치가 맞게 한다.
                Rect pixels = CameraAspectFit.FramePixels;
                _frame = pixels.width > 0f && pixels.height > 0f
                    ? new Rect(pixels.x / texture.width, pixels.y / texture.height, pixels.width / texture.width, pixels.height / texture.height)
                    : new Rect(0f, 0f, 1f, 1f);
                if (window != null) window.Repaint();
            });
        }

        /// <summary>
        /// 찍은 그림을 지우고 기다리던 찍기 결과도 버린다.
        /// 입력값은 없으며, _shot, 찍기 요청 번호, 찍는 중 상태를 바꾼다.
        /// </summary>
        public void Clear()
        {
            // 기다리던 찍기 결과도 버리게 요청 번호를 넘긴다.
            _captureRequest++;
            _capturing = false;
            if (_shot != null) UnityEngine.Object.DestroyImmediate(_shot);
            _shot = null;
        }

        /// <summary>
        /// 멈춘 뒤 읽는 창이 앞에 없을 때 화면을 저절로 찍고, 씬이 바뀌거나 Play가 끝나면 찍은 그림을 지운다.
        /// window와 Play·멈춤 상태를 사용하며, 찍은 그림을 바꾼다.
        /// </summary>
        public void Tick(EditorWindow window)
        {
            if (!Application.isPlaying)
            {
                if (_shot != null) Clear();
                _capturing = false;
                _needShot = false;
                _wasPaused = false;
                _pickIndex = -1;
                return;
            }
            if (_shot != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != _shotScene)
            {
                Clear();
                _pickIndex = -1;
                if (window != null) window.Repaint();
            }
            bool paused = FxSceneJump.Paused;
            if (paused != _wasPaused)
            {
                // 멈추거나 계속하면 기다리던 앞 찍기는 다른 순간의 화면이라 버린다. 새로 멈췄으면 지금 화면을 다시 찍는다.
                _captureRequest++;
                _capturing = false;
                _needShot = paused;
            }
            // 글자 찍기와 선택지 나타나기는 멈춘 동안에도 진행되므로, 글자가 다 찍힌 뒤 잠깐 지나야 화면이 가라앉은 것으로 본다.
            double now = EditorApplication.timeSinceStartup;
            if (Typewriter.AnyTyping) _settledSince = -1.0;
            else if (_settledSince < 0.0) _settledSince = now;
            // 멈춘 동안 직접 넘기기로 줄이 바뀌었거나, 화면이 움직이는 동안 찍었는데 이제 가라앉았으면 지금 화면을 다시 찍는다.
            if (paused && _shot != null && !Busy && (GameFx.CurrentLine != _shotLine || FxSceneJump.CurrentPlaceKey() != _shotPlace || (!_shotSettled && Settled))) _needShot = true;
            if (!_needShot) _needShotSince = -1.0;
            else if (_needShotSince < 0.0) _needShotSince = now;
            // 대화 기록이나 단서 창이 앞에 있으면 닫힌 뒤에 찍고, 화면이 가라앉기를 기다리되 줄이 계속 찍히는 중이면 오래 기다리지 않는다.
            bool waitedEnough = _needShotSince >= 0.0 && now - _needShotSince >= SETTLE_WAIT_LIMIT_SECONDS;
            if (_needShot && !FxSceneJump.ReadingWindowOpen && !Busy && !Previewing && (Settled || waitedEnough))
            {
                _needShot = false;
                Capture(window, false);
            }
            _wasPaused = paused;
        }

        /// <summary>
        /// 화면 판을 그린다. 찍은 화면 위에 효과마다 요소 테두리와 위치 점을 색으로 보이고, 점을 끌거나 클릭해 위치를 옮긴다.
        /// 고르기 중이면 클릭한 자리에 겹친 요소를 위에서부터 메뉴로 보여 고르게 한다.
        /// window, effects(편집 사본의 효과들), changed(값을 바꾼 뒤 부를 일)를 사용하며, 효과의 요소와 위치를 바꾼다.
        /// </summary>
        public void Draw(EditorWindow window, IReadOnlyList<FxEffect> effects, Action changed)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("화면에서 위치·요소 고르기", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || Busy))
            {
                if (GUILayout.Button(_shot == null ? "화면 찍기" : "다시 찍기", GUILayout.Width(80f))) Capture(window);
            }
            EditorGUILayout.EndHorizontal();
            if (_shot == null)
            {
                string hint = Busy ? "화면을 찍는 중이다. Game 창이 보여야 찍힌다."
                    : _capturing && Application.isPlaying ? "화면을 찍지 못했다. Game 창이 보이게 한 뒤 \"화면 찍기\"를 누른다."
                    : Application.isPlaying
                    ? "\"멈춤\"을 누르면 화면을 찍는다. 찍은 화면에서 요소를 고르고 점을 끌어 효과 위치를 정한다."
                    : "Play 중에 \"멈춤\"을 누르면 화면을 찍는다. 요소는 Hierarchy에서 골라 \"선택한 오브젝트로\"로도 넣을 수 있다.";
                EditorGUILayout.HelpBox(hint, MessageType.None);
                return;
            }
            if (_pickIndex >= 0 && _pickIndex < effects.Count && !FxSceneJump.Paused)
            {
                EditorGUILayout.HelpBox("게임이 돌고 있어 사진과 지금 화면이 다르다. \"멈춤\"을 누르면 지금 화면을 다시 찍어 고를 수 있다.", MessageType.Warning);
            }
            else if (_pickIndex >= 0 && _pickIndex < effects.Count && FxSceneJump.ReadingWindowOpen)
            {
                EditorGUILayout.HelpBox("대화 기록이나 단서 창이 열려 있어 사진과 지금 화면이 다르다. 창을 닫은 뒤 고른다.", MessageType.Warning);
            }
            else if (_pickIndex >= 0 && _pickIndex < effects.Count && !ShotIsCurrent)
            {
                EditorGUILayout.HelpBox(Previewing
                    ? "화면이 바뀌었지만 미리보기 중이라 다시 찍지 않았다. 미리보기를 멈추거나 \"다시 찍기\"를 누르면 지금 화면을 찍는다."
                    : "화면이 바뀌어 지금 화면을 다시 찍는 중이다. 찍히면 고를 수 있다.", MessageType.Info);
            }
            else if (_pickIndex >= 0 && _pickIndex < effects.Count)
            {
                EditorGUILayout.HelpBox((_pickIndex + 1) + "번 " + effects[_pickIndex].DisplayName + "에 걸 요소를 화면에서 클릭한다. 겹친 요소는 위에 그려지는 것부터 보인다.", MessageType.Info);
            }
            else if (_activeIndex < effects.Count && effects[_activeIndex] != null && UsesPoint(effects[_activeIndex]))
            {
                EditorGUILayout.LabelField("빈 곳을 클릭하면 " + (_activeIndex + 1) + "번 " + effects[_activeIndex].DisplayName + "의 위치가 옮겨진다. 점을 끌어도 된다.", EditorStyles.miniLabel);
            }
            float aspect = _shot.width * _frame.width / Mathf.Max(_shot.height * _frame.height, 1f);
            Rect area = GUILayoutUtility.GetAspectRect(aspect, GUILayout.MaxWidth(MAX_HEIGHT * aspect));
            GUI.DrawTextureWithTexCoords(area, _shot, _frame);
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null) DrawMarks(area, effects[i], i);
            }
            HandleMouse(window, area, effects, changed);
        }

        /// <summary>
        /// 효과 하나의 표시를 그린다. 요소 테두리, 줌이 당겨질 범위, 초점 원, 위치 점 순서다.
        /// area(화면 판 자리), effect, index를 사용하며, 화면 판 위에 그린다.
        /// </summary>
        private void DrawMarks(Rect area, FxEffect effect, int index)
        {
            Color color = ColorOf(index);
            if (!effect.Enabled) color.a = 0.35f;
            Transform target = FxElement.Find(effect.ElementPath);
            if (effect.UsesElement && target != null && FxElement.TryGetViewportRect(target, out Rect element))
            {
                Rect box = ToGui(area, element);
                DrawOutline(box, color, index == _activeIndex ? 2f : 1f);
                GUI.Label(new Rect(box.x + 2f, box.y + 1f, 220f, 18f), (index + 1) + " " + effect.DisplayName, LabelStyle(color));
            }
            if (!UsesPoint(effect)) return;
            Vector2 point = PointOf(effect, target);
            if (effect is FxZoom zoom && effect.Target == FxTarget.Screen)
            {
                // 다 당겼을 때 보일 구도다. KenBurns는 흐른 뒤의 끝 구도를 그린다.
                Rect view = zoom.EndView(point);
                DrawOutline(ToGui(area, view), new Color(color.r, color.g, color.b, color.a * 0.6f), 1f);
            }
            if (effect is FxDepthOfField dof && effect.Target == FxTarget.Screen)
            {
                Handles.color = color;
                Handles.DrawWireDisc(ToGui(area, point), Vector3.forward, dof.FocusSize * area.height);
            }
            Vector2 gui = ToGui(area, point);
            float radius = index == _activeIndex ? HANDLE_RADIUS : HANDLE_RADIUS * 0.75f;
            Handles.color = color;
            Handles.DrawSolidDisc(gui, Vector3.forward, radius);
            Handles.color = Color.black;
            Handles.DrawWireDisc(gui, Vector3.forward, radius);
            GUI.Label(new Rect(gui.x + radius + 2f, gui.y - 9f, 30f, 18f), (index + 1).ToString(), LabelStyle(color));
        }

        /// <summary>
        /// 화면 판의 마우스를 처리한다. 고르기 중이면 요소 메뉴를 띄우고, 아니면 점 끌기와 빈 곳 클릭으로 위치를 옮긴다.
        /// window, area, effects, changed와 지금 마우스 이벤트를 사용하며, 효과의 요소나 위치를 바꾼다.
        /// </summary>
        private void HandleMouse(EditorWindow window, Rect area, IReadOnlyList<FxEffect> effects, Action changed)
        {
            Event e = Event.current;
            if (e.type == EventType.MouseUp && _dragIndex >= 0)
            {
                _dragIndex = -1;
                // 끄는 동안 남긴 기록을 한 번의 실행 취소로 묶는다.
                Undo.CollapseUndoOperations(_undoGroup);
                e.Use();
                return;
            }
            if (e.type == EventType.MouseDrag && _dragIndex >= 0 && _dragIndex < effects.Count)
            {
                Record("위치 옮기기");
                MovePoint(effects[_dragIndex], ToViewport(area, e.mousePosition));
                changed();
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown || e.button != 0 || !area.Contains(e.mousePosition)) return;
            Vector2 viewport = ToViewport(area, e.mousePosition);
            if (_pickIndex >= 0 && _pickIndex < effects.Count)
            {
                // 게임이 돌면 요소 자리가 사진과 달라, 멈춘 동안에만 겹친 요소를 고르게 한다.
                if (ShotIsCurrent) ShowElementMenu(effects[_pickIndex], viewport, changed);
                e.Use();
                return;
            }
            _undoGroup = Undo.GetCurrentGroup();
            int grabbed = FindHandle(area, effects, e.mousePosition);
            if (grabbed >= 0)
            {
                _activeIndex = grabbed;
                _dragIndex = grabbed;
                e.Use();
                window.Repaint();
                return;
            }
            if (_activeIndex < effects.Count && effects[_activeIndex] != null && UsesPoint(effects[_activeIndex]))
            {
                Record("위치 옮기기");
                MovePoint(effects[_activeIndex], viewport);
                _dragIndex = _activeIndex;
                changed();
                e.Use();
            }
        }

        /// <summary>
        /// 클릭한 자리에 겹친 요소들을 위에 그려지는 것부터 메뉴로 띄운다. 고르면 그 요소를 효과에 넣고 클릭한 자리를 효과 위치로 둔다.
        /// effect, viewport(클릭한 화면 비율 위치), changed를 사용하며, 고르면 효과의 요소 경로와 위치를 바꾼다.
        /// </summary>
        private void ShowElementMenu(FxEffect effect, Vector2 viewport, Action changed)
        {
            FxElement.FindAt(viewport, _hits);
            GenericMenu menu = new GenericMenu();
            if (_hits.Count == 0) menu.AddDisabledItem(new GUIContent("이 자리에 고를 수 있는 요소가 없다"));
            HashSet<string> added = new HashSet<string>();
            foreach (FxElement.Hit hit in _hits)
            {
                Transform t = hit.Transform;
                string path = FxElement.PathOf(t);
                if (!added.Add(path)) continue;
                string label = FxElement.CleanName(t.name) + "  (" + path.Replace('/', '›') + ")";
                menu.AddItem(new GUIContent(label), false, () =>
                {
                    Record("요소 고르기");
                    effect.ElementPath = path;
                    effect.ElementPoint = FxElement.TryGetViewportRect(t, out Rect rect)
                        ? new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, viewport.x), Mathf.InverseLerp(rect.yMin, rect.yMax, viewport.y))
                        : new Vector2(0.5f, 0.5f);
                    _pickIndex = -1;
                    changed();
                });
            }
            menu.ShowAsContext();
        }

        /// <summary>
        /// 편집 사본을 바꾸기 전에 실행 취소 기록을 남긴다.
        /// name(실행 취소 메뉴에 보일 이름)과 UndoTarget을 사용하며, 기록을 남긴다.
        /// </summary>
        private void Record(string name)
        {
            if (UndoTarget != null) Undo.RecordObject(UndoTarget, "연출 편집기: " + name);
        }

        /// <summary>
        /// 효과의 위치를 화면 위치로 옮긴다. 요소 안의 자리를 쓰는 효과는 요소 범위 안의 비율로 바꿔 넣는다.
        /// effect와 viewport를 사용하며, 효과의 ScreenPoint나 ElementPoint를 바꾼다.
        /// </summary>
        private static void MovePoint(FxEffect effect, Vector2 viewport)
        {
            if (!PointOnElement(effect))
            {
                effect.ScreenPoint = viewport;
                return;
            }
            Transform target = FxElement.Find(effect.ElementPath);
            if (target == null || !FxElement.TryGetViewportRect(target, out Rect rect)) return;
            effect.ElementPoint = new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, viewport.x), Mathf.InverseLerp(rect.yMin, rect.yMax, viewport.y));
        }

        /// <summary>
        /// 효과의 위치가 지금 화면의 어디인지 구한다.
        /// effect와 target(고른 요소)을 사용하며, 화면 비율 위치를 반환한다.
        /// </summary>
        private static Vector2 PointOf(FxEffect effect, Transform target)
        {
            if (!PointOnElement(effect)) return effect.ScreenPoint;
            return target != null ? FxElement.PointToViewport(target, effect.ElementPoint) : effect.ScreenPoint;
        }

        /// <summary>
        /// 마우스 아래에 있는 위치 점을 찾는다. 위에 그려진 뒤쪽 상자부터 본다.
        /// area, effects, mouse를 사용하며, 찾은 효과 상자 번호를 반환한다. 없으면 -1을 반환한다.
        /// </summary>
        private static int FindHandle(Rect area, IReadOnlyList<FxEffect> effects, Vector2 mouse)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                FxEffect effect = effects[i];
                if (effect == null || !UsesPoint(effect)) continue;
                Vector2 gui = ToGui(area, PointOf(effect, FxElement.Find(effect.ElementPath)));
                if (Vector2.Distance(gui, mouse) <= GRAB_RADIUS) return i;
            }
            return -1;
        }

        /// <summary>
        /// 화면 비율 위치(왼쪽 아래 0)를 화면 판의 GUI 위치(왼쪽 위 0)로 바꾼다.
        /// area와 viewport를 사용하며, GUI 위치를 반환한다.
        /// </summary>
        private static Vector2 ToGui(Rect area, Vector2 viewport)
        {
            return new Vector2(area.x + viewport.x * area.width, area.y + (1f - viewport.y) * area.height);
        }

        /// <summary>
        /// 화면 비율 사각형을 화면 판의 GUI 사각형으로 바꾼다.
        /// area와 viewport 사각형을 사용하며, GUI 사각형을 반환한다.
        /// </summary>
        private static Rect ToGui(Rect area, Rect viewport)
        {
            Vector2 a = ToGui(area, viewport.min);
            Vector2 b = ToGui(area, viewport.max);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>
        /// 화면 판의 GUI 위치를 화면 비율 위치로 바꾼다. 판 밖은 가장자리로 자른다.
        /// area와 gui를 사용하며, 화면 비율 위치를 반환한다.
        /// </summary>
        private static Vector2 ToViewport(Rect area, Vector2 gui)
        {
            return new Vector2(Mathf.Clamp01((gui.x - area.x) / area.width), Mathf.Clamp01(1f - (gui.y - area.y) / area.height));
        }

        /// <summary>
        /// 사각형 테두리를 그린다.
        /// box, color, width를 사용하며, 화면 판 위에 그린다.
        /// </summary>
        private static void DrawOutline(Rect box, Color color, float width)
        {
            EditorGUI.DrawRect(new Rect(box.xMin, box.yMin, box.width, width), color);
            EditorGUI.DrawRect(new Rect(box.xMin, box.yMax - width, box.width, width), color);
            EditorGUI.DrawRect(new Rect(box.xMin, box.yMin, width, box.height), color);
            EditorGUI.DrawRect(new Rect(box.xMax - width, box.yMin, width, box.height), color);
        }

        /// <summary>
        /// 화면 판 표시 글씨 모양을 만든다.
        /// color를 사용하며, 굵은 작은 글씨 모양을 반환한다.
        /// </summary>
        private static GUIStyle LabelStyle(Color color)
        {
            GUIStyle style = new GUIStyle(EditorStyles.miniBoldLabel);
            style.normal.textColor = color;
            return style;
        }
    }
}
