using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 인트로의 장면을 그림 파일 없이 도형으로 그린다. 장면 번호와 그 장면에서 흐른 시간만으로 화면이 정해진다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class StreetIntroSketch : MaskableGraphic
    {
        /// <summary>아무 장면도 그리지 않을 때의 장면 번호</summary>
        public const int NO_CUT = -1;

        private const float WIDTH = 1920f;
        private const float HEIGHT = 1080f;
        private const float LYING_ANGLE = -90f;
        private const float FLY_HEADING = -17.2f;
        private const float FACE_ANGLE = -84f;
        private const float SHADOW_LEAN = 12f;
        private const float SHADOW_GROW = 0f;

        private static readonly Vector2 CENTER = new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f);
        private static readonly Vector2 LYING_SHIFT = new Vector2(-260f, 0f);
        private static readonly float[] RUN_PIECES = { 1.6f, 1.2f, 0.9f, 0.7f, 0.6f };
        private static readonly float[] SLAMS = { 0.25f, 0.75f, 1.17f, 1.75f, 2.17f, 2.5f, 3f, 3.33f, 3.67f };
        private static readonly float[] BURST_PIECES = { 0.4f, 0.36f, 0.32f, 0.3f, 0.27f, 0.25f, 0.22f, 0.2f, 0.14f, 0.14f };
        private static readonly Vector2[] GRIP_ROOT = { new Vector2(-0.74f, -0.95f), new Vector2(-0.29f, -1.01f), new Vector2(0f, -1.05f), new Vector2(0.29f, -1.01f), new Vector2(0.74f, -0.95f) };
        private static readonly Vector2[] GRIP_BEND = { new Vector2(-1.1f, -0.23f), new Vector2(-0.56f, 0.05f), new Vector2(-0.02f, 0.2f), new Vector2(0.54f, 0.05f), new Vector2(1.1f, -0.23f) };
        private static readonly Vector2[] GRIP_TIP = { new Vector2(-0.96f, 0.35f), new Vector2(-0.56f, 0.83f), new Vector2(-0.03f, 1f), new Vector2(0.53f, 0.85f), new Vector2(0.95f, 0.38f) };
        private static readonly float[] OOZE_X = { -160f, -60f, 40f, 128f };
        private static readonly float[] OOZE_LENGTH = { 300f, 428f, 236f, 372f };
        private static readonly float[] OOZE_WIDTH = { 24f, 32f, 20f, 28f };
        private static readonly float[] HAND_OPEN = { -160f, -118f, -92f, -68f, -42f };
        private static readonly float[] HAND_CLOSED = { -128f, -106f, -92f, -80f, -66f };
        private static readonly float[] HAND_REACH = { 400f, 560f, 600f, 560f, 470f };
        private static readonly float[] STEP_TIMES = { 0.05f, 0.37f, 0.68f, 0.97f, 1.24f, 1.49f, 1.72f, 1.94f, 2.15f, 2.35f, 2.54f };
        private static readonly Vector2[] SPLATS = { new Vector2(300f, 260f), new Vector2(1620f, 330f), new Vector2(520f, 760f), new Vector2(1440f, 820f), new Vector2(1180f, 170f), new Vector2(760f, 300f), new Vector2(1700f, 640f) };
        private static readonly Vector2[] SMEAR_FROM = { new Vector2(620f, 430f), new Vector2(1340f, 380f), new Vector2(960f, 330f) };
        private static readonly Vector2[] SMEAR_TO = { new Vector2(770f, 1500f), new Vector2(1160f, 1560f), new Vector2(990f, 1640f) };
        private static readonly float[] SOLE_WIDTH = { 0.24f, 0.6f, 0.7f, 0.66f, 0.56f, 0.52f, 0.62f, 0.8f, 0.94f, 1f, 0.93f, 0.72f, 0.2f };
        private static readonly float[] FLICKERS = { 0.3f, 0.6f, 0.95f };
        private static readonly Vector2 PRESS_AT = new Vector2(960f, 600f);
        private static readonly Vector2 FLY_FROM = new Vector2(-300f, 900f);
        private static readonly Vector2 FLY_TO = new Vector2(1250f, 420f);
        private static readonly Vector2 EYE_FLY = new Vector2(250f, -120f);
        private static readonly Vector2 EYE_AT = new Vector2(960f, 390f);
        private static readonly Vector2 BULB = new Vector2(960f, 552f);
        private static readonly Color32 NIGHT = new Color32(7, 8, 11, 255);
        private static readonly Color32 HOT = new Color32(255, 226, 150, 255);
        private static readonly Color32 BLOOD = new Color32(132, 10, 14, 255);
        private static readonly Color32 BLOOD_WET = new Color32(190, 30, 28, 255);
        private static readonly Color32 WALL = new Color32(34, 38, 47, 255);
        private static readonly Color32 IRIS_DIM = new Color32(30, 25, 25, 255);
        private static readonly Color32 SCLERA = new Color32(60, 66, 80, 255);
        private static readonly Color32 BLACK = new Color32(0, 0, 0, 255);
        private static readonly Color32 DARK = new Color32(9, 10, 14, 255);
        private static readonly Color32 SHADE = new Color32(17, 19, 25, 255);
        private static readonly Color32 CONCRETE = new Color32(38, 41, 50, 255);
        private static readonly Color32 SKY = new Color32(86, 94, 112, 255);
        private static readonly Color32 SKY_DIM = new Color32(48, 54, 68, 255);
        private static readonly Color32 WET = new Color32(58, 64, 78, 255);
        private static readonly Color32 RIM = new Color32(70, 74, 88, 255);
        private static readonly Color32 LAMP = new Color32(255, 186, 92, 255);
        private static readonly Color32 TUBE = new Color32(196, 214, 208, 255);
        private static readonly Color32 PALE = new Color32(240, 238, 230, 255);
        private static readonly Color32 BRASS = new Color32(150, 138, 108, 255);
        private static readonly Color32 BRASS_DARK = new Color32(62, 56, 46, 255);
        private static readonly Color32 RED_DARK = new Color32(64, 8, 12, 255);
        private static readonly Color32 SKIN = new Color32(170, 172, 178, 255);
        private static readonly Color32 SKIN_SHADE = new Color32(100, 104, 118, 255);
        private static readonly Color32 HAIR = new Color32(14, 13, 16, 255);
        private static readonly Color32 LIP = new Color32(118, 98, 106, 255);
        private static readonly Color32 IRIS = new Color32(58, 44, 36, 255);

        private VertexHelper _mesh;
        private int _cut = NO_CUT;
        private float _seconds;
        private Vector2 _viewOffset;
        private Vector2 _viewPivot = new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f);
        private float _viewAngle;
        private float _viewScale = 1f;
        private float _inflate;
        private float _zoom = 1f;
        private Vector2 _zoomAt = new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f);

        /// <summary>
        /// 그릴 장면과 시각을 바꾼다.
        /// cut(장면 순서, 0부터)과 seconds(그 장면에서 흐른 시간)를 사용하며, 바뀌었으면 그림을 다시 그리게 한다.
        /// </summary>
        public void Show(int cut, float seconds)
        {
            if (cut == _cut && Mathf.Approximately(seconds, _seconds)) return;
            _cut = cut;
            _seconds = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _mesh = vh;
            _inflate = 0f;
            SetView(Vector2.zero, 0f, 1f, CENTER);
            SetZoom(1f, CENTER);
            float t = _seconds;
            switch (_cut)
            {
                case 0: DrawBulb(t); break;
                case 1: DrawLyingView(t + 1f); break;
                case 2: DrawCrush(t); break;
                case 3: DrawSmear(t); break;
                case 4: DrawWallWash(t); break;
                case 5: DrawBrokenBulb(t); break;
                case 6: DrawFootprints(t); break;
                case 7: DrawBurst(t); break;
                case 8: DrawStill(t); break;
                case 9: DrawEyeReveal(t); break;
                case 10: Backdrop(BLACK); break;
                case 11: Backdrop(BLACK); break;
            }
        }

        /// <summary>
        /// 빗속에서 켜져 있는 전구 하나를 아주 가까이서 그린다. 어두운 가운데가 눈동자처럼 이리저리 보다가 이쪽을 똑바로 보고, 그림자가 드리우는 순간 화면이 눈동자로 확 다가가며 눈동자가 위를 보고 움츠러든다.
        /// t(시각)를 사용하며, 어두운 바탕, 전구의 빛, 위에서 드리우는 그림자, 비를 그림에 더한다.
        /// </summary>
        private void DrawBulb(float t)
        {
            const float RADIUS = 300f;
            const float SHADOW = 1.75f;
            bool shadowed = t >= SHADOW;
            Vector2 gaze = Vector2.zero;
            if (shadowed) gaze = new Vector2(0f, -78f) + Jolt(t, 6f);
            else if (t >= 0.45f && t < 0.85f) gaze = new Vector2(-64f, 14f);
            else if (t >= 0.85f && t < 1.25f) gaze = new Vector2(70f, -10f);
            Backdrop(NIGHT);
            SetView(Vector2.zero, 0f, shadowed ? 1.6f + (t - SHADOW) * 0.25f : 1f + t * 0.04f, BULB);
            DrawBulbLight(BULB, RADIUS, shadowed ? 0.72f : 1f, gaze, shadowed ? 0.17f : (t >= 1.25f ? 0.36f : 0.3f), 0f, 0f);
            if (shadowed)
            {
                // 그림자는 전구의 위쪽부터 덮으며 내려온다.
                float fall = Ease(Mathf.Clamp01((t - SHADOW) / 0.3f));
                float edge = BULB.y - 400f + 220f * fall;
                Box(BULB.x - 700f, BULB.y - 700f, 1400f, edge - BULB.y + 700f, Tint(BLACK, 235));
                Box(BULB.x - 700f, edge, 1400f, 200f, Tint(BLACK, 235), Tint(BLACK, 0));
            }
            SetView(Vector2.zero, 0f, 1f, CENTER);
            DrawRain(t, 110, 70);
        }

        /// <summary>
        /// 눈처럼 보이는 전구의 빛을 그린다.
        /// center(가운데 자리), radius(유리의 반지름), power(밝기, 0~1), gaze(눈동자가 보는 쪽으로 옮겨진 거리), pupil(눈동자의 크기, 반지름에 대한 비율), crack(유리에 금이 간 정도, 0~1), squash(양옆에서 눌려 찌그러진 정도, 0~1)를 사용하며, 번진 빛, 유리, 안쪽 고리, 눈동자, 금, 유리 테두리를 그림에 더한다.
        /// </summary>
        private void DrawBulbLight(Vector2 center, float radius, float power, Vector2 gaze, float pupil, float crack, float squash)
        {
            const int CRACKS = 9;
            byte full = (byte)(255f * power);
            Vector2 rim = new Vector2(radius * (1f - squash * 0.22f), radius * (1f + squash * 0.1f));
            Vector2 look = center + gaze;
            Glow(center.x, center.y, radius * 3f, radius * 3f, Tint(LAMP, (byte)(96f * power)));
            Blob(center.x, center.y, rim.x, rim.y, 0f, Tint(PALE, full), Tint(HOT, full));
            Blob(look.x, look.y, rim.x * 0.64f, rim.y * 0.64f, 0f, Tint(LAMP, full), Tint(HOT, full));
            Blob(look.x + gaze.x * 0.25f, look.y + gaze.y * 0.25f, radius * pupil, radius * pupil, 0f, Tint(DARK, full), Tint(BRASS_DARK, full));
            Blob(look.x - radius * 0.12f, look.y - radius * 0.14f, radius * 0.05f, radius * 0.04f, 0f, Tint(PALE, full), Tint(PALE, full));
            for (int i = 0; i < CRACKS; i++)
            {
                // 금은 유리 가장자리에서 안쪽으로 하나씩 번진다.
                float grown = Mathf.Clamp01(crack * CRACKS - i);
                if (grown <= 0f) continue;
                float angle = Hash(i + 80) * 360f;
                Vector2 edge = center + Vector2.Scale(Aim(angle), rim);
                Vector2 middle = center + Vector2.Scale(Aim(angle + (Hash(i + 85) - 0.5f) * 40f), rim) * (1f - 0.4f * grown);
                Vector2 end = center + Vector2.Scale(Aim(angle + (Hash(i + 90) - 0.5f) * 80f), rim) * (1f - 0.8f * grown);
                Limb(edge, middle, 18f, 11f, DARK);
                Limb(middle, end, 11f, 3f, DARK);
            }
            if (squash <= 0f) Ring(center, radius + 14f, 5f, Tint(PALE, (byte)(110f * power)));
        }

        /// <summary>
        /// 손 그림자가 전구를 움켜쥐어 터뜨리는 장면을 그린다. 손가락이 하나씩 내려앉고, 쥘수록 유리가 찌그러지며 금이 가고, 터지는 순간부터 피가 사방으로 튄다. 불이 나간 뒤에는 쥔 주먹에서 피가 흘러내리는 것만 남는다.
        /// t(시각)를 사용하며, 전구의 빛 또는 튀고 흘러내리는 피, 쥔 손, 비, 화면에 튄 피를 그림에 더한다. 쥐는 동안과 터진 직후 화면이 떨리고 터지는 순간 손 뒤가 하얘진다.
        /// </summary>
        private void DrawCrush(float t)
        {
            const float RADIUS = 300f;
            const float CLAMPED = 0.75f;
            const float BURST = 1.55f;
            float squeeze = Mathf.Clamp01((t - CLAMPED) / (BURST - CLAMPED));
            float after = t - BURST;
            Vector2 shake = after < 0f ? Jolt(t, 4f + squeeze * 16f) : (after < 0.3f ? Jolt(t, 34f * (1f - after / 0.3f)) : Vector2.zero);
            Backdrop(NIGHT);
            SetView(shake, 0f, 1.06f + squeeze * 0.1f + Mathf.Max(0f, after) * 0.03f, CENTER);
            if (after < 0f)
            {
                // 쥐는 힘이 세질수록 불빛이 꺼질 듯 흔들리고, 눈동자는 위를 본 채 떨며 작아진다.
                bool dip = squeeze > 0f && Hash(Mathf.FloorToInt(t * 12f) + 70) > 0.45f;
                DrawBulbLight(BULB, RADIUS, dip ? 0.5f : 1f, new Vector2(0f, -78f) + Jolt(t, 6f + squeeze * 10f), 0.17f - squeeze * 0.06f, squeeze, squeeze);
            }
            else
            {
                // 번쩍이는 빛은 손과 피의 뒤에 두어 첫 순간부터 피가 보이게 한다.
                Glow(BULB.x, BULB.y, 1100f, 900f, Tint(SKY, 90));
                if (after < 0.17f) Box(-200f, -200f, 2320f, 1480f, Tint(PALE, (byte)(after < 0.09f ? 240 : 90)));
                DrawSpray(after);
                DrawOoze(after);
            }
            DrawGrip(BULB, RADIUS * (1f - squeeze * 0.16f), after < 0f ? 0f : Ease(Mathf.Clamp01(after / 0.16f)), t);
            if (after >= 0f) DrawSeams(after);
            SetView(Vector2.zero, 0f, 1f, CENTER);
            DrawRain(t, 110, 70);
            if (after >= 0f) DrawSplat(after);
        }

        /// <summary>
        /// 터진 직후 쥔 손에서 사방으로 뻗어 나가는 핏줄기와 방울을 그린다.
        /// after(터진 뒤 흐른 시간)를 사용하며, 바깥으로 밀려나며 가늘어지는 핏줄기와 그 끝의 방울을 그림에 더한다. 잠깐 뒤에는 아무것도 그리지 않는다.
        /// </summary>
        private void DrawSpray(float after)
        {
            const float LIFE = 0.5f;
            const int RAYS = 26;
            if (after >= LIFE) return;
            float reach = after / LIFE;
            byte alpha = (byte)(255f * (1f - reach * reach));
            for (int i = 0; i < RAYS; i++)
            {
                Vector2 direction = Aim(i * 360f / RAYS + Hash(i + 700) * 18f);
                float near = 170f + reach * 620f * (0.5f + Hash(i + 710));
                float far = near + 130f + Hash(i + 720) * 330f;
                float size = 9f + Hash(i + 730) * 17f;
                Vector2 tip = BULB + direction * far;
                Limb(BULB + direction * near, tip, 5f, size * 1.8f, Tint(BLOOD, alpha));
                Blob(tip.x, tip.y, size * 1.3f, size, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, Tint(BLOOD_WET, alpha), Tint(BLOOD, alpha));
            }
        }

        /// <summary>
        /// 위에서 둥근 것을 움켜쥐는 손의 그림자를 그린다. 벌리고 있던 손가락이 하나씩 내려앉는다.
        /// center(쥔 것의 가운데 자리), radius(쥔 것의 반지름), curl(주먹을 쥔 정도, 0~1), t(손가락이 내려앉기 시작한 뒤 흐른 시간)를 사용하며, 손목, 손바닥, 다섯 손가락을 그림에 더한다.
        /// </summary>
        private void DrawGrip(Vector2 center, float radius, float curl, float t)
        {
            float width = radius * 0.29f;
            Box(center.x - radius * 0.8f, center.y - radius * 1.5f - 1400f, radius * 1.66f, 1400f, BLACK);
            Blob(center.x + 12f, center.y - radius * 1.47f, radius, radius * 0.62f, 0f, BLACK, BLACK);

            // 주먹을 쥐면 손가락이 안으로 말리고 가운데가 메워진다.
            if (curl > 0f) Blob(center.x, center.y - radius * 0.1f, radius * Mathf.Lerp(0.2f, 1.02f, curl), radius * Mathf.Lerp(0.2f, 0.9f, curl), 0f, BLACK, BLACK);
            for (int i = 0; i < GRIP_TIP.Length; i++)
            {
                float land = Ease(Mathf.Clamp01((t - 0.08f - i * 0.13f) / 0.14f));
                Vector2 lifted = new Vector2(0f, -radius * 0.4f);
                Vector2 root = center + GRIP_ROOT[i] * radius;
                Vector2 bend = Vector2.Lerp(center + GRIP_BEND[i] * radius * 1.45f + lifted, center + GRIP_BEND[i] * radius * (1f - curl * 0.2f), land);
                Vector2 tip = Vector2.Lerp(center + GRIP_TIP[i] * radius * 1.75f + lifted, center + GRIP_TIP[i] * radius * (1f - curl * 0.5f), land);
                Limb(root, bend, width, width, BLACK);
                Limb(bend, tip, width, width * 0.9f, BLACK);
                Blob(bend.x, bend.y, width * 0.5f, width * 0.5f, 0f, BLACK, BLACK);
                Blob(tip.x, tip.y, width * 0.48f, width * 0.48f, 0f, BLACK, BLACK);
            }
        }

        /// <summary>
        /// 쥔 손 아래로 빛이 걸쭉하게 흘러내려 바닥에 고이는 모습을 그린다.
        /// after(터진 뒤 흐른 시간)를 사용하며, 네 줄기의 빛과 그 끝의 방울, 바닥에 고인 빛을 그림에 더한다.
        /// </summary>
        private void DrawOoze(float after)
        {
            float top = BULB.y + 150f;
            for (int i = 0; i < OOZE_X.Length; i++)
            {
                float length = Mathf.Min(OOZE_LENGTH[i], Mathf.Max(0f, after - i * 0.07f) * (520f + i * 60f));
                if (length <= 0f) continue;
                float x = BULB.x + OOZE_X[i];
                float width = OOZE_WIDTH[i];
                Vector2 middle = new Vector2(x + 6f, top + length * 0.5f);
                Vector2 end = new Vector2(x - 2f, top + length);
                    Limb(new Vector2(x, top), middle, width, width * 0.8f, BLOOD);
                Limb(middle, end, width * 0.8f, width * 0.7f, BLOOD);
                Blob(end.x, end.y, width * 0.95f, width * 1.4f, 0f, BLOOD_WET, BLOOD);
            }

            float pool = Mathf.Clamp01((after - 0.5f) / 0.5f);
            if (pool <= 0f) return;
            Blob(BULB.x, 1060f, 470f * pool, 30f * pool, 0f, BLOOD_WET, BLOOD);
        }

        /// <summary>
        /// 쥔 주먹의 손가락 사이로 새어 나오는 빛의 줄을 그린다.
        /// after(터진 뒤 흐른 시간)를 사용하며, 손가락 사이의 밝은 선 넷을 그림에 더한다.
        /// </summary>
        private void DrawSeams(float after)
        {
            Color32 seam = Tint(BLOOD, (byte)(235f * Mathf.Clamp01(after / 0.1f)));
            for (int i = 0; i < OOZE_X.Length; i++)
            {
                float x = BULB.x + OOZE_X[i] + 12f;
                Vector2 knuckle = new Vector2(x + 14f, BULB.y + 40f);
                Limb(new Vector2(x, BULB.y - 190f), knuckle, 9f, 11f, seam);
                Limb(knuckle, new Vector2(x + 4f, BULB.y + 210f), 11f, 13f, seam);
            }
        }

        /// <summary>
        /// 둥근 구멍만 남기고 화면을 검게 가린다.
        /// center(구멍의 가운데 자리)와 radius(구멍의 반지름)를 사용하며, 구멍 둘레에서 화면 밖까지 이어지는 검은 띠를 그림에 더한다.
        /// </summary>
        private void DrawIris(Vector2 center, float radius)
        {
            const int SEGMENTS = 48;
            const float FAR = 2600f;
            const float SOFT = 60f;
            Color32 clear = Tint(BLACK, 0);
            for (int i = 0; i < SEGMENTS; i++)
            {
                Vector2 from = Aim(i * 360f / SEGMENTS);
                Vector2 to = Aim((i + 1) * 360f / SEGMENTS);
                Quad(center + from * radius, center + to * radius, center + to * (radius + SOFT), center + from * (radius + SOFT), clear, clear, BLACK, BLACK);
                Quad(center + from * (radius + SOFT), center + to * (radius + SOFT), center + to * FAR, center + from * FAR, BLACK);
            }
        }

        /// <summary>
        /// 그리는 것 전체를 줄이거나 키우고, 화면 가운데에 그린 것이 놓일 자리를 정한다. 장면이 스스로 정한 화면 변환 위에 한 번 더 적용된다.
        /// scale(배율)과 at(화면 가운데가 놓일 자리)을 사용하며, _zoom과 _zoomAt을 바꾼다.
        /// </summary>
        private void SetZoom(float scale, Vector2 at)
        {
            _zoom = scale;
            _zoomAt = at;
        }

        /// <summary>
        /// 터질 때 화면에 튄 자국들이 천천히 흘러내리는 모습을 그린다.
        /// after(터진 뒤 흐른 시간)와 SPLATS(튄 자리)를 사용하며, 자리마다 튄 자국 하나씩을 그림에 더한다.
        /// </summary>
        private void DrawSplat(float after)
        {
            for (int i = 0; i < SPLATS.Length; i++) DrawSplatMark(SPLATS[i], i, after);
        }

        /// <summary>
        /// 화면에 튄 자국 하나를 그린다. 자국은 전구에서 멀어지는 쪽으로 길게 번진 채 그 자리에 붙어 있고, 아래로 가는 줄기만 흘러내린다.
        /// at(튄 자리), seed(모양을 정하는 번호), age(튄 뒤 흐른 시간, 0보다 작으면 그리지 않음)를 사용하며, 날아온 자국, 덩이, 곁에 튄 방울, 흘러내리는 줄기를 그림에 더한다.
        /// </summary>
        private void DrawSplatMark(Vector2 at, int seed, float age)
        {
            if (age < 0f) return;
            Vector2 away = (at - BULB).normalized;
            float heading = Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg;
            float size = 34f + Hash(seed + 240) * 50f;
            Limb(at - away * size * 2.8f, at, size * 0.12f, size * 1.3f, BLOOD);
            for (int run = 0; run < 2; run++)
            {
                float length = Mathf.Max(0f, age - 0.2f - run * 0.25f) * (110f + Hash(seed * 3 + run + 250) * 260f);
                if (length <= 0f) continue;
                Vector2 top = at + new Vector2((run - 0.5f) * size * 0.9f, size * 0.4f);
                Limb(top, top + new Vector2(0f, length), size * 0.3f, size * 0.16f, BLOOD);
                Blob(top.x, top.y + length, size * 0.15f, size * 0.24f, 0f, BLOOD_WET, BLOOD);
            }
            Blob(at.x, at.y, size * 1.5f, size, heading, BLOOD_WET, BLOOD);
            for (int drop = 0; drop < 5; drop++)
            {
                Vector2 beside = at + Turn(away, (drop - 2f) * 24f) * size * (1.9f + Hash(seed * 5 + drop + 260) * 2.4f);
                Blob(beside.x, beside.y, size * (0.12f + Hash(seed * 5 + drop + 265) * 0.24f), size * 0.13f, heading + (drop - 2f) * 24f, BLOOD_WET, BLOOD);
            }
        }

        /// <summary>
        /// 손가락을 위로 뻗은 손의 그림자를 그린다.
        /// palm(손바닥 가운데 자리), open(손가락을 벌린 정도, 0~1), scale(크기)을 사용하며, 손목, 손바닥, 다섯 손가락을 그림에 더한다.
        /// </summary>
        private void DrawHandShape(Vector2 palm, float open, float scale)
        {
            Limb(palm + new Vector2(30f, 1300f) * scale, palm + new Vector2(0f, 120f) * scale, 270f * scale, 310f * scale, BLACK);
            Blob(palm.x, palm.y, 300f * scale, 270f * scale, 0f, BLACK, BLACK);
            for (int i = 0; i < HAND_OPEN.Length; i++)
            {
                Vector2 direction = Aim(Mathf.Lerp(HAND_CLOSED[i], HAND_OPEN[i], open));
                Vector2 tip = palm + direction * HAND_REACH[i] * Mathf.Lerp(0.72f, 1f, open) * scale;
                Limb(palm + direction * 210f * scale, tip, 112f * scale, 92f * scale, BLACK);
                Blob(tip.x, tip.y, 47f * scale, 47f * scale, 0f, BLACK, BLACK);
            }
        }

        /// <summary>
        /// 어두운 벽 한가운데에만 차가운 불빛이 닿은 모습을 그리고, 그 뒤에 그리는 것들의 화면 변환을 정한다.
        /// shake(화면의 어긋남), scale(배율), pivot(다가가는 기준 자리)을 사용하며, 벽의 바탕, 불빛, 세로 이음매를 그림에 더하고 화면 변환을 바꾼다.
        /// </summary>
        private void DrawWall(Vector2 shake, float scale, Vector2 pivot)
        {
            Backdrop(WALL);
            SetView(shake, 0f, scale, pivot);
            Glow(960f, 520f, 1150f, 800f, Tint(TUBE, 96));
            for (int i = 0; i < 11; i++) Box(i * 230f - 250f, -500f, 5f, 2400f, Tint(DARK, 110));
        }

        /// <summary>
        /// 피 묻은 손을 벽에 문질러 닦는 장면을 그린다. 자리를 바꿔 세 번 문지르고 그때마다 화면이 그 자리로 다가간다. 마지막에는 주먹을 치켜들었다가 주먹의 옆면으로 벽을 내려찍는다.
        /// t(시각)와 SMEAR_FROM, SMEAR_TO(문지르기마다의 시작과 끝 자리), PRESS_AT(내려찍는 자리)을 사용하며, 벽, 묻은 자국, 손과 주먹을 그림에 더한다. 손이 닿는 순간마다 화면이 흔들리고, 주먹을 들 때 물러났다가 내려찍는 순간 위아래로 크게 튕긴다.
        /// </summary>
        private void DrawSmear(float t)
        {
            const float SCALE = 0.8f;
            const float STROKE = 0.5f;
            const float LAND = 0.06f;
            const float SLAM = 1.92f;
            const float KICK = 0.45f;
            int strokes = SMEAR_FROM.Length;
            bool wiping = t < strokes * STROKE;
            int current = Mathf.Min(strokes - 1, Mathf.FloorToInt(t / STROKE));
            float local = t - current * STROKE;
            float raised = t - strokes * STROKE;
            float slammed = t - SLAM;
            Vector2 shake = Vector2.zero;
            float scale = 1f + current * 0.16f;
            if (wiping && local < 0.13f) shake = Jolt(t, 26f);
            if (!wiping && slammed < 0f) scale = Mathf.Lerp(scale, 0.96f, Settle(raised / 0.26f));
            if (slammed >= 0f)
            {
                scale = 1.09f + 0.26f * Mathf.Exp(-slammed / 0.07f) + slammed * 0.02f;
                shake = new Vector2(0f, 105f * Mathf.Exp(-slammed * 9f) * Mathf.Cos(slammed * 38f)) + Jolt(t, 36f * Mathf.Clamp01(1f - slammed / KICK));
            }
            DrawWall(shake, scale, wiping ? SMEAR_FROM[current] + new Vector2(0f, 200f) : PRESS_AT);
            for (int i = 0; i <= current; i++)
            {
                float drag = Ease(Mathf.Clamp01((t - i * STROKE - LAND) / (STROKE - LAND * 2f)));
                DrawSmearMark(SMEAR_FROM[i], Vector2.Lerp(SMEAR_FROM[i], SMEAR_TO[i], drag), SCALE, t - (i + 1) * STROKE, i, 1f);
            }
            if (wiping)
            {
                // 마지막 문지르기에서는 손가락을 오므려 긁어내린다.
                float move = Ease(Mathf.Clamp01((local - LAND) / (STROKE - LAND * 2f)));
                DrawHandShape(Vector2.Lerp(SMEAR_FROM[current], SMEAR_TO[current], move), current == strokes - 1 ? 1f - move * 0.7f : 1f, SCALE);
            }
            else
            {
                if (slammed >= 0f) DrawFistMark(PRESS_AT, 0.5f + 0.5f * Mathf.Clamp01(slammed / 0.09f), 1f, slammed * 0.12f);
                if (slammed >= 0f) DrawSlamSpray(slammed);
                DrawSlamFist(raised, slammed);
            }
            SetView(Vector2.zero, 0f, 1f, CENTER);
            if (wiping && current > 0 && local < 0.09f) Box(0f, 0f, WIDTH, HEIGHT, Tint(BLACK, 150));
        }

        /// <summary>
        /// 내려찍는 주먹의 동작을 그린다. 아래에서 빠르게 끌어올려 뒤로 젖히고, 잠깐 버틴 뒤 팔꿈치를 축으로 휘둘러 내려찍는다. 닿으면 눌린 채 멈칫했다가 한 번 튀어 올라 다시 붙는다.
        /// raised(주먹을 들기 시작한 뒤 흐른 시간), slammed(벽에 닿은 뒤 흐른 시간, 닿기 전에는 0보다 작음), PRESS_AT(내려찍는 자리)을 사용하며, 주먹과 휘두를 때의 잔상을 그림에 더한다.
        /// </summary>
        private void DrawSlamFist(float raised, float slammed)
        {
            const float RISE = 0.24f;
            const float FALL = 0.08f;
            const float HOLD = 0.085f;
            const float REBOUND = 0.22f;
            Vector2 cocked = PRESS_AT + new Vector2(400f, -620f);
            if (slammed < -FALL)
            {
                // 다 올린 뒤에도 멈추지 않고 화면 밖까지 더 젖히며 힘을 모은다.
                float rise = Settle(raised / RISE);
                float gather = Ease(Mathf.Clamp01((raised - RISE * 0.5f) / (RISE * 0.9f)));
                Vector2 lifted = Vector2.Lerp(PRESS_AT + new Vector2(150f, 780f), PRESS_AT + new Vector2(310f, -440f), rise);
                DrawFist(Vector2.Lerp(lifted, cocked, gather), Mathf.Lerp(1f, 1.4f, rise) + gather * 0.1f, Mathf.Lerp(2f, 13f, rise) + gather * 11f, 0f);
                return;
            }
            if (slammed < 0f)
            {
                // 휘두르는 동안은 지나온 길이 주먹 뒤로 길게 끌린다.
                float swing = Mathf.Pow(1f + slammed / FALL, 0.8f);
                Vector2 at = Vector2.Lerp(cocked, PRESS_AT, swing) + new Vector2(60f * Mathf.Sin(swing * Mathf.PI), 0f);
                float size = Mathf.Lerp(1.5f, 1f, swing);
                Vector2 path = at - cocked;
                Vector2 side = Turn(path.normalized, 90f);
                Limb(cocked - path * 0.5f, at, 190f, 330f * size, BLACK);
                for (int i = 0; i < 9 && swing > 0.2f; i++)
                {
                    float apart = (i - 4f) * 62f * size;
                    Limb(at + side * apart * 1.15f - path * (0.9f + Hash(i + 1800) * 0.9f), at + side * apart, 2f, 34f, Tint(BLACK, 190));
                }
                DrawFist(at, size, Mathf.Lerp(24f, -5f, swing), -0.2f);
                return;
            }
            if (slammed < HOLD)
            {
                DrawFist(PRESS_AT + new Vector2(0f, 24f), 1.04f, -6f, 0.17f);
                return;
            }
            float hop = Mathf.Sin(Mathf.Clamp01((slammed - HOLD) / REBOUND) * Mathf.PI);
            DrawFist(PRESS_AT + new Vector2(30f, -84f) * hop, 1f + hop * 0.08f, -4f + hop * 9f, hop * -0.04f);
        }

        /// <summary>
        /// 내려찍는 순간 벽에서 화면 쪽으로 튀어나오는 핏방울을 그린다. 방울은 날아올수록 커지고 화면 밖으로 빠져나간다.
        /// age(벽에 닿은 뒤 흐른 시간)와 PRESS_AT(내려찍는 자리)을 사용하며, 날아가는 방울과 그 꼬리를 그림에 더한다.
        /// </summary>
        private void DrawSlamSpray(float age)
        {
            const float FLIGHT = 0.3f;
            const int DROPS = 46;
            if (age >= FLIGHT) return;
            for (int i = 0; i < DROPS; i++)
            {
                Vector2 direction = Aim(Hash(i + 1900) * 360f);
                float speed = 2600f + Hash(i + 1910) * 5200f;
                float reach = 190f + age * speed;
                float size = (5f + Hash(i + 1920) * 13f) * (1f + age * 7f);
                Vector2 at = PRESS_AT + direction * reach + new Vector2(0f, age * age * 2600f);
                Limb(at - direction * (50f + speed * 0.028f), at, 1f, size * 1.7f, BLOOD);
                Blob(at.x, at.y, size * 1.5f, size, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, BLOOD_WET, BLOOD);
            }
        }

        /// <summary>
        /// 엄지 쪽에서 본, 팔을 세우고 쥔 주먹의 그림자를 그린다. 벽에는 새끼손가락 쪽 옆면이 닿는다.
        /// at(주먹 가운데 자리), scale(크기), angle(팔을 기울인 각도, 0이면 똑바로 섬), flat(눌린 정도, 0보다 작으면 길게 늘어남)을 사용하며, 팔뚝, 손등, 접힌 손가락, 엄지와 그 사이의 옅은 선을 그림에 더한다.
        /// </summary>
        private void DrawFist(Vector2 at, float scale, float angle, float flat)
        {
            Color32 line = Tint(RIM, 190);
            Vector2 right = Turn(new Vector2((1f + flat) * scale, 0f), angle);
            Vector2 down = Turn(new Vector2(0f, (1f - flat) * scale), angle);
            Limb(at + right * 120f + down * 1400f, at + right * 48f + down * 190f, 330f * scale, 205f * scale, BLACK);
            Limb(at + right * 48f + down * 230f, at + right * 62f + down * 40f, 205f * scale, 268f * scale, BLACK);
            DrawJoint(at + right * 40f + down * 10f, 177f * scale);

            // 손등에서 꺾인 집게손가락이 앞으로 접혀 손바닥 안으로 들어간다.
            Limb(at + right * 128f - down * 112f, at - right * 98f - down * 138f, 150f * scale, 128f * scale, BLACK);
            DrawJoint(at + right * 132f - down * 108f, 76f * scale);
            DrawJoint(at - right * 104f - down * 134f, 66f * scale);
            Limb(at - right * 112f - down * 132f, at - right * 132f + down * 44f, 128f * scale, 112f * scale, BLACK);
            DrawJoint(at - right * 130f + down * 46f, 56f * scale);

            // 엄지는 접힌 손가락 위를 비스듬히 누른다.
            Limb(at + right * 104f + down * 150f, at - right * 6f + down * 20f, 118f * scale, 98f * scale, BLACK);
            Limb(at - right * 6f + down * 20f, at - right * 112f - down * 34f, 98f * scale, 82f * scale, BLACK);
            DrawJoint(at - right * 114f - down * 35f, 42f * scale);
            Limb(at + right * 74f - down * 28f, at + right * 16f - down * 34f, 3f * scale, 7f * scale, line);
            Limb(at + right * 16f - down * 34f, at - right * 96f - down * 84f, 7f * scale, 5f * scale, line);
            Limb(at - right * 96f - down * 84f, at - right * 156f - down * 70f, 5f * scale, 2f * scale, line);
            Limb(at - right * 150f, at - right * 92f + down * 16f, 2f * scale, 6f * scale, line);
            Limb(at - right * 92f + down * 16f, at - right * 28f + down * 84f, 6f * scale, 3f * scale, line);
        }

        /// <summary>
        /// 그림자 손의 둥근 마디 하나를 그린다.
        /// at(가운데 자리)과 radius(반지름)를 사용하며, 검은 원을 그림에 더한다.
        /// </summary>
        private void DrawJoint(Vector2 at, float radius)
        {
            Blob(at.x, at.y, radius, radius, 0f, BLACK, BLACK);
        }

        /// <summary>
        /// 처음에 빠르고 끝으로 갈수록 느려지는 움직임의 진행 정도를 구한다.
        /// x(지나간 비율, 0~1 밖의 값은 잘라 냄)를 사용하며, 0~1 사이의 진행 정도를 반환한다.
        /// </summary>
        private static float Settle(float x)
        {
            float left = 1f - Mathf.Clamp01(x);
            return 1f - left * left * left;
        }

        /// <summary>
        /// 주먹으로 내려찍은 자리에서 튄 피를 그린다. 몇 군데로 몰려 길이가 제각각으로 튀고, 씻겨 내려갈수록 자국 아래로 줄기가 길게 흐른다.
        /// at(찍은 자리), spread(튀어 나간 정도, 0~1), strength(진하기, 0~1), melt(씻겨 내려간 정도, 0~1)를 사용하며, 눌린 자국, 몰려 튄 줄기, 멀리 흩어진 방울, 아래로 흐르는 줄기를 그림에 더한다.
        /// </summary>
        private void DrawFistMark(Vector2 at, float spread, float strength, float melt)
        {
            const int SPOKES = 34;
            const int DROPS = 70;
            Color32 wet = Tint(BLOOD_WET, (byte)(255f * strength));
            Color32 dry = Tint(BLOOD, (byte)(255f * strength));
            Color32 run = Tint(BLOOD, (byte)(190f * Mathf.Lerp(strength, 1f, 0.4f)));
            for (int i = 0; i < 7; i++)
            {
                Vector2 lump = at + Aim(i * 51f + Hash(i + 670) * 30f) * (70f + Hash(i + 675) * 80f);
                Blob(lump.x, lump.y, 105f + Hash(i + 680) * 60f, 80f + Hash(i + 685) * 50f, Hash(i + 690) * 180f, dry, dry);
            }
            for (int i = 0; i < SPOKES; i++)
            {
                // 줄기는 다섯 방향으로 몰리고 대부분 짧다.
                float angle = Mathf.Floor(Hash(i + 600) * 5f) * 72f + 20f + (Hash(i + 605) - 0.5f) * 58f;
                float reach = 180f + (60f + Mathf.Pow(Hash(i + 610), 3f) * 760f) * spread;
                float size = 5f + Hash(i + 620) * 13f;
                Vector2 tip = at + Aim(angle) * reach;
                Limb(at + Aim(angle) * 110f, tip, 20f + Hash(i + 630) * 44f, size * 0.6f, dry);
                Blob(tip.x, tip.y, size * 1.5f, size * 0.8f, angle, wet, dry);
            }
            for (int i = 0; i < DROPS; i++)
            {
                float angle = Hash(i + 1700) * 360f;
                float reach = 200f + (60f + Mathf.Pow(Hash(i + 1710), 1.6f) * 820f) * spread;
                float size = 3f + Mathf.Pow(Hash(i + 1720), 3f) * 20f;
                Vector2 drop = at + Aim(angle) * reach;
                Blob(drop.x, drop.y, size * 1.8f, size, angle, wet, dry);
            }
            for (int i = 0; i < 9 && melt > 0f; i++)
            {
                Vector2 top = at + new Vector2((i - 4f) * 52f + (Hash(i + 650) - 0.5f) * 40f, 110f - Mathf.Abs(i - 4f) * 20f);
                float length = melt * (500f + Hash(i + 660) * 1100f);
                Limb(top, top + new Vector2(0f, length), 14f + Hash(i + 665) * 12f, 8f, run);
                Blob(top.x, top.y + length, 9f, 15f, 0f, wet, run);
            }
        }

        /// <summary>
        /// 손이 벽을 한 번 문지르고 간 자리에 묻은 피를 그린다.
        /// from(손이 처음 닿은 자리), to(손이 지금까지 간 자리), scale(손의 크기), since(문지르기가 끝난 뒤 흐른 시간), seed(자국의 모양을 정하는 번호), strength(진하기, 0~1)를 사용하며, 닿을 때 튄 방울, 손바닥이 결을 남기며 끌린 자국, 다섯 손가락이 끌린 자국, 흘러내리는 줄기를 그림에 더한다.
        /// </summary>
        private void DrawSmearMark(Vector2 from, Vector2 to, float scale, float since, int seed, float strength)
        {
            const int GRAIN = 9;
            Color32 wet = Tint(BLOOD_WET, (byte)(255f * strength));
            Color32 dry = Tint(BLOOD, (byte)(255f * strength));
            Color32 thin = Tint(BLOOD, (byte)(120f * strength));
            for (int i = 0; i < 16; i++)
            {
                float angle = Hash(seed * 17 + i + 500) * 360f;
                Vector2 at = from + Aim(angle) * (280f + Hash(seed * 17 + i + 510) * 380f) * scale;
                Blob(at.x, at.y, 9f + Hash(seed * 17 + i + 520) * 22f, 7f, angle, wet, dry);
            }
            Blob(from.x, from.y, 215f * scale, 170f * scale, 0f, dry, thin);
            Limb(from, to, 330f * scale, 230f * scale, thin);
            for (int i = 0; i < GRAIN; i++)
            {
                // 손바닥은 고르게 묻지 않고 굵기와 길이가 다른 결을 남긴다.
                float across = (i - (GRAIN - 1) * 0.5f) * 42f * scale;
                Vector2 start = from + new Vector2(across, (Hash(seed * 11 + i + 470) - 0.7f) * 150f * scale);
                Vector2 end = Vector2.Lerp(start, to + new Vector2(across * 0.8f, 0f), 0.55f + Hash(seed * 11 + i + 475) * 0.45f);
                Limb(start, end, (16f + Hash(seed * 11 + i + 480) * 34f) * scale, 8f * scale, i % 3 == 0 ? wet : dry);
            }
            for (int i = 0; i < HAND_OPEN.Length; i++)
            {
                Vector2 tip = from + Aim(HAND_OPEN[i]) * HAND_REACH[i] * scale;
                Vector2 end = to + tip - from + new Vector2((Hash(seed * 9 + i + 420) - 0.5f) * 70f, 0f);
                Vector2 middle = Vector2.Lerp(tip, end, 0.45f + Hash(seed * 9 + i + 425) * 0.25f);
                float width = (58f + Hash(seed * 9 + i + 430) * 26f) * scale;
                Blob(tip.x, tip.y, width * 0.5f, width * 0.6f, 0f, dry, dry);
                Limb(tip, middle, width, width * 0.6f, dry);
                Limb(middle, end, width * 0.6f, width * 0.2f, thin);
            }
            for (int i = 0; i < 5 && since > 0f; i++)
            {
                Vector2 top = Vector2.Lerp(from, to, 0.12f + i * 0.16f) + new Vector2((Hash(seed * 7 + i + 440) - 0.5f) * 300f, 60f);
                float length = since * (260f + Hash(seed * 7 + i + 460) * 420f);
                Limb(top, top + new Vector2(0f, length), 16f, 9f, dry);
                Blob(top.x, top.y + length, 11f, 17f, 0f, wet, dry);
            }
        }

        /// <summary>
        /// 손이 떠난 벽을 비가 씻어 내리는 장면을 그린다. 문지른 자국과 내려찍은 자국이 줄기져 흘러내리며 옅어진다.
        /// t(시각)를 사용하며, 벽, 옅어지는 자국, 벽을 타고 내리는 물줄기, 비를 그림에 더한다. 화면이 찍은 자리로 천천히 다가간다.
        /// </summary>
        private void DrawWallWash(float t)
        {
            const float SCALE = 0.8f;
            float wash = Mathf.Clamp01(t / 1.5f);
            float strength = 1f - wash * 0.82f;
            DrawWall(Vector2.zero, 1.1f + t * 0.06f, PRESS_AT);
            for (int i = 0; i < SMEAR_FROM.Length; i++) DrawSmearMark(SMEAR_FROM[i], SMEAR_TO[i], SCALE, 2.2f + t - i * 0.5f, i, strength * 0.8f);
            DrawFistMark(PRESS_AT, 1f, strength, 0.1f + wash * 0.9f);
            for (int i = 0; i < 70; i++)
            {
                float x = Hash(i + 1000) * 1920f;
                float y = Mathf.Repeat(Hash(i + 1010) * 1500f + t * (900f + Hash(i + 1020) * 700f), 1500f) - 250f;
                Limb(new Vector2(x, y), new Vector2(x, y + 160f + Hash(i + 1030) * 200f), 5f, 3f, Tint(PALE, (byte)(26f + 54f * wash)));
            }
            SetView(Vector2.zero, 0f, 1f, CENTER);
            DrawRain(t, 150, 90);
        }

        /// <summary>
        /// 줄에 매달린 깨진 전구가 흔들리며 다시 깜빡이는 장면을 그린다. 아래쪽이 깨져 나간 유리 안에 불이 들어올 때마다 눈동자가 보이고, 끝에는 꺼지지 않은 채 이쪽을 본다.
        /// t(시각)와 FLICKERS(불이 잠깐 들어오는 시각)를 사용하며, 식은 어둠, 줄과 소켓, 깜빡이는 빛과 눈동자, 튀는 불똥, 깨진 유리, 비를 그림에 더한다. 끝으로 갈수록 화면이 전구로 다가간다.
        /// </summary>
        private void DrawBrokenBulb(float t)
        {
            const float LENGTH = 800f;
            const float STEADY = 1.25f;
            const float FLASH = 0.12f;
            const float NECK = 262f;
            Vector2 down = Aim(90f + 20f * Mathf.Cos(t * 4.4f) * (1f - t * 0.25f));
            Vector2 hook = new Vector2(960f, -240f);
            Vector2 bulb = hook + down * LENGTH;
            bool steady = t >= STEADY;
            bool lit = steady;
            int flash = 0;
            for (int i = 0; i < FLICKERS.Length; i++)
            {
                if (t < FLICKERS[i] || t >= FLICKERS[i] + FLASH) continue;
                lit = true;
                flash = i + 1;
            }
            Backdrop(NIGHT);
            SetView(lit && !steady ? Jolt(t, 10f) : Vector2.zero, 0f, steady ? 1.35f + (t - STEADY) * 0.7f : 1f, bulb);
            Glow(bulb.x, bulb.y, 1100f, 900f, Tint(SKY, 70));
            if (lit) Glow(bulb.x, bulb.y, 900f, 900f, Tint(LAMP, 120));
            Limb(hook, bulb - down * (NECK + 80f), 12f, 12f, BLACK);
            Limb(bulb - down * (NECK + 110f), bulb - down * (NECK - 40f), 130f, 156f, BLACK);

            // 유리는 불빛 뒤에 두어 눈동자를 가리지 않게 한다.
            DrawJaggedGlass(bulb, down, lit);
            if (lit)
            {
                Vector2 gaze = steady ? Vector2.zero : new Vector2(flash % 2 == 0 ? 44f : -44f, 12f);
                Blob(bulb.x, bulb.y, 158f, 158f, 0f, PALE, HOT);
                Blob(bulb.x + gaze.x, bulb.y + gaze.y, 100f, 100f, 0f, LAMP, HOT);
                Blob(bulb.x + gaze.x * 1.25f, bulb.y + gaze.y * 1.25f, 50f, 50f, 0f, DARK, BRASS_DARK);
                for (int i = 0; i < 9; i++)
                {
                    // 불이 들어와 있는 동안 소켓에서 불똥이 튀어 떨어진다.
                    float age = Mathf.Repeat(t * 3f + Hash(i + 70), 1f) * 0.4f;
                    Vector2 spark = bulb - down * 210f + new Vector2((Hash(i + 74) - 0.5f) * 1500f * age, -300f * age + 2600f * age * age);
                    Limb(spark, spark + new Vector2(0f, 34f), 7f, 2f, Tint(HOT, (byte)(255f * (1f - age / 0.4f))));
                }
            }
            else
            {
                Glow(bulb.x, bulb.y, 90f, 90f, Tint(LAMP, 70));
            }
            SetView(Vector2.zero, 0f, 1f, CENTER);
            DrawRain(t, 110, 70);
        }

        /// <summary>
        /// 아래쪽이 깨져 나간 전구 유리를 그린다. 위쪽은 둥글게 남아 있고 아래 가장자리는 들쭉날쭉하다.
        /// center(전구 가운데 자리), down(전구가 매달린 방향), lit(불이 들어와 있는지)을 사용하며, 비치는 유리와 그 둘레의 밝은 선을 그림에 더한다.
        /// </summary>
        private void DrawJaggedGlass(Vector2 center, Vector2 down, bool lit)
        {
            const float RADIUS = 236f;
            const int COLUMNS = 12;
            Vector2 side = new Vector2(down.y, -down.x);
            Color32 glass = Tint(PALE, (byte)(lit ? 54 : 24));
            Color32 edge = Tint(PALE, (byte)(lit ? 220 : 96));
            Vector2 previousTop = center;
            Vector2 previousBottom = center;
            for (int i = 0; i <= COLUMNS; i++)
            {
                float across = Mathf.Lerp(-1f, 1f, i / (float)COLUMNS);
                float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
                float jag = i % 2 == 0 ? 0.1f + Hash(i + 50) * 0.55f : -0.4f + Hash(i + 50) * 0.3f;
                Vector2 top = center + (side * across - down * dome) * RADIUS;
                Vector2 bottom = center + (side * across + down * Mathf.Clamp(jag, -dome, dome)) * RADIUS;
                if (i > 0)
                {
                    Quad(previousTop, top, bottom, previousBottom, glass);
                    Limb(previousTop, top, 6f, 6f, edge);
                    Limb(previousBottom, bottom, 6f, 6f, edge);
                }
                previousTop = top;
                previousBottom = bottom;
            }
        }

        /// <summary>
        /// 젖은 바닥에 달려 나간 피 발자국이 저 앞에서 하나씩 찍히고 화면이 그것을 뒤쫓는 장면을 그린다. 발은 보이지 않고 자국은 화면 밑으로 빠르게 지나간다. 걸음은 점점 빨라진다.
        /// t(시각)와 STEP_TIMES(자국이 찍히는 시각)를 사용하며, 바닥, 지나가는 불빛, 뒤로 끌리는 물기, 발자국, 마주 오는 비, 앞쪽의 어둠을 그림에 더한다. 화면은 걸음마다 좌우로 기울고 찍힐 때마다 흔들린다.
        /// </summary>
        private void DrawFootprints(float t)
        {
            const float STRIDE = 1.3f;
            const float LEAD = 2.75f;
            const float LAMP_GAP = 3.4f;
            const float LOOP = 5f;
            int latest = -1;
            for (int i = 0; i < STEP_TIMES.Length; i++)
            {
                if (t < STEP_TIMES[i]) break;
                latest = i;
            }
            float since = latest >= 0 ? t - STEP_TIMES[latest] : t;
            float next = latest < STEP_TIMES.Length - 1 ? STEP_TIMES[latest + 1] : STEP_TIMES[latest] + 0.2f;
            float walked = latest + 1f + Mathf.Clamp01(since / (next - (latest >= 0 ? STEP_TIMES[latest] : 0f)));
            float sway = Mathf.Sin(walked * Mathf.PI);
            Vector2 eye = new Vector2(sway * 0.06f, walked * STRIDE - LEAD);
            Backdrop(NIGHT);
            SetView((latest >= 0 && since < 0.1f ? Jolt(t, 24f) : Vector2.zero) + new Vector2(0f, Mathf.Abs(sway) * 44f), sway * 4f, 1.14f, CENTER);

            // 가로등 불빛이 고인 자리를 차례로 지나며 밝아졌다 어두워진다.
            for (int i = 0; i < 3; i++)
            {
                float ahead = Mathf.Repeat(i * LAMP_GAP + 1.4f - eye.y, LAMP_GAP * 3f) - LAMP_GAP * 0.7f;
                DrawGroundOval(new Vector2(0.1f, eye.y + ahead), 0f, 1.7f, 2f, Tint(TUBE, 105), Tint(TUBE, 0), eye);
            }
            for (int i = 0; i < 150; i++)
            {
                // 바닥의 물기는 달리는 만큼 길게 끌린다.
                float ahead = Mathf.Repeat(Hash(i + 1450) * LOOP - eye.y, LOOP);
                Vector2 wet = new Vector2((Hash(i + 1440) - 0.5f) * 5f, eye.y + ahead);
                DrawGroundStroke(wet, wet + new Vector2(0f, 0.25f + Hash(i + 1460) * 0.5f), 0.002f, 0.008f, Tint(i % 5 == 0 ? PALE : SKY, (byte)(i % 5 == 0 ? 85 : 110)), eye);
            }
            for (int i = Mathf.Max(0, latest - 3); i <= latest; i++) DrawRunPrint(i, STRIDE, t - STEP_TIMES[i], eye);
            SetView(Vector2.zero, 0f, 1f, CENTER);
            Box(0f, 0f, WIDTH, 420f, Tint(BLACK, 255), Tint(BLACK, 0));
            for (int i = 0; i < 80; i++)
            {
                // 비는 달려가는 쪽에서 마주 쏟아진다.
                Vector2 direction = Aim(20f + Hash(i + 1600) * 140f);
                float reach = 460f + Mathf.Repeat(Hash(i + 1610) + t * (1.6f + Hash(i + 1620)), 1f) * 1500f;
                Vector2 from = new Vector2(960f, -420f) + direction * reach;
                Limb(from, from + direction * (60f + reach * 0.12f), 2f, 4f, Tint(PALE, 70));
            }
        }

        /// <summary>
        /// 달리다 찍힌 피 묻은 신발 자국 하나를 그린다. 앞꿈치가 깊게 찍히고 뒤꿈치는 옅으며, 바닥을 차고 나간 쪽으로 핏방울이 흩어져 있다.
        /// index(몇 번째 걸음인지), stride(걸음 사이의 거리), age(찍힌 뒤 흐른 시간), eye(보는 사람의 옆과 앞 자리)를 사용하며, 신발 바닥 자국, 흩어진 방울, 찍히는 순간의 물을 그림에 더한다.
        /// </summary>
        private void DrawRunPrint(int index, float stride, float age, Vector2 eye)
        {
            const float SPLASH = 0.22f;
            float side = index % 2 == 0 ? -1f : 1f;
            Vector2 at = new Vector2(side * 0.17f + (Hash(index + 480) - 0.5f) * 0.06f, (index + 1) * stride);
            float turn = side * 7f + (Hash(index + 490) - 0.5f) * 10f;
            Vector2 forward = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
            Vector2 across = new Vector2(forward.y, -forward.x);
            DrawGroundSole(at, turn, -side, eye);
            for (int i = 0; i < 20; i++)
            {
                Vector2 thrown = at - forward * (Hash(index * 13 + i + 1490) * 0.7f - 0.1f) + across * (Hash(index * 13 + i + 1500) - 0.5f) * 0.6f;
                DrawGroundOval(thrown, turn, 0.008f + Hash(index * 13 + i + 1510) * 0.022f, 0.009f, BLOOD_WET, BLOOD, eye);
            }
            if (age >= SPLASH) return;

            // 찍히는 순간 물이 뒤쪽으로 더 길게 튄다.
            float spent = age / SPLASH;
            byte alpha = (byte)(220f * (1f - spent));
            for (int i = 0; i < 26; i++)
            {
                float angle = Hash(index * 11 + i) * Mathf.PI * 2f;
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                float reach = (0.2f + spent * (0.15f + Hash(index * 11 + i + 5) * 0.5f)) * (direction.y < 0f ? 1.5f : 1f);
                DrawGroundOval(at + direction * reach, angle * Mathf.Rad2Deg, 0.02f + Hash(index * 11 + i + 9) * 0.05f, 0.012f, Tint(i % 5 == 0 ? BLOOD_WET : PALE, alpha), Tint(i % 5 == 0 ? BLOOD : PALE, (byte)(alpha / 2)), eye);
            }
        }

        /// <summary>
        /// 바닥 위의 한 점이 화면의 어디에 보이는지 구한다. 보는 사람은 바닥을 비스듬히 내려다보며 앞을 향한다.
        /// point(바닥에서의 옆과 앞 자리, 미터)와 eye(보는 사람의 옆과 앞 자리, 미터)를 사용하며, 화면에서의 자리를 반환한다.
        /// </summary>
        private static Vector2 OnGround(Vector2 point, Vector2 eye)
        {
            const float TALL = 1.1f;
            const float FOCAL = 1200f;
            const float TILT = 41f * Mathf.Deg2Rad;
            float ahead = point.y - eye.y;
            float depth = Mathf.Max(0.15f, TALL * Mathf.Sin(TILT) + ahead * Mathf.Cos(TILT));
            float rise = ahead * Mathf.Sin(TILT) - TALL * Mathf.Cos(TILT);
            return new Vector2(WIDTH * 0.5f + FOCAL * (point.x - eye.x) / depth, HEIGHT * 0.5f - FOCAL * rise / depth);
        }

        /// <summary>
        /// 바닥에 놓인 타원을 그린다.
        /// center(바닥에서의 자리), turn(앞쪽을 기준으로 돌아간 각도), along과 across(앞뒤와 좌우 반지름, 미터), inner와 outer(가운데와 가장자리 색), eye(보는 사람의 자리)를 사용하며, 비스듬히 보이는 타원을 그림에 더한다.
        /// </summary>
        private void DrawGroundOval(Vector2 center, float turn, float along, float across, Color32 inner, Color32 outer, Vector2 eye)
        {
            const int SEGMENTS = 18;
            Vector2 forward = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
            Vector2 side = new Vector2(forward.y, -forward.x);
            Vector2 middle = OnGround(center, eye);
            Vector2 previous = OnGround(center + forward * along, eye);
            for (int i = 1; i <= SEGMENTS; i++)
            {
                float angle = i * Mathf.PI * 2f / SEGMENTS;
                Vector2 edge = OnGround(center + forward * (Mathf.Cos(angle) * along) + side * (Mathf.Sin(angle) * across), eye);
                Quad(middle, middle, edge, previous, inner, inner, outer, outer);
                previous = edge;
            }
        }

        /// <summary>
        /// 바닥에 찍힌 신발 바닥 모양을 그린다. 앞꿈치가 가장 넓고 가운데가 잘록하며, 가로 홈마다 피가 끊겨 있다.
        /// at(바닥에서의 가운데 자리), turn(발끝이 향한 각도), inside(발 안쪽의 방향, -1이나 1), eye(보는 사람의 자리)와 SOLE_WIDTH(뒤꿈치에서 발끝까지의 너비)를 사용하며, 홈으로 나뉜 띠를 그림에 더한다.
        /// </summary>
        private void DrawGroundSole(Vector2 at, float turn, float inside, Vector2 eye)
        {
            const float LENGTH = 0.44f;
            const float HALF = 0.082f;
            const float GROOVE = 0.2f;
            Vector2 forward = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
            Vector2 across = new Vector2(forward.y, -forward.x);
            int bands = SOLE_WIDTH.Length - 1;
            for (int i = 0; i < bands; i++)
            {
                float from = i / (float)bands;
                float to = (i + 1f - (i < bands - 1 ? GROOVE : 0f)) / bands;
                float fromHalf = SOLE_WIDTH[i] * HALF;
                float toHalf = Mathf.Lerp(SOLE_WIDTH[i], SOLE_WIDTH[i + 1], 1f - GROOVE) * HALF;

                // 발 안쪽은 가운데가 파여 있고, 달리는 발은 앞쪽에 무게가 실려 뒤쪽이 옅다.
                Vector2 start = at + forward * ((from - 0.5f) * LENGTH) - across * (inside * 0.016f * Mathf.Sin(from * Mathf.PI));
                Vector2 end = at + forward * ((to - 0.5f) * LENGTH) - across * (inside * 0.016f * Mathf.Sin(to * Mathf.PI));
                Color32 shade = Tint(i % 3 == 0 ? BLOOD_WET : BLOOD, (byte)Mathf.Lerp(150f, 255f, from * 1.6f));
                Quad(OnGround(start - across * fromHalf, eye), OnGround(start + across * fromHalf, eye), OnGround(end + across * toHalf, eye), OnGround(end - across * toHalf, eye), shade);
            }
        }

        /// <summary>
        /// 바닥에 그어진 줄 하나를 그린다.
        /// from과 to(바닥에서의 두 끝 자리), fromWidth와 toWidth(두 끝의 너비, 미터), color, eye(보는 사람의 자리)를 사용하며, 비스듬히 보이는 줄을 그림에 더한다.
        /// </summary>
        private void DrawGroundStroke(Vector2 from, Vector2 to, float fromWidth, float toWidth, Color32 color, Vector2 eye)
        {
            Vector2 along = (to - from).normalized;
            Vector2 side = new Vector2(along.y, -along.x) * 0.5f;
            Quad(OnGround(from - side * fromWidth, eye), OnGround(from + side * fromWidth, eye), OnGround(to + side * toWidth, eye), OnGround(to - side * toWidth, eye), color);
        }

        /// <summary>
        /// 앞 장면들의 조각을 점점 짧게 이어 붙여 몰아친다. 마지막 조각에서는 화면 전체가 하얗게 덮인다.
        /// t(시각)와 BURST_PIECES(조각마다의 길이)를 사용하며, 그 시각에 해당하는 조각의 장면을 그림에 더한다.
        /// </summary>
        private void DrawBurst(float t)
        {
            int piece = 0;
            float local = t;
            while (piece < BURST_PIECES.Length - 1 && local >= BURST_PIECES[piece])
            {
                local -= BURST_PIECES[piece];
                piece++;
            }
            switch (piece)
            {
                case 0: DrawCrush(1.8f + local); break;
                case 1: DrawSmear(local); break;
                case 2: DrawBulb(1.3f + local); break;
                case 3: DrawFootprints(1.2f + local); break;
                case 4: DrawBrokenBulb(1.45f + local); break;
                case 5: DrawFootprints(1.9f + local); break;
                case 6: DrawLyingView(1.4f + local); break;
                case 7: DrawSmear(1.87f + local); break;
                case 8: DrawCrush(1.47f + local); break;
                default:
                    DrawFootprints(2.3f + local);
                    Box(0f, 0f, WIDTH, HEIGHT, Tint(PALE, (byte)(255f * Mathf.Clamp01(0.4f + local / BURST_PIECES[BURST_PIECES.Length - 1]))));
                    break;
            }
        }

        /// <summary>
        /// 흰빛이 가라앉으며 드러나는 다리 밑의 누운 화면을 그린다. 화면은 움직이지 않고, 파리 한 마리가 눈 위로 기어 들어와 멈춘다.
        /// t(시각)를 사용하며, 누운 화면, 파리, 첫 순간의 흰빛을 그림에 더한다.
        /// </summary>
        private void DrawStill(float t)
        {
            DrawLyingView(t + 3f);
            Vector2 fly = FlyAt(t, out bool walking);
            DrawEyeFly(fly, 5.5f, walking ? Mathf.Sin(t * 40f) * 4f : 0f);
            float flash = 1f - Mathf.Clamp01(t / 0.5f);
            if (flash > 0f) Box(0f, 0f, WIDTH, HEIGHT, Tint(PALE, (byte)(255f * flash)));
        }

        /// <summary>
        /// 눈 위를 기어 들어오는 파리의 자리를 구한다. 조금 가다 멈추기를 세 번 되풀이한 뒤 멈춘다.
        /// t(누운 화면이 드러난 뒤 흐른 시간)를 사용하며, 파리의 자리를 반환하고 walking에 지금 걷는 중인지를 담는다.
        /// </summary>
        private static Vector2 FlyAt(float t, out bool walking)
        {
            const float ENTER = 1.1f;
            const float STEP = 0.6f;
            const float WALK = 0.38f;
            const int STEPS = 3;
            float local = Mathf.Max(0f, t - ENTER);
            int step = Mathf.FloorToInt(local / STEP);
            float within = local - step * STEP;
            walking = t >= ENTER && step < STEPS && within < WALK;
            return Vector2.Lerp(FLY_FROM, FLY_TO, Mathf.Min(1f, (step + Mathf.Clamp01(within / WALK)) / STEPS));
        }

        /// <summary>
        /// 눈 위의 파리 한 마리를 그린다.
        /// at(자리), size(크기 배율), sway(걷느라 몸이 틀어진 각도)를 사용하며, 파리를 그림에 더한다.
        /// </summary>
        private void DrawEyeFly(Vector2 at, float size, float sway)
        {
            SetView(Vector2.zero, 0f, size, at);
            DrawFly(at, FLY_HEADING + sway, 0f);
            SetView(Vector2.zero, 0f, 1f, CENTER);
        }

        /// <summary>
        /// 누운 화면이 뒤로 물러나며 그것이 열려 있는 눈의 눈동자 안이었음이 드러나는 장면을 그린다. 눈은 어둠 속에서 윤곽만 보이고 감기지 않으며, 잠시 뒤 아래 눈꺼풀에 눈물이 차올라 한 줄기로 뺨을 타고 흐른다.
        /// t(시각)를 사용하며, 눈동자 안으로 줄어드는 누운 화면, 눈동자 밖의 어둠, 홍채와 흰자와 눈꺼풀, 파리, 눈물을 그림에 더한다.
        /// </summary>
        private void DrawEyeReveal(float t)
        {
            const float PULL = 1.5f;
            const float PUPIL = 190f;
            const float PUPIL_FAR = 1300f;
            const float NEAR = 0.68f;
            const float SHRINK = 0.2f;
            const float BEFORE = 3f;
            const float TEAR = 1.9f;
            float pulled = Ease(Mathf.Clamp01(t / PULL));
            float pupil = PUPIL_FAR * Mathf.Pow(PUPIL * NEAR / PUPIL_FAR, pulled);
            Vector2 eye = Vector2.Lerp(CENTER, EYE_AT, pulled);
            Backdrop(BLACK);
            SetZoom(Mathf.Pow(SHRINK * NEAR, pulled), eye);
            DrawLyingView(t + BEFORE + 3f);
            SetZoom(1f, CENTER);
            DrawIris(eye, pupil);
            DrawEyeball(eye, pupil / PUPIL, PUPIL);
            DrawEyeFly(Vector2.Lerp(FlyAt(t + BEFORE, out _), eye + EYE_FLY * NEAR, pulled), 5.5f * Mathf.Pow(0.28f * NEAR, pulled), 0f);
            if (pulled >= 1f) DrawTear(eye, NEAR, t - PULL, t - TEAR);
        }

        /// <summary>
        /// 아래 눈꺼풀에 차오른 눈물이 한 줄기로 뺨을 타고 흐르는 모습을 그린다. 처음에는 눈꺼풀에 맺혀 버티다가 넘치고, 뺨 중간에서 잠깐 느려졌다가 화면 밖까지 흘러내린다.
        /// eye(눈 가운데 자리), scale(눈의 배율), lit(뺨이 드러나기 시작한 뒤 흐른 시간), age(눈물이 차오르기 시작한 뒤 흐른 시간, 0보다 작으면 눈물은 그리지 않음)를 사용하며, 뺨의 옅은 빛, 눈꺼풀에 고인 물, 흐른 자국, 눈물방울을 그림에 더한다.
        /// </summary>
        private void DrawTear(Vector2 eye, float scale, float lit, float age)
        {
            const int RIM_PARTS = 40;
            const int TRACK_PARTS = 40;
            const float SPILL = 1f;
            const float ACROSS = 0.16f;
            float radiusX = 900f * scale;
            float radiusY = 420f * scale;

            // 뺨은 눈물 줄기가 놓일 만큼만 어둠에서 떠오른다.
            Glow(eye.x + 60f, HEIGHT + 60f, 1150f, 480f, Tint(SKY_DIM, (byte)(150f * Mathf.Clamp01(lit / 0.6f))));
            if (age < 0f) return;
            float filled = Mathf.Clamp01(age / SPILL);
            float run = age - SPILL;
            float fallen = run <= 0f ? 0f : TearFall(run);
            Vector2 previous = Vector2.zero;
            for (int i = 0; i <= RIM_PARTS; i++)
            {
                // 고인 물은 넘칠 자리로 갈수록 두껍고, 넘친 뒤에는 줄어든다.
                float along = Mathf.Lerp(-0.5f, 0.62f, i / (float)RIM_PARTS);
                float near = Mathf.Exp(-Mathf.Pow((along - ACROSS) / 0.2f, 2f));
                float thick = filled * (2.5f + 13f * near * (1f - 0.55f * Mathf.Clamp01(fallen * 2f)));
                byte bright = (byte)(filled * (30f + 95f * near));
                Vector2 rim = eye + new Vector2(along * radiusX, Mathf.Sqrt(1f - along * along) * radiusY * 0.93f);
                if (i > 0)
                {
                    Limb(previous, rim, thick, thick, Tint(PALE, bright));
                    Limb(previous + new Vector2(0f, thick * 0.3f), rim + new Vector2(0f, thick * 0.3f), 2f, 2f, Tint(PALE, (byte)(filled * 170f * near)));
                }
                previous = rim;
            }
            Vector2 source = eye + new Vector2(ACROSS * radiusX, Mathf.Sqrt(1f - ACROSS * ACROSS) * radiusY * 0.93f);
            float bead = Mathf.Clamp01((age - SPILL * 0.5f) / (SPILL * 0.5f));
            float length = HEIGHT + 60f - source.y;
            Vector2 head = TearPath(source, fallen, length);
            previous = source;
            for (int i = 1; i <= TRACK_PARTS && fallen > 0f; i++)
            {
                // 지나간 자리는 넓게 젖어 있고 한쪽 가장자리만 빛난다.
                float along = i / (float)TRACK_PARTS;
                Vector2 point = TearPath(source, fallen * along, length);
                float wide = 12f + 16f * Mathf.Pow(along, 6f) * bead;
                Limb(previous, point, wide, wide, Tint(PALE, 26));
                Limb(previous + new Vector2(wide * 0.3f, 0f), point + new Vector2(wide * 0.3f, 0f), 2.4f, 2.4f, Tint(PALE, (byte)Mathf.Lerp(70f, 165f, along)));
                previous = point;
            }
            if (bead <= 0f) return;
            // 방울은 투명해서 가장자리와 비친 불빛으로만 보인다.
            float size = 15f * bead;
            Blob(head.x, head.y, size, size * 1.5f, 0f, Tint(PALE, 22), Tint(PALE, 120));
            Blob(head.x + size * 0.1f, head.y + size * 0.75f, size * 0.6f, size * 0.4f, 0f, Tint(LAMP, 190), Tint(LAMP, 0));
            Blob(head.x - size * 0.38f, head.y - size * 0.35f, size * 0.17f, size * 0.42f, 0f, Tint(PALE, 230), Tint(PALE, 120));
        }

        /// <summary>
        /// 넘친 눈물이 얼마나 흘러내렸는지 구한다. 빠르게 미끄러지다가 뺨 중간에서 느려지고 다시 빨라진다.
        /// run(넘친 뒤 흐른 시간)을 사용하며, 흘러내린 정도(0~1)를 반환한다.
        /// </summary>
        private static float TearFall(float run)
        {
            const float FIRST = 0.6f;
            const float REST = 0.45f;
            const float LAST = 0.9f;
            if (run < FIRST) return 0.42f * Ease(run / FIRST);
            if (run < FIRST + REST) return 0.42f + 0.05f * (run - FIRST) / REST;
            float rest = Mathf.Clamp01((run - FIRST - REST) / LAST);
            return 0.47f + 0.53f * rest * rest;
        }

        /// <summary>
        /// 눈물 줄기가 지나는 자리를 구한다. 뺨의 굴곡을 따라 조금 휘어 내려간다.
        /// source(넘친 자리), fallen(흘러내린 정도, 0~1), length(화면 밖까지의 거리)를 사용하며, 화면에서의 자리를 반환한다.
        /// </summary>
        private static Vector2 TearPath(Vector2 source, float fallen, float length)
        {
            return source + new Vector2(Mathf.Sin(fallen * 2.6f) * 30f - fallen * 14f, fallen * length);
        }

        /// <summary>
        /// 아주 가까이서 본 열린 눈을 어둠 속의 윤곽으로 그린다. 눈동자 자리는 비워 두어 그 뒤에 그린 것이 보인다.
        /// center(눈동자 가운데 자리), scale(눈 전체의 배율), pupil(배율이 1일 때 눈동자의 반지름)을 사용하며, 흰자, 홍채와 그 결, 홍채 둘레, 젖은 빛, 눈꺼풀을 그림에 더한다.
        /// </summary>
        private void DrawEyeball(Vector2 center, float scale, float pupil)
        {
            const int FIBERS = 72;
            const float IRIS_RADIUS = 440f;
            Ring(center, (IRIS_RADIUS + 440f) * scale, 880f * scale, SCLERA);
            Ring(center, (pupil + IRIS_RADIUS) * 0.5f * scale, (IRIS_RADIUS - pupil) * scale, IRIS_DIM);
            for (int i = 0; i < FIBERS; i++)
            {
                Vector2 direction = Aim(i * 360f / FIBERS + Hash(i + 1300) * 4f);
                bool shadow = i % 3 == 0;
                Limb(center + direction * (pupil + 6f + Hash(i + 1310) * 40f) * scale, center + direction * (IRIS_RADIUS - 30f - Hash(i + 1320) * 110f) * scale, 8f * scale, 2f * scale, Tint(shadow ? BLACK : BRASS, (byte)(shadow ? 130 : 40)));
            }

            // 홍채 둘레는 흰자로 부드럽게 어두워진다.
            for (int i = 0; i < 4; i++) Ring(center, (IRIS_RADIUS - 8f + i * 4f) * scale, (56f - i * 14f) * scale, Tint(BLACK, 90));
            Ring(center, pupil * scale, 14f * scale, BLACK);
            Blob(center.x - 190f * scale, center.y - 205f * scale, 40f * scale, 24f * scale, -30f, Tint(PALE, 130), Tint(PALE, 0));
            DrawLids(center, 900f * scale, 420f * scale);
        }

        /// <summary>
        /// 눈이 열린 모양만 남기고 그 둘레를 눈꺼풀의 그림자로 가린다. 열린 모양의 안쪽 가장자리도 서서히 어두워진다.
        /// center(눈 가운데 자리), radiusX와 radiusY(열린 모양의 가로와 세로 반지름)를 사용하며, 열린 모양의 안쪽에서 화면 밖까지 이어지는 검은 띠를 그림에 더한다.
        /// </summary>
        private void DrawLids(Vector2 center, float radiusX, float radiusY)
        {
            const int SEGMENTS = 64;
            const float FAR = 9000f;
            const float INNER = 0.62f;
            Color32 clear = Tint(BLACK, 0);
            for (int i = 0; i < SEGMENTS; i++)
            {
                Vector2 from = Aim(i * 360f / SEGMENTS);
                Vector2 to = Aim((i + 1) * 360f / SEGMENTS);
                Vector2 a = new Vector2(from.x * radiusX, from.y * radiusY);
                Vector2 b = new Vector2(to.x * radiusX, to.y * radiusY);
                Quad(center + a * INNER, center + b * INNER, center + b, center + a, clear, clear, BLACK, BLACK);
                Quad(center + a, center + b, center + to * FAR, center + from * FAR, BLACK);
            }
        }

        /// <summary>
        /// 화면 가득 내리는 비를 그린다.
        /// t(시각), count(빗줄기 수), alpha(진하기)를 사용하며, 비스듬한 짧은 선들을 그림에 더한다.
        /// </summary>
        private void DrawRain(float t, int count, byte alpha)
        {
            for (int i = 0; i < count; i++)
            {
                float x = -100f + Hash(i + 900) * 2200f;
                float fall = 1700f + Hash(i + 930) * 800f;
                float y = -200f + Mathf.Repeat(Hash(i + 960) * 1500f + t * fall, 1500f);
                float length = 70f + Hash(i + 990) * 90f;
                Limb(new Vector2(x, y), new Vector2(x - length * 0.18f, y + length), 3f, 3f, Tint(PALE, alpha));
            }
        }

        /// <summary>
        /// 둥근 테두리를 굵은 선으로 그린다.
        /// center(가운데 자리), radius(반지름), width(굵기), color를 사용하며, 네 조각의 둘레 선을 그림에 더한다.
        /// </summary>
        private void Ring(Vector2 center, float radius, float width, Color32 color)
        {
            for (int i = 0; i < 4; i++) Arc(center, radius, radius, i * 90f, i * 90f + 90f, width, color);
        }

        /// <summary>
        /// 화면을 떨리게 할 어긋남을 만든다.
        /// t(시각)와 amount(떨림의 크기)를 사용하며, 그 순간의 어긋남을 반환한다.
        /// </summary>
        private static Vector2 Jolt(float t, float amount)
        {
            int beat = Mathf.FloorToInt(t * 24f);
            return new Vector2(Hash(beat + 3) - 0.5f, Hash(beat + 17) - 0.5f) * (amount * 2f);
        }

        /// <summary>
        /// 오른뺨을 바닥에 대고 누운 눈높이에서 본 다리 밑의 빈 곳을 그린다. 바닥이 화면 오른쪽 절반 가까이에 세로로 서고, 가로등과 기둥은 왼쪽으로 누워 보이며, 비는 왼쪽에서 오른쪽으로 떨어진다.
        /// t(시각)를 사용하며, 하늘, 건너편 둑과 가로등, 비, 젖은 바닥과 고인 물, 기둥, 다리 아랫면, 눈에 맺힌 물방울을 그림에 더한다. 화면 자체는 움직이지 않는다.
        /// </summary>
        private void DrawLyingView(float t)
        {
            const float HORIZON = 900f;
            const float EDGE = 60f;
            const float DRIP_LAND = 968f;
            Backdrop(BLACK);
            SetView(LYING_SHIFT, LYING_ANGLE, 1f, CENTER);

            // 다리 밖의 흐린 하늘, 건너편 둑, 둑 위의 가로등 하나.
            Box(-600f, -700f, 3100f, 1610f, SKY_DIM, SKY);
            Box(-600f, 806f, 3100f, 100f, SHADE);
            for (int i = 0; i < 7; i++) Blob(180f + i * 260f + Hash(i + 3) * 120f, 808f, 150f + Hash(i + 5) * 90f, 22f + Hash(i + 7) * 20f, 0f, SHADE, SHADE);
            Limb(new Vector2(760f, 812f), new Vector2(760f, 606f), 10f, 7f, DARK);
            Limb(new Vector2(760f, 610f), new Vector2(816f, 598f), 7f, 6f, DARK);
            Glow(816f, 612f, 300f, 240f, Tint(LAMP, 74));
            Blob(816f, 606f, 16f, 9f, 0f, PALE, LAMP);

            // 비는 다리 밖에서만 내린다.
            for (int i = 0; i < 150; i++)
            {
                float x = 300f + Hash(i) * 1350f;
                float fall = 1500f + Hash(i + 200) * 700f;
                float y = -700f + Mathf.Repeat(Hash(i + 400) * 1600f + t * fall, 1600f);
                float length = 150f + Hash(i + 600) * 190f;
                Limb(new Vector2(x, y), new Vector2(x - 10f, y + length), 3f, 3f, Tint(PALE, (byte)(50f + Hash(i + 800) * 80f)));
            }

            // 젖은 바닥. 먼 쪽은 하늘빛이 비치고, 눈앞으로 올수록 어두워진다.
            Box(-600f, HORIZON, 3100f, 170f, SKY, WET);
            Box(-600f, 1070f, 3100f, 470f, WET, CONCRETE);
            Box(-600f, 1540f, 3100f, 700f, CONCRETE, DARK);
            Box(-600f, HORIZON, 3100f, 5f, Tint(PALE, 90));

            // 가로등 불빛이 젖은 바닥에 길게 비친다.
            Quad(new Vector2(800f, HORIZON), new Vector2(832f, HORIZON), new Vector2(900f, 1760f), new Vector2(740f, 1760f), Tint(LAMP, 150), Tint(LAMP, 150), Tint(LAMP, 0), Tint(LAMP, 0));
            for (int i = 0; i < 7; i++)
            {
                float wobble = Mathf.Sin(t * 3f + i * 1.7f) * (6f + i * 3f);
                Blob(816f + wobble, 930f + i * 30f + i * i * 14f, 34f + i * 16f, 4f + i * 2.5f, 0f, Tint(LAMP, (byte)(150 - i * 16)), Tint(LAMP, 0));
            }

            // 고인 물. 눈높이가 낮아 가늘고 길게 보인다.
            Blob(1010f, 990f, 300f, 11f, 0f, Tint(SKY, 150), Tint(SKY, 50));
            Blob(520f, 1100f, 360f, 24f, 0f, Tint(SKY, 130), Tint(SKY, 40));
            Blob(1300f, 1290f, 480f, 44f, 0f, Tint(SKY, 100), Tint(SKY, 24));
            Blob(640f, 1540f, 600f, 84f, 0f, Tint(SKY, 70), Tint(SKY, 10));
            for (int i = 0; i < 12; i++)
            {
                // 빗방울이 젖은 바닥에 떨어져 퍼지는 자국.
                float phase = Mathf.Repeat(t * (1.1f + Hash(i + 30) * 0.8f) + Hash(i + 60), 1f);
                Blob(340f + Hash(i + 90) * 1250f, 910f + Hash(i + 120) * 46f, 16f + phase * 60f, 3f + phase * 8f, 0f, Tint(PALE, 0), Tint(PALE, (byte)(120f * (1f - phase))));
            }

            // 먼 기둥. 바닥에 닿은 자리와 젖은 바닥에 비친 그림자가 보인다.
            Box(520f, -700f, 100f, 1650f, SHADE);
            Box(504f, 936f, 132f, 18f, DARK);
            Box(520f, 954f, 100f, 260f, Tint(DARK, 160), Tint(DARK, 0));

            // 다리 끝에서 떨어진 물줄기가 바닥에 닿아 튄다.
            for (int i = 0; i < 7; i++)
            {
                float x = 380f + i * 170f + Hash(i + 11) * 60f;
                float fall = Mathf.Repeat(t * 1.1f + Hash(i + 22), 1f);
                float y = EDGE + fall * (DRIP_LAND - EDGE);
                Limb(new Vector2(x, y - 70f), new Vector2(x, y), 3f, 5f, Tint(PALE, 150));
                float splash = fall / 0.2f;
                if (splash >= 1f) continue;
                byte fade = (byte)(170f * (1f - splash));
                Blob(x, DRIP_LAND, 14f + splash * 56f, 3f + splash * 9f, 0f, Tint(PALE, 0), Tint(PALE, fade));
                Limb(new Vector2(x - 6f, DRIP_LAND), new Vector2(x - 20f, DRIP_LAND - 30f * (1f - splash)), 3f, 2f, Tint(PALE, fade));
                Limb(new Vector2(x + 6f, DRIP_LAND), new Vector2(x + 20f, DRIP_LAND - 30f * (1f - splash)), 3f, 2f, Tint(PALE, fade));
            }

            // 머리 위의 다리 아랫면과 들보. 화면에서는 왼쪽 끝에 좁게 걸친다.
            Box(-600f, -1300f, 3100f, 1360f, BLACK, SHADE);
            for (int i = 1; i <= 3; i++)
            {
                float y = EDGE - i * 70f - i * i * 8f;
                Box(-600f, y - 30f - i * 10f, 3100f, 30f + i * 10f, DARK, CONCRETE);
                Box(-600f, y - 4f, 3100f, 4f, Tint(SKY, 70));
            }
            Box(-600f, EDGE - 10f, 3100f, 10f, Tint(SKY, 90));

            // 가까운 기둥.
            Box(1120f, -700f, 330f, 1800f, CONCRETE, SHADE);
            Box(1120f, -700f, 34f, 1800f, Tint(SKY, 60));
            Box(1094f, 1084f, 382f, 34f, DARK);
            Box(1120f, 1118f, 330f, 340f, Tint(DARK, 170), Tint(DARK, 0));

            // 눈 바로 앞의 바닥은 초점이 나가 흐릿한 얼룩으로 보이고, 뺨이 닿은 쪽으로 갈수록 어둡다.
            for (int i = 0; i < 9; i++)
            {
                float y = 1380f + Hash(i + 150) * 360f;
                float size = 60f + (y - 1380f) * 0.35f + Hash(i + 160) * 50f;
                Glow(360f + Hash(i + 140) * 1200f, y, size * 2.2f, size * 0.6f, Tint(BLACK, 70));
            }
            Box(-600f, 1560f, 3100f, 400f, Tint(BLACK, 0), Tint(BLACK, 170));
            SetView(Vector2.zero, 0f, 1f, CENTER);
        }

        /// <summary>
        /// 정면을 보고 달리는 눈높이의 밤길을 그린다. 화면이 걸음마다 크게 흔들리고, 줄지어 선 가로등의 불빛 아래를 차례로 가로질러 달린다.
        /// t(시각)를 사용하며, 밤하늘, 젖은 길바닥, 양쪽 담, 다가오는 가로등과 바닥의 불빛, 가로등 밑을 지날 때 머리 위에서 쏟아지는 빛, 빗줄기를 그림에 더한다.
        /// </summary>
        private void DrawRunStreet(float t)
        {
            const float LEFT = -420f;
            const float RIGHT = 2340f;
            const float TOP = -900f;
            const float BOTTOM = 1260f;
            const float STEP = 0.8f;
            const float SPEED = 3.6f;
            const float LAMP_GAP = 3f;
            const float FIRST_LAMP = 1.3f;
            const int PANELS = 11;
            const int LAMPS = 4;
            Backdrop(BLACK);
            float stride = t * 13f;
            SetView(new Vector2(Mathf.Sin(stride * 0.5f) * 44f, Mathf.Abs(Mathf.Sin(stride)) * 58f), Mathf.Sin(stride * 0.5f) * 6f, 1.18f, CENTER);
            Box(-400f, -400f, WIDTH + 800f, 900f, BLACK, DARK);
            Quad(Depth(LEFT, BOTTOM, 1f), Depth(RIGHT, BOTTOM, 1f), Depth(RIGHT, BOTTOM, 9.8f), Depth(LEFT, BOTTOM, 9.8f), DARK, DARK, SHADE, SHADE);
            Glow(960f, 500f, 300f, 200f, Tint(LAMP, 40));

            // 양쪽 담. 달리는 만큼 담의 칸이 눈앞으로 흘러온다.
            float slide = Mathf.Repeat(t * SPEED, STEP * 2f);
            for (int i = PANELS; i >= 0; i--)
            {
                float near = Mathf.Max(1f, 1f + i * STEP - slide);
                float far = 1f + (i + 1) * STEP - slide;
                if (far <= 1f) continue;
                Color32 color = i % 2 == 0 ? SHADE : DARK;
                Quad(Depth(LEFT, TOP, near), Depth(LEFT, BOTTOM, near), Depth(LEFT, BOTTOM, far), Depth(LEFT, TOP, far), color);
                Quad(Depth(RIGHT, TOP, near), Depth(RIGHT, BOTTOM, near), Depth(RIGHT, BOTTOM, far), Depth(RIGHT, TOP, far), color);
            }

            // 가로등은 먼 것부터 그린다. 맨 앞의 것은 이미 머리 위를 지나는 중이라 빛만 남는다.
            float passed = Mathf.Repeat(t * SPEED + FIRST_LAMP, LAMP_GAP);
            float overhead = 0f;
            for (int i = LAMPS; i >= 0; i--)
            {
                float depth = 1f + i * LAMP_GAP - passed;
                overhead = Mathf.Max(overhead, 1f - Mathf.Clamp01(Mathf.Abs(depth - 0.9f) / 0.55f));
                if (depth < 1.05f) continue;
                DrawPassingLamp(depth, RIGHT - 300f, TOP + 300f, BOTTOM);
            }

            // 가로등 바로 밑을 지나는 순간 머리 위에서 불빛이 쏟아진다.
            Glow(960f, -260f, 1700f, 1150f, Tint(LAMP, (byte)(Ease(overhead) * 84f)));
            Box(-400f, -400f, WIDTH + 800f, HEIGHT + 800f, Tint(LAMP, (byte)(Ease(overhead) * 10f)));

            // 얼굴로 들이치는 비.
            for (int i = 0; i < 50; i++)
            {
                float x = -140f + Hash(i) * 2200f;
                float y = -110f + Mathf.Repeat(Hash(i + 90) * 1300f + t * 2400f, 1300f);
                Limb(new Vector2(x, y), new Vector2(x - 14f, y + 120f), 3f, 3f, Tint(PALE, (byte)(40f + Hash(i + 33) * 50f + Ease(overhead) * 70f)));
            }
        }

        /// <summary>
        /// 달리는 길가에 선 가로등 하나와 그 불빛을 원근에 맞춰 그린다.
        /// depth(깊이, 1이 가장 가깝다), poleX(기둥의 가로 자리), headY(등의 높이), ground(바닥의 높이)를 사용하며, 바닥에 고인 불빛, 내려오는 빛, 기둥, 팔, 등을 그림에 더한다.
        /// </summary>
        private void DrawPassingLamp(float depth, float poleX, float headY, float ground)
        {
            const float REACH = 620f;
            const float POOL_HALF = 900f;
            const float POOL_LENGTH = 1.1f;
            float headX = poleX - REACH;
            float near = Mathf.Max(1f, depth - POOL_LENGTH);
            float far = depth + POOL_LENGTH;
            byte glow = (byte)(Mathf.Clamp01(3.2f / depth) * 150f);
            Color32 none = Tint(LAMP, 0);
            Color32 pool = Tint(LAMP, glow);

            // 바닥의 불빛은 가운데가 가장 밝고 앞뒤로 사라진다.
            Quad(Depth(headX - POOL_HALF, ground, near), Depth(headX + POOL_HALF, ground, near), Depth(headX + POOL_HALF, ground, depth), Depth(headX - POOL_HALF, ground, depth), none, none, pool, pool);
            Quad(Depth(headX - POOL_HALF, ground, depth), Depth(headX + POOL_HALF, ground, depth), Depth(headX + POOL_HALF, ground, far), Depth(headX - POOL_HALF, ground, far), pool, pool, none, none);

            Vector2 head = Depth(headX, headY, depth);
            Vector2 foot = Depth(poleX, ground, depth);
            Vector2 top = Depth(poleX, headY - 60f, depth);
            Color32 beam = Tint(LAMP, (byte)(glow * 0.4f));
            Quad(head + new Vector2(-30f / depth, 0f), head + new Vector2(30f / depth, 0f), Depth(headX + POOL_HALF * 0.8f, ground, depth), Depth(headX - POOL_HALF * 0.8f, ground, depth), beam, beam, none, none);
            Limb(foot, top, 46f / depth, 30f / depth, BLACK);
            Limb(top, head, 22f / depth, 18f / depth, BLACK);
            Glow(head.x, head.y, 420f / depth, 340f / depth, Tint(LAMP, glow));
            Blob(head.x, head.y, 70f / depth, 26f / depth, 0f, PALE, LAMP);
        }

        /// <summary>
        /// 정면을 보고 달려 들어가는 긴 복도를 그린다. 천장의 불이 먼 쪽부터 하나씩 꺼져 어둠이 다가온다.
        /// t(시각)를 사용하며, 복도의 천장, 바닥, 벽과 아직 켜진 불, 그 불이 비추는 자리를 그림에 더한다.
        /// </summary>
        private void DrawCorridor(float t)
        {
            const int LIGHTS = 6;
            const float LEFT = -140f;
            const float RIGHT = 2060f;
            const float TOP = -120f;
            const float BOTTOM = 1200f;
            const float END = 8f;
            Backdrop(BLACK);
            float stride = t * 13f;
            SetView(new Vector2(Mathf.Sin(stride * 0.5f) * 34f, Mathf.Abs(Mathf.Sin(stride)) * 46f), Mathf.Sin(stride * 0.5f) * 4.5f, 1.12f + t * 0.05f, CENTER);

            // 불이 다 꺼졌을 때의 복도.
            Quad(Depth(LEFT, TOP, 1f), Depth(RIGHT, TOP, 1f), Depth(RIGHT, TOP, END), Depth(LEFT, TOP, END), DARK, DARK, BLACK, BLACK);
            Quad(Depth(LEFT, BOTTOM, 1f), Depth(RIGHT, BOTTOM, 1f), Depth(RIGHT, BOTTOM, END), Depth(LEFT, BOTTOM, END), SHADE, SHADE, BLACK, BLACK);
            Quad(Depth(LEFT, TOP, 1f), Depth(LEFT, BOTTOM, 1f), Depth(LEFT, BOTTOM, END), Depth(LEFT, TOP, END), SHADE, SHADE, BLACK, BLACK);
            Quad(Depth(RIGHT, TOP, 1f), Depth(RIGHT, BOTTOM, 1f), Depth(RIGHT, BOTTOM, END), Depth(RIGHT, TOP, END), SHADE, SHADE, BLACK, BLACK);

            for (int i = LIGHTS - 1; i >= 0; i--)
            {
                // 먼 불부터 꺼진다. 꺼지기 직전에 한 번 깜빡인다.
                float off = 0.3f + (LIGHTS - 1 - i) * 0.33f;
                if (t >= off || (t >= off - 0.17f && t < off - 0.08f)) continue;
                float z = 1.35f + i * 0.9f;
                float near = Mathf.Max(1f, z - 0.45f);
                float far = z + 0.45f;
                Color32 lit = Tint(TUBE, (byte)(24f + 70f / z));
                Quad(Depth(LEFT, TOP, near), Depth(LEFT, BOTTOM, near), Depth(LEFT, BOTTOM, far), Depth(LEFT, TOP, far), lit);
                Quad(Depth(RIGHT, TOP, near), Depth(RIGHT, BOTTOM, near), Depth(RIGHT, BOTTOM, far), Depth(RIGHT, TOP, far), lit);
                Quad(Depth(LEFT, BOTTOM, near), Depth(RIGHT, BOTTOM, near), Depth(RIGHT, BOTTOM, far), Depth(LEFT, BOTTOM, far), lit);
                Vector2 lamp = Depth(960f, TOP, z);
                Glow(lamp.x, lamp.y, 700f / z, 300f / z, Tint(TUBE, 110));
                Quad(Depth(700f, TOP, z - 0.1f), Depth(1220f, TOP, z - 0.1f), Depth(1220f, TOP, z + 0.1f), Depth(700f, TOP, z + 0.1f), TUBE);
            }
        }

        /// <summary>
        /// 달리는 장면을 밤길과 복도의 조각으로 번갈아 그린다. 조각은 갈수록 짧아지고, 같은 곳의 조각은 앞 조각이 끝난 시각에서 이어진다.
        /// t(시각)와 RUN_PIECES(조각마다의 길이)를 사용하며, 그 시각의 밤길이나 복도를 그림에 더한다.
        /// </summary>
        private void DrawRun(float t)
        {
            float street = 0f;
            float corridor = 0f;
            int piece = 0;
            while (piece < RUN_PIECES.Length - 1 && t >= RUN_PIECES[piece])
            {
                t -= RUN_PIECES[piece];
                if (piece % 2 == 0) street += RUN_PIECES[piece];
                else corridor += RUN_PIECES[piece];
                piece++;
            }

            if (piece % 2 == 0) DrawRunStreet(street + t);
            else DrawCorridor(corridor + t);
        }

        /// <summary>
        /// 숨어서 바라보는 어두운 방의 벽을 그린다. 창 모양으로 비스듬히 비친 가로등 빛 위로 빗물의 그림자가 흘러내린다.
        /// t(시각)와 covered(빛의 한쪽이 가려졌는지)를 사용하며, 창 모양의 빛, 빗물과 창살의 그림자, 빛을 가린 그림자, 빛 둘레의 벽과 바닥, 몸을 숨긴 앞쪽의 어둠을 그림에 더한다.
        /// </summary>
        private void DrawWallLight(float t, bool covered)
        {
            const float FAR = 1600f;
            const float REACH = 4f;
            const int STREAKS = 34;
            Vector2 topLeft = new Vector2(640f, 215f);
            Vector2 topRight = new Vector2(1290f, 170f);
            Vector2 bottomRight = new Vector2(1180f, 735f);
            Vector2 bottomLeft = new Vector2(540f, 700f);
            Vector2 Lit(float across, float down) => Vector2.Lerp(Vector2.Lerp(topLeft, topRight, across), Vector2.Lerp(bottomLeft, bottomRight, across), down);
            Backdrop(BLACK);

            // 숨을 죽이고 있어 화면은 숨에 맞춰 아주 조금만 움직인다. 빛이 가려져 있을 때는 그 숨도 멈춘다.
            SetView(new Vector2(0f, covered ? 0f : Mathf.Sin(t * 2.4f) * 5f), 0f, 1.03f, CENTER);

            // 창을 지나 벽에 비친 가로등 빛.
            Quad(topLeft, topRight, bottomRight, bottomLeft, Tint(LAMP, 168), Tint(LAMP, 146), Tint(LAMP, 108), Tint(LAMP, 132));

            // 유리를 타고 내리는 빗물의 그림자.
            for (int i = 0; i < STREAKS; i++)
            {
                float length = 0.1f + Hash(i * 7 + 3) * 0.3f;
                float across = Hash(i * 7 + 1);
                float head = Mathf.Repeat(Hash(i * 7 + 4) * (1f + length) + t * (0.12f + Hash(i * 7 + 2) * 0.34f), 1f + length);
                float width = 3f + Hash(i * 7 + 5) * 5f;
                Limb(Lit(across, Mathf.Clamp01(head - length)), Lit(across, Mathf.Clamp01(head)), width, width, Tint(BLACK, (byte)(64f + Hash(i * 7 + 6) * 70f)));
            }

            // 창살의 그림자.
            Limb(Lit(0.5f, 0f), Lit(0.5f, 1f), 26f, 26f, SHADE);
            Limb(Lit(0f, 0.44f), Lit(1f, 0.44f), 22f, 22f, SHADE);

            if (covered) DrawCastShadow(t, new Vector2(1268f, 600f));

            // 빛 둘레의 벽. 빛 안에 그린 그림자가 빛 밖으로 삐져나온 것을 덮는다.
            Vector2 leftUp = topLeft + (topLeft - bottomLeft) * REACH;
            Vector2 leftDown = bottomLeft + (bottomLeft - topLeft) * REACH;
            Vector2 rightUp = topRight + (topRight - bottomRight) * REACH;
            Vector2 rightDown = bottomRight + (bottomRight - topRight) * REACH;
            Quad(new Vector2(-FAR, leftUp.y), leftUp, leftDown, new Vector2(-FAR, leftDown.y), SHADE);
            Quad(rightUp, new Vector2(WIDTH + FAR, rightUp.y), new Vector2(WIDTH + FAR, rightDown.y), rightDown, SHADE);
            Quad(leftUp, rightUp, topRight, topLeft, SHADE);
            Quad(bottomLeft, bottomRight, rightDown, leftDown, SHADE);

            // 바닥과 방의 어두운 구석.
            Box(-FAR, 900f, WIDTH + FAR * 2f, FAR, DARK, BLACK);
            Glow(880f, 950f, 430f, 54f, Tint(LAMP, 5));
            Box(-FAR, -FAR, FAR + 60f, HEIGHT + FAR * 2f, BLACK);
            Quad(new Vector2(60f, -FAR), new Vector2(450f, -FAR), new Vector2(450f, HEIGHT + FAR), new Vector2(60f, HEIGHT + FAR), BLACK, Tint(BLACK, 0), Tint(BLACK, 0), BLACK);
            Quad(new Vector2(1420f, -FAR), new Vector2(1900f, -FAR), new Vector2(1900f, HEIGHT + FAR), new Vector2(1420f, HEIGHT + FAR), Tint(BLACK, 0), BLACK, BLACK, Tint(BLACK, 0));
            Box(1900f, -FAR, FAR, HEIGHT + FAR * 2f, BLACK);

            // 몸을 숨긴 앞쪽의 어둠.
            Box(-FAR, 950f, WIDTH + FAR * 2f, 80f, Tint(BLACK, 0), BLACK);
            Box(-FAR, 1030f, WIDTH + FAR * 2f, FAR, BLACK);
        }

        /// <summary>
        /// 벽의 빛을 한쪽에서 가린 그림자를 그린다. 빛의 오른쪽 끝에 걸친 머리와 어깨의 모양이고, 가린 것은 화면 밖에 있다.
        /// t(시각), neck(목이 놓인 자리), SHADOW_LEAN(머리가 기우는 각도), SHADOW_GROW(그림자가 커지는 정도)를 사용하며, 어깨와 몸, 목, 머리의 그림자를 그림에 더한다.
        /// </summary>
        private void DrawCastShadow(float t, Vector2 neck)
        {
            const float LEAN_AT = 2.9f;
            const float LEAN_SECONDS = 0.7f;
            const float GROW_SECONDS = 3.7f;
            Vector2 anchor = new Vector2(neck.x + 80f, neck.y + 300f);
            float scale = 1f + SHADOW_GROW * Ease(Mathf.Clamp01(t / GROW_SECONDS));
            float lean = SHADOW_LEAN * Ease(Mathf.Clamp01((t - LEAN_AT) / LEAN_SECONDS));
            Vector2 Cast(float x, float y) => anchor + (new Vector2(neck.x + x, neck.y + y) - anchor) * scale;

            // 어깨에서 아래로 이어지는 몸.
            Quad(Cast(-330f, 105f), Cast(-60f, -5f), Cast(-60f, 1400f), Cast(-360f, 1400f), SHADE);
            Quad(Cast(-60f, -5f), Cast(900f, -5f), Cast(900f, 1400f), Cast(-60f, 1400f), SHADE);

            // 목과 머리. 머리는 목을 축으로 빛 쪽으로 기운다.
            Vector2 head = Cast(0f, 0f) + Turn(new Vector2(0f, -185f * scale), -lean);
            Limb(Cast(0f, 30f), head, 124f * scale, 108f * scale, SHADE);
            Blob(head.x, head.y, 118f * scale, 146f * scale, -lean, SHADE, SHADE);
        }

        /// <summary>
        /// 앞으로 뻗은 길이나 복도 안의 한 점이 화면에서 보이는 자리를 구한다.
        /// x와 y(가장 가까운 면에서의 자리), z(깊이, 1이 가장 가깝다)를 사용하며, 화면 좌표를 반환한다.
        /// </summary>
        private static Vector2 Depth(float x, float y, float z)
        {
            return new Vector2(960f + (x - 960f) / z, 500f + (y - 500f) / z);
        }

        /// <summary>
        /// 문고리를 크게 그린다. 밖에서 문을 열려고 처음부터 세게 흔들어, 문고리가 덜컥거리고 문짝이 밀려 들어온다.
        /// t(시각)를 사용하며, 문짝, 벌어지는 문틈으로 새는 빛, 걸쇠 판, 문고리의 받침과 몸통, 돌아간 정도를 보이는 홈을 그림에 더한다.
        /// </summary>
        private void DrawKnob(float t)
        {
            // 문을 세게 밀 때마다 문짝이 덜컥 밀려 들어오고 문틈이 벌어진다.
            float slam = 0f;
            foreach (float at in SLAMS)
            {
                if (t >= at) slam = Mathf.Max(slam, Mathf.Clamp01(1f - (t - at) / 0.22f));
            }

            float angle = Mathf.Sin(t * 34f) * (30f + 14f * Mathf.Sin(t * 7.3f));
            float gap = 6f + slam * 34f;
            Backdrop(BLACK);
            SetView(new Vector2(Mathf.Sin(t * 83f) * 9f + slam * 34f, Mathf.Sin(t * 67f) * 7f), Mathf.Sin(t * 41f) * 0.8f, 1.04f + slam * 0.035f, CENTER);
            Box(-200f, -200f, WIDTH + 400f, HEIGHT + 400f, SHADE, DARK);
            Glow(900f, 520f, 700f, 520f, Tint(RIM, 60));
            Box(1560f + gap, -200f, 700f, HEIGHT + 400f, DARK);
            Box(1560f, -200f, gap, HEIGHT + 400f, Tint(TUBE, (byte)(50f + slam * 205f)));
            Glow(1560f, 540f, 100f + slam * 300f, 900f, Tint(TUBE, (byte)(slam * 80f)));
            Box(1486f, 470f, 74f, 140f, BRASS_DARK, DARK);
            Blob(1010f, 640f, 340f, 320f, 0f, Tint(BLACK, 200), Tint(BLACK, 0));
            Blob(960f, 540f, 290f, 290f, 0f, BRASS_DARK, DARK);
            Blob(960f, 540f, 222f, 222f, 0f, BRASS, BRASS_DARK);
            Slab(960f, 540f, 210f, 30f, angle, DARK);
            Blob(880f, 450f, 60f, 34f, -35f, Tint(PALE, 150), Tint(PALE, 0));
        }

        /// <summary>
        /// 젖은 바닥의 배수구를 위에서 내려다본 모습을 그린다. 빗물이 돌면서 검은 구멍으로 빨려 들어간다.
        /// t(시각)를 사용하며, 바닥, 구멍으로 도는 물줄기, 쇠 테, 검은 구멍을 그림에 더한다.
        /// </summary>
        private void DrawDrain(float t)
        {
            Vector2 hole = new Vector2(960f, 560f);
            Backdrop(BLACK);

            Box(-400f, -400f, WIDTH + 800f, HEIGHT + 800f, CONCRETE, SHADE);
            Blob(hole.x, hole.y, 700f, 520f, 0f, DARK, Tint(DARK, 0));
            for (int i = 0; i < 48; i++)
            {
                // 물줄기 하나는 바깥에서 시작해 돌면서 구멍에 닿으면 사라진다.
                float life = Mathf.Repeat(Hash(i + 10) + t * (0.35f + Hash(i + 50) * 0.25f), 1f);
                float radius = 170f + Mathf.Pow(1f - life, 1.5f) * 780f;
                float turn = Hash(i) * 360f + life * 300f;
                Arc(hole, radius, radius * 0.76f, turn, turn + 16f + life * 34f, 3f + life * 3f, Tint(PALE, (byte)(26f + life * 120f)));
            }

            Blob(hole.x, hole.y, 204f, 156f, 0f, RIM, CONCRETE);
            Blob(hole.x, hole.y, 166f, 126f, 0f, BLACK, BLACK);
        }

        /// <summary>
        /// 오른뺨을 바닥에 대고 누운 얼굴을 밖에서 본 모습을 그린다. 뺨 위를 기어다니던 파리는 얼굴이 처음 보일 때만 있다가 날아가고, 그 뒤 화면이 뜬 눈으로 점점 다가가 눈동자의 검은색으로 가득 찬다.
        /// t(시각)를 사용하며, 바닥, 머리카락, 목과 어깨, 얼굴, 두 눈, 코와 입, 파리를 그림에 더한다.
        /// </summary>
        private void DrawFace(float t)
        {
            const float HOLD = 2.2f;
            const float ZOOM = 4.6f;
            const float BASE = 1.2f;
            Vector2 eye = new Vector2(1065f, 480f);
            float zoomed = Mathf.Clamp01((t - HOLD) / ZOOM);
            Backdrop(BLACK);
            if (zoomed >= 1f) return;

            // 처음에는 얼굴이 화면 가운데에 있고, 다가갈수록 위쪽 눈이 화면 가운데로 온다.
            float scale = BASE * Mathf.Pow(72f, zoomed * zoomed) * (1f + t * 0.012f);
            Vector2 start = CENTER - eye - Turn(CENTER - eye, FACE_ANGLE) * BASE;
            Vector2 end = CENTER - eye;
            SetView(start + (end - start) * Ease(zoomed), FACE_ANGLE, scale, eye);

            // 어둠과 뺨이 닿은 바닥.
            Box(-6000f, -6000f, 12000f, 12000f, DARK);
            Quad(new Vector2(-6000f, -6000f), new Vector2(716f, -6000f), new Vector2(716f, 6000f), new Vector2(-6000f, 6000f), BLACK, CONCRETE, CONCRETE, BLACK);

            // 머리카락, 목, 어깨.
            Blob(960f, 430f, 330f, 380f, 0f, HAIR, HAIR);
            Blob(770f, 370f, 250f, 340f, 20f, HAIR, HAIR);
            Limb(new Vector2(960f, 800f), new Vector2(930f, 1500f), 210f, 260f, SKIN_SHADE);
            Blob(900f, 1560f, 700f, 420f, 0f, DARK, DARK);

            // 얼굴. 두 눈은 뜬 채이고 입은 조금 벌어져 있다.
            Blob(960f, 540f, 250f, 330f, 0f, SKIN, SKIN_SHADE);
            Slab(855f, 430f, 92f, 9f, -6f, HAIR);
            Slab(1065f, 430f, 92f, 9f, 6f, HAIR);
            DrawOpenEye(new Vector2(855f, 480f));
            DrawOpenEye(eye);
            Limb(new Vector2(962f, 500f), new Vector2(972f, 630f), 10f, 30f, Tint(SKIN_SHADE, 150));
            Blob(972f, 640f, 34f, 14f, 0f, Tint(SKIN_SHADE, 200), Tint(SKIN_SHADE, 0));
            Blob(960f, 735f, 78f, 24f, 0f, LIP, SKIN_SHADE);
            Slab(960f, 735f, 110f, 7f, 0f, DARK);

            // 얼굴에 붙은 젖은 머리카락.
            Limb(new Vector2(1150f, 280f), new Vector2(1192f, 470f), 12f, 4f, HAIR);

            // 뺨 위의 파리는 얼굴이 처음 보일 때만 있다. 화면이 눈으로 다가가기 전에 날아간다.
            DrawCheekFly(t);
        }

        /// <summary>
        /// 뺨 위의 파리를 그린다. 얼굴이 처음 보이는 동안 뺨을 두 번 기어다니다가 날아올라 화면 밖으로 나가고, 그 뒤에는 그리지 않는다.
        /// t(시각)를 사용하며, 기어가거나 날아가는 파리 한 마리를 그림에 더한다.
        /// </summary>
        private void DrawCheekFly(float t)
        {
            const float TAKE_OFF = 1.4f;
            const float FLIGHT = 0.8f;
            Vector2 first = new Vector2(1128f, 700f);
            Vector2 second = new Vector2(1100f, 636f);
            Vector2 third = new Vector2(1150f, 596f);
            float flown = (t - TAKE_OFF) / FLIGHT;
            if (flown >= 1f) return;
            if (flown > 0f)
            {
                // 날아오른 뒤에는 조금 흔들리며 점점 빨리 화면 밖으로 나간다. 날개는 장면마다 번갈아 든다.
                Vector2 away = Aim(45f);
                Vector2 sway = new Vector2(-away.y, away.x) * (Mathf.Sin(flown * 16f) * 40f * flown);
                bool raised = Mathf.Repeat(t * 12f, 2f) < 1f;
                DrawFly(third + away * (1100f * Mathf.Pow(flown, 1.6f)) + sway, 45f, raised ? 70f : 36f);
                return;
            }

            // 짧게 두 번 기어가고, 그 사이에는 멈춰 있다.
            float crawled = Ease(Mathf.Clamp01((t - 0.3f) / 0.25f));
            float turned = Ease(Mathf.Clamp01((t - 0.85f) / 0.25f));
            Vector2 facing = turned > 0f ? third - second : second - first;
            DrawFly(first + (second - first) * crawled + (third - second) * turned, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg, 0f);
        }

        /// <summary>
        /// 뜬 눈 하나를 그린다. 눈동자는 풀려 있고 움직이지 않는다.
        /// at(눈의 가운데 자리)을 사용하며, 눈두덩의 그늘, 흰자, 홍채, 눈동자, 눈꺼풀 선을 그림에 더한다. 눈에 비친 빛은 그리지 않는다.
        /// </summary>
        private void DrawOpenEye(Vector2 at)
        {
            Blob(at.x, at.y, 78f, 50f, 0f, SKIN_SHADE, Tint(SKIN_SHADE, 0));
            Blob(at.x, at.y, 54f, 27f, 0f, PALE, SKIN);
            Blob(at.x, at.y, 24f, 24f, 0f, IRIS, BLACK);
            Blob(at.x, at.y, 14f, 14f, 0f, BLACK, BLACK);
            Arc(at + new Vector2(0f, 12f), 60f, 40f, 205f, 335f, 7f, HAIR);
            Arc(at - new Vector2(0f, 10f), 58f, 38f, 30f, 150f, 3f, SKIN_SHADE);
        }

        /// <summary>
        /// 파리 한 마리를 위에서 본 모습으로 그린다.
        /// at(몸 가운데 자리), heading(머리가 향한 각도), lift(날개를 든 각도)를 사용하며, 여섯 다리, 두 날개, 배, 가슴, 머리를 그림에 더한다.
        /// </summary>
        private void DrawFly(Vector2 at, float heading, float lift)
        {
            Vector2 forward = Aim(heading);
            Vector2 side = new Vector2(-forward.y, forward.x);
            for (int i = 0; i < 6; i++)
            {
                float along = (i / 2 - 1) * 14f;
                float sign = i % 2 == 0 ? 1f : -1f;
                Limb(at + forward * along, at + forward * (along * 1.7f) + side * (sign * 34f), 3.5f, 2f, BLACK);
            }

            Vector2 left = at - forward * 17f + side * 11f;
            Vector2 right = at - forward * 17f - side * 11f;
            Blob(left.x, left.y, 31f, 11f, heading + 180f - 18f - lift, Tint(PALE, 110), Tint(PALE, 40));
            Blob(right.x, right.y, 31f, 11f, heading + 180f + 18f + lift, Tint(PALE, 110), Tint(PALE, 40));
            Vector2 belly = at - forward * 14f;
            Vector2 chest = at + forward * 8f;
            Vector2 head = at + forward * 24f;
            Blob(belly.x, belly.y, 21f, 14f, heading, DARK, BLACK);
            Blob(chest.x, chest.y, 13f, 13f, 0f, BLACK, BLACK);
            Blob(head.x, head.y, 10f, 8f, heading, RED_DARK, BLACK);
        }

        /// <summary>
        /// 타원의 둘레 일부를 굵은 선으로 그린다.
        /// center(가운데 자리), 반지름 radiusX와 radiusY, 시작 각 from과 끝 각 to(도), width(굵기), color를 사용하며, 짧은 선분들을 그림에 더한다.
        /// </summary>
        private void Arc(Vector2 center, float radiusX, float radiusY, float from, float to, float width, Color32 color)
        {
            const int SEGMENTS = 14;
            Vector2 previous = center;
            for (int i = 0; i <= SEGMENTS; i++)
            {
                Vector2 direction = Aim(Mathf.Lerp(from, to, i / (float)SEGMENTS));
                Vector2 point = center + new Vector2(direction.x * radiusX, direction.y * radiusY);
                if (i > 0)
                {
                    // 꺾이는 자리에 틈이 보이지 않게 선분을 조금씩 겹친다.
                    Vector2 overlap = (point - previous).normalized * (width * 0.5f);
                    Limb(previous - overlap, point + overlap, width, width, color);
                }
                previous = point;
            }
        }

        /// <summary>
        /// 각도가 가리키는 방향을 구한다.
        /// angle(도, 0이 오른쪽이고 커질수록 화면 아래쪽으로 돈다)을 사용하며, 길이 1의 방향을 반환한다.
        /// </summary>
        private static Vector2 Aim(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        /// <summary>
        /// 방향을 각도만큼 돌린다.
        /// vector와 angle(도)을 사용하며, 돌린 방향을 반환한다.
        /// </summary>
        private static Vector2 Turn(Vector2 vector, float angle)
        {
            Vector2 axis = Aim(angle);
            return new Vector2(vector.x * axis.x - vector.y * axis.y, vector.x * axis.y + vector.y * axis.x);
        }

        /// <summary>
        /// 번호마다 늘 같은 0~1 사이 값을 만든다.
        /// n을 사용하며, 그 번호의 값을 반환한다.
        /// </summary>
        private static float Hash(int n)
        {
            return Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.5453f, 1f);
        }

        /// <summary>
        /// 천천히 시작해 천천히 끝나는 0~1 값을 만든다.
        /// x(0~1)를 사용하며, 부드럽게 바꾼 값을 반환한다.
        /// </summary>
        private static float Ease(float x)
        {
            return x * x * (3f - 2f * x);
        }

        /// <summary>
        /// 색의 투명도만 바꾼다.
        /// color와 alpha를 사용하며, 바꾼 색을 반환한다.
        /// </summary>
        private static Color32 Tint(Color32 color, byte alpha)
        {
            return new Color32(color.r, color.g, color.b, alpha);
        }

        /// <summary>
        /// 이어서 그릴 도형에 적용할 화면 움직임을 정한다.
        /// offset(옮기기), angle(기울기), scale(확대), pivot(기울기와 확대의 중심)을 사용하며, 보기 상태를 바꾼다.
        /// </summary>
        private void SetView(Vector2 offset, float angle, float scale, Vector2 pivot)
        {
            _viewOffset = offset;
            _viewAngle = angle * Mathf.Deg2Rad;
            _viewScale = scale;
            _viewPivot = pivot;
        }

        /// <summary>
        /// 화면 움직임과 상관없이 화면 전체를 한 색으로 채운다.
        /// color를 사용하며, 화면 크기의 사각형을 그림에 더한다.
        /// </summary>
        private void Backdrop(Color32 color)
        {
            SetView(Vector2.zero, 0f, 1f, new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f));
            Box(0f, 0f, WIDTH, HEIGHT, color);
        }

        /// <summary>
        /// 1920×1080 기준 좌표를 이 그림의 실제 자리로 바꾼다.
        /// point와 보기 상태를 사용하며, 정점 자리를 반환한다.
        /// </summary>
        private Vector3 Place(Vector2 point)
        {
            Vector2 local = (point - _viewPivot) * _viewScale;
            float cos = Mathf.Cos(_viewAngle);
            float sin = Mathf.Sin(_viewAngle);
            Vector2 turned = new Vector2(local.x * cos - local.y * sin, local.x * sin + local.y * cos) + _viewPivot + _viewOffset;
            turned = _zoomAt + (turned - CENTER) * _zoom;
            Rect rect = GetPixelAdjustedRect();
            return new Vector3(rect.xMin + turned.x / WIDTH * rect.width, rect.yMax - turned.y / HEIGHT * rect.height, 0f);
        }

        /// <summary>
        /// 네 꼭짓점의 색이 다른 사각형을 그린다.
        /// 꼭짓점 a, b, c, d(차례로 이어지는 순서)와 꼭짓점별 색을 사용하며, 삼각형 둘을 그림에 더한다.
        /// </summary>
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 colorA, Color32 colorB, Color32 colorC, Color32 colorD)
        {
            if (_inflate > 0f)
            {
                // 윤곽을 바깥으로 조금 부풀린다.
                Vector2 center = (a + b + c + d) * 0.25f;
                a += (a - center).normalized * _inflate;
                b += (b - center).normalized * _inflate;
                c += (c - center).normalized * _inflate;
                d += (d - center).normalized * _inflate;
            }
            int start = _mesh.currentVertCount;
            _mesh.AddVert(Place(a), colorA, Vector2.zero);
            _mesh.AddVert(Place(b), colorB, Vector2.zero);
            _mesh.AddVert(Place(c), colorC, Vector2.zero);
            _mesh.AddVert(Place(d), colorD, Vector2.zero);
            _mesh.AddTriangle(start, start + 1, start + 2);
            _mesh.AddTriangle(start, start + 2, start + 3);
        }

        /// <summary>
        /// 한 가지 색의 사각형을 그린다.
        /// 꼭짓점 a, b, c, d와 color를 사용하며, 사각형을 그림에 더한다.
        /// </summary>
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            Quad(a, b, c, d, color, color, color, color);
        }

        /// <summary>
        /// 위아래 색이 다른 반듯한 상자를 그린다.
        /// 왼쪽 위 자리(x, y), 크기(width, height), 위쪽 색 top, 아래쪽 색 bottom을 사용하며, 상자를 그림에 더한다.
        /// </summary>
        private void Box(float x, float y, float width, float height, Color32 top, Color32 bottom)
        {
            Quad(new Vector2(x, y), new Vector2(x + width, y), new Vector2(x + width, y + height), new Vector2(x, y + height), top, top, bottom, bottom);
        }

        /// <summary>
        /// 한 가지 색의 반듯한 상자를 그린다.
        /// 왼쪽 위 자리(x, y), 크기(width, height), color를 사용하며, 상자를 그림에 더한다.
        /// </summary>
        private void Box(float x, float y, float width, float height, Color32 color)
        {
            Box(x, y, width, height, color, color);
        }

        /// <summary>
        /// 기울어진 상자를 그린다.
        /// 가운데 자리(centerX, centerY), 크기(width, height), angle(기울기), color를 사용하며, 상자를 그림에 더한다.
        /// </summary>
        private void Slab(float centerX, float centerY, float width, float height, float angle, Color32 color)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * width * 0.5f;
            Vector2 across = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * height * 0.5f;
            Vector2 center = new Vector2(centerX, centerY);
            Quad(center - along - across, center + along - across, center + along + across, center - along + across, color);
        }

        /// <summary>
        /// 굵기가 변하는 굵은 선을 그린다. 팔다리와 기둥에 쓴다.
        /// 두 끝 from과 to, 끝마다의 굵기 fromWidth와 toWidth, color를 사용하며, 사각형을 그림에 더한다.
        /// </summary>
        private void Limb(Vector2 from, Vector2 to, float fromWidth, float toWidth, Color32 color)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            Quad(from - normal * fromWidth * 0.5f, from + normal * fromWidth * 0.5f, to + normal * toWidth * 0.5f, to - normal * toWidth * 0.5f, color);
        }

        /// <summary>
        /// 타원을 그린다. 가운데와 가장자리의 색을 다르게 줄 수 있다.
        /// 가운데 자리(centerX, centerY), 반지름(radiusX, radiusY), angle(기울기), 가운데 색 inner, 가장자리 색 outer를 사용하며, 부채꼴 삼각형들을 그림에 더한다.
        /// </summary>
        private void Blob(float centerX, float centerY, float radiusX, float radiusY, float angle, Color32 inner, Color32 outer)
        {
            const int SEGMENTS = 36;
            float radians = angle * Mathf.Deg2Rad;
            Vector2 center = new Vector2(centerX, centerY);
            Vector2 axisX = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (radiusX + _inflate);
            Vector2 axisY = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * (radiusY + _inflate);
            int start = _mesh.currentVertCount;
            _mesh.AddVert(Place(center), inner, Vector2.zero);
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float turn = i * Mathf.PI * 2f / SEGMENTS;
                _mesh.AddVert(Place(center + axisX * Mathf.Cos(turn) + axisY * Mathf.Sin(turn)), outer, Vector2.zero);
            }
            for (int i = 0; i < SEGMENTS; i++) _mesh.AddTriangle(start, start + 1 + i, start + 2 + i);
        }

        /// <summary>
        /// 가장자리로 갈수록 사라지는 빛 번짐을 그린다.
        /// 가운데 자리(centerX, centerY), 반지름(radiusX, radiusY), color(가운데의 색과 투명도)를 사용하며, 타원을 그림에 더한다.
        /// </summary>
        private void Glow(float centerX, float centerY, float radiusX, float radiusY, Color32 color)
        {
            Blob(centerX, centerY, radiusX, radiusY, 0f, color, Tint(color, 0));
        }
    }
}
