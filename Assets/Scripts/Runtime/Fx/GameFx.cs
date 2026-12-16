using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 게임 코드와 연출 편집기가 연출을 부를 때 쓰는 유일한 입구. 대화 칸 글과 상황 창 글이 바뀐 것을 받아 그 줄의 연출을 재생하고,
    /// 편집기의 미리보기를 재생한다. 실제 재생은 처음 쓰일 때 만드는 FxPlayer가 맡는다.
    /// </summary>
    public static class GameFx
    {
        private static string _message = "";
        private static string _situation = "";

        /// <summary>화면에 새 줄이 뜰 때마다 그 줄의 열쇠(원래 글의 첫 줄)로 알린다. 연출 편집기가 따라가기와 멈춤에 쓴다</summary>
        public static event Action<string> LineShown;

        /// <summary>마지막으로 화면에 뜬 줄의 열쇠(원래 글의 첫 줄)</summary>
        public static string CurrentLine { get; private set; } = "";
        /// <summary>편집기 미리보기가 아직 재생 중인지</summary>
        public static bool PreviewRunning => FxPlayer.HasInstance && FxPlayer.Instance.PreviewRunning;
        /// <summary>편집기 미리보기가 끝 모습을 남긴 채 멈추기를 기다리는 효과까지 포함해 남아 있는지</summary>
        public static bool PreviewHolding => FxPlayer.HasInstance && FxPlayer.Instance.PreviewHolding;

        /// <summary>
        /// 대화 칸 글이나 상황 창 글이 바뀐 것을 알린다. 앞 줄의 "다음 줄까지" 효과를 내보내고, 새로 뜬 줄의 연출을 재생한다.
        /// message(대화 칸의 원래 글), situation(열린 상황 창의 원래 글, 닫혀 있으면 빈 글)을 사용하며, 재생 상태와 CurrentLine을 바꾼다.
        /// </summary>
        public static void NoteLine(string message, string situation)
        {
            if (!Application.isPlaying) return;
            message = message != null ? message.Trim() : "";
            situation = situation != null ? situation.Trim() : "";
            bool messageChanged = message != _message;
            bool situationChanged = situation != _situation;
            if (!messageChanged && !situationChanged) return;
            _message = message;
            _situation = situation;
            // 대화 칸과 상황 창이 다 닫히면 지금 떠 있는 줄이 없다.
            if (message.Length == 0 && situation.Length == 0) CurrentLine = "";
            FxPlayer player = FxPlayer.Instance;
            // 두 칸 중 하나만 닫히면 남은 칸의 줄이 다시 지금 줄이 되고, 그 줄의 "다음 줄까지" 효과는 남긴다.
            string remaining = null;
            if (!messageChanged && situation.Length == 0 && message.Length > 0) remaining = LineKey(message);
            else if (!situationChanged && message.Length == 0 && situation.Length > 0) remaining = LineKey(situation);
            if (remaining != null)
            {
                CurrentLine = remaining;
                player.ReleaseLine(remaining);
                LineShown?.Invoke(remaining);
                return;
            }
            player.ReleaseLine(null);
            if (messageChanged && message.Length > 0) ShowLine(player, LineKey(message));
            if (situationChanged && situation.Length > 0) ShowLine(player, LineKey(situation));
        }

        /// <summary>
        /// 효과가 기준으로 쓰는 게임 카메라를 찾는다. MainCamera 태그 카메라를 쓰고, 태그가 없는 씬이면 화면에 바로 그리는 켜진 기본 카메라 중 가장 나중에 그리는 것을 쓴다.
        /// 씬의 카메라를 사용하며, 찾은 카메라를 반환하고 없으면 null을 반환한다.
        /// </summary>
        public static Camera WorldCamera()
        {
            Camera main = Camera.main;
            if (main != null) return main;
            Camera best = null;
            foreach (Camera cam in Camera.allCameras)
            {
                if (cam.cameraType != CameraType.Game || cam.targetTexture != null) continue;
                UnityEngine.Rendering.Universal.UniversalAdditionalCameraData data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (data != null && data.renderType != UnityEngine.Rendering.Universal.CameraRenderType.Base) continue;
                if (best == null || cam.depth > best.depth) best = cam;
            }
            return best;
        }

        /// <summary>
        /// 화면 글에서 연출을 찾을 열쇠를 뽑는다. 첫 줄만 쓰므로 답 끝에 붙는 "문이 열렸다" 같은 덧글이 붙어도 같은 열쇠가 된다.
        /// text(화면에 뜬 원래 글)를 사용하며, 앞뒤 공백을 뺀 첫 줄을 반환한다. 글이 비면 빈 글을 반환한다.
        /// </summary>
        public static string LineKey(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            foreach (string piece in text.Split('\n'))
            {
                string line = piece.Trim();
                if (line.Length > 0) return line;
            }
            return "";
        }

        /// <summary>
        /// 편집기 미리보기로 효과들을 처음부터 재생한다. 넘겨받은 효과를 그대로 참조하므로 재생 중에 바꾼 값이 바로 보인다.
        /// effects를 사용하며, 앞 미리보기를 멈추고 새 미리보기를 시작한다.
        /// </summary>
        public static void Preview(IReadOnlyList<FxEffect> effects)
        {
            Preview(effects, 0f, CurrentLine);
        }

        /// <summary>
        /// 편집기 미리보기를 정한 시각부터 재생한다. 시간 줄을 눌러 그 순간부터 다시 볼 때 쓴다.
        /// effects, startAt(초), line(미리 보는 줄)을 사용하며, 앞 미리보기를 지우고 미리보기 재생 목록을 채운다.
        /// </summary>
        public static void Preview(IReadOnlyList<FxEffect> effects, float startAt, string line)
        {
            if (!Application.isPlaying) return;
            FxPlayer.Instance.PlayPreview(effects, startAt, line);
        }

        /// <summary>
        /// 이번 프레임이 다 그려진 뒤 게임 화면을 찍어 넘긴다. 연출 편집기가 당길 곳이나 초점 자리를 고를 때 쓴다.
        /// done을 사용하며, Play 중이 아니면 아무것도 하지 않는다. 찍은 텍스처는 받은 쪽이 지운다.
        /// </summary>
        public static void CaptureScreen(Action<Texture2D> done)
        {
            if (!Application.isPlaying) return;
            FxPlayer.Instance.CaptureScreen(done);
        }

        /// <summary>
        /// 편집기 미리보기를 멈춘다.
        /// 입력값은 없으며, 미리보기 재생을 지운다.
        /// </summary>
        public static void StopPreview()
        {
            if (FxPlayer.HasInstance) FxPlayer.Instance.StopPreview();
        }

        /// <summary>
        /// Play를 새로 시작할 때 지난 Play에서 남은 줄 기록을 지운다.
        /// 입력값은 없으며, 줄 기록과 CurrentLine을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            ForgetLine();
        }

        /// <summary>
        /// 지금까지 뜬 줄 기록을 지운다. 씬이 바뀌면 새 씬의 첫 줄이 앞 씬의 마지막 줄과 같아도 연출이 재생되게 한다.
        /// 입력값은 없으며, 줄 기록과 CurrentLine을 비운다.
        /// </summary>
        public static void ForgetLine()
        {
            _message = "";
            _situation = "";
            CurrentLine = "";
        }

        /// <summary>
        /// 새로 뜬 줄을 기록하고 연출을 재생한 뒤 알린다.
        /// player와 line을 사용하며, CurrentLine을 바꾸고 LineShown을 부른다.
        /// </summary>
        private static void ShowLine(FxPlayer player, string line)
        {
            CurrentLine = line;
            player.PlayLine(line);
            LineShown?.Invoke(line);
        }
    }
}
