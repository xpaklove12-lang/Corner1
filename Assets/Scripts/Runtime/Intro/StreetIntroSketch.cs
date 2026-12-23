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
        private const float FACE_ANGLE = -84f;
        private const float SHADOW_LEAN = 12f;
        private const float SHADOW_GROW = 0f;

        private static readonly Vector2 CENTER = new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f);
        private static readonly Vector2 LYING_SHIFT = new Vector2(-260f, 0f);
        private static readonly float[] RUN_PIECES = { 1.6f, 1.2f, 0.9f, 0.7f, 0.6f };
        private static readonly float[] SLAMS = { 0.25f, 0.75f, 1.17f, 1.75f, 2.17f, 2.5f, 3f, 3.33f, 3.67f };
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
            float t = _seconds;
            switch (_cut)
            {
                case 0: DrawLyingView(t); break;
                case 1: DrawDrain(t); break;
                case 2: DrawWallLight(t, false); break;
                case 3: DrawKnob(t); break;
                case 4: DrawRun(t); break;
                case 5: Backdrop(BLACK); break;
                case 6: DrawWallLight(t, true); break;
                case 7: Backdrop(BLACK); break;
                case 8: DrawFace(t); break;
                case 9: Backdrop(BLACK); break;
            }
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

            // 눈에 맺힌 물방울은 화면에 붙어 있다. 떨어져도 화면은 움직이지 않는다.
            SetView(Vector2.zero, 0f, 1f, CENTER);
            DrawEyeDrop(new Vector2(620f, 540f), 44f, t - 2.2f);
        }

        /// <summary>
        /// 눈에 떨어져 맺힌 물방울 하나를 그린다. 맺힌 뒤에는 바닥이 있는 오른쪽으로 천천히 흘러 자국을 남긴다.
        /// at(떨어진 자리), radius(크기), age(떨어진 뒤 흐른 시간, 0보다 작으면 그리지 않음)를 사용하며, 물방울과 흐른 자국을 그림에 더한다.
        /// </summary>
        private void DrawEyeDrop(Vector2 at, float radius, float age)
        {
            if (age < 0f) return;
            float grow = Mathf.Clamp01(age / 0.12f);
            float slide = Mathf.Pow(Mathf.Max(0f, age - 0.4f), 1.3f) * 34f;
            Vector2 now = at + Vector2.right * slide;
            if (slide > 1f) Limb(at, now, radius * 0.5f, radius * 1.1f, Tint(PALE, 20));
            Blob(now.x, now.y, radius * 1.25f * grow, radius * grow, 0f, Tint(PALE, 14), Tint(PALE, 84));
            Blob(now.x + radius * 0.35f, now.y - radius * 0.4f, radius * 0.3f, radius * 0.2f, -30f, Tint(PALE, 170), Tint(PALE, 0));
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
