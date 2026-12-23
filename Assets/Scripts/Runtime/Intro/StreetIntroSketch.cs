using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 밤길 사건 인트로의 장면을 그림 파일 없이 도형으로 그린다. 장면 번호와 그 장면에서 흐른 시간만으로 화면이 정해진다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class StreetIntroSketch : MaskableGraphic
    {
        /// <summary>아무 장면도 그리지 않을 때의 장면 번호</summary>
        public const int NO_CUT = -1;

        private const float WIDTH = 1920f;
        private const float HEIGHT = 1080f;
        private const float HORIZON = 470f;
        private const float WALK_SECONDS = 21f;

        private static readonly Color32 BLACK = new Color32(0, 0, 0, 255);
        private static readonly Color32 NIGHT = new Color32(8, 10, 16, 255);
        private static readonly Color32 GROUND = new Color32(18, 20, 26, 255);
        private static readonly Color32 ROAD = new Color32(27, 29, 37, 255);
        private static readonly Color32 WALL = new Color32(24, 27, 37, 255);
        private static readonly Color32 WALL_DARK = new Color32(15, 17, 24, 255);
        private static readonly Color32 CAR = new Color32(30, 33, 44, 255);
        private static readonly Color32 POLE = new Color32(44, 46, 56, 255);
        private static readonly Color32 LAMP = new Color32(255, 186, 92, 255);
        private static readonly Color32 PASSERBY = new Color32(112, 117, 132, 255);
        private static readonly Color32 SKIN = new Color32(214, 190, 172, 255);
        private static readonly Color32 HAIR = new Color32(26, 22, 24, 255);
        private static readonly Color32 COAT = new Color32(92, 98, 122, 255);
        private static readonly Color32 LEGS = new Color32(46, 48, 62, 255);
        private static readonly Color32 BAG = new Color32(96, 58, 44, 255);
        private static readonly Color32 BLOOD = new Color32(150, 12, 20, 255);
        private static readonly Color32 PALE = new Color32(240, 238, 230, 255);
        private static readonly Color32[] NEON =
        {
            new Color32(232, 92, 80, 255), new Color32(240, 190, 80, 255), new Color32(90, 200, 220, 255),
            new Color32(226, 110, 190, 255), new Color32(130, 220, 130, 255),
        };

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
            SetView(Vector2.zero, 0f, 1f, new Vector2(WIDTH * 0.5f, HEIGHT * 0.5f));
            float t = _seconds;
            switch (_cut)
            {
                case 0: DrawDowntown(t, 1f); break;
                case 1: DrawDowntown(t + 6f, 1.7f); break;
                case 2: DrawWalk(t, 1f, false); break;
                case 3: DrawWalk(t + 8f, 1f, true); break;
                case 4: DrawWalk(t + 16f, 1f, true); break;
                case 5: DrawWalk(WALK_SECONDS, Mathf.Clamp01(1f - t / 0.35f), true); break;
                case 6: DrawLookBack(t); break;
                case 7: DrawBlood(t); break;
                case 8: DrawFallen(FallOffset(t), -1f, -1f, 0f); break;
                case 9: DrawFallen(0f, t - 0.2f, t - 0.6f, 0f); break;
                case 10: DrawPickUp(t); break;
                case 11: DrawAlley(t, true); break;
                case 12: DrawAlley(t, false); break;
                case 13: Backdrop(BLACK); break;
            }
        }

        /// <summary>
        /// 밤의 번화가 전경을 그린다.
        /// t(시각)와 zoom(확대 배율)을 사용하며, 건물, 간판, 걷는 사람들을 그림에 더한다.
        /// </summary>
        private void DrawDowntown(float t, float zoom)
        {
            Backdrop(NIGHT);
            SetView(Vector2.zero, 0f, zoom, new Vector2(960f, 800f));
            Box(-200f, 720f, WIDTH + 400f, 500f, GROUND);
            Quad(new Vector2(750f, 720f), new Vector2(1170f, 720f), new Vector2(WIDTH, HEIGHT + 140f), new Vector2(0f, HEIGHT + 140f), ROAD);
            Box(750f, 470f, 420f, 250f, WALL_DARK);
            for (int i = 0; i < 6; i++) Box(772f + i * 66f, 500f + Hash(i + 40) * 90f, 30f, 46f, Tint(NEON[i % NEON.Length], 150));

            for (int i = 0; i < 10; i++)
            {
                bool left = i < 5;
                int k = left ? i : i - 5;
                float x = left ? k * 150f : WIDTH - (k + 1) * 150f;
                float top = 120f + Hash(i + 3) * 200f + k * 46f;
                Box(x, top, 144f, 720f - top, i % 2 == 0 ? WALL : WALL_DARK);
                for (int s = 0; s < 4; s++)
                {
                    int id = i * 7 + s;
                    // 간판은 가끔 깜빡인다.
                    bool lit = Hash(id + Mathf.FloorToInt(t * 2f) * 31) > 0.1f;
                    float signY = top + 36f + s * 96f;
                    if (signY > 640f) continue;
                    Box(x + 16f + (s % 2) * 72f, signY, 36f, 78f, Tint(NEON[id % NEON.Length], lit ? (byte)235 : (byte)70));
                }
                for (int w = 0; w < 3; w++) Box(x + 22f + w * 40f, 660f, 26f, 44f, Tint(LAMP, (byte)(60 + Hash(i * 3 + w) * 120f)));
                Glow(x + 72f, 740f, 150f, 46f, Tint(NEON[i % NEON.Length], 46));
            }

            for (int i = 0; i < 18; i++)
            {
                float depth = (i + Hash(i * 5 + 1)) / 18f;
                float foot = 742f + depth * 300f;
                float height = 62f + depth * 112f;
                float direction = Hash(i * 5 + 2) > 0.5f ? 1f : -1f;
                float speed = (30f + Hash(i * 5 + 3) * 50f) * (0.5f + depth) * direction;
                float x = Mathf.Repeat(Hash(i * 5 + 4) * 2200f + speed * t, 2200f) - 140f;
                byte shade = (byte)(70 + depth * 70f);
                Person(x, foot, height, new Color32(shade, shade, (byte)(shade + 14), 255), t * 7f + i * 1.7f);
            }
        }

        /// <summary>
        /// 걷는 사람의 눈으로 본 밤길을 그린다.
        /// walked(걷기 시작한 뒤 흐른 시간), bob(걸음 흔들림 세기 0~1), quiet(가로등과 차만 있는 길인지)를 사용하며, 길과 벽, 다가오는 사물을 그림에 더한다.
        /// </summary>
        private void DrawWalk(float walked, float bob, bool quiet)
        {
            Backdrop(NIGHT);
            float stride = Mathf.Sin(walked * 5.6f);
            SetView(new Vector2(stride * 5f * bob, -Mathf.Abs(stride) * 14f * bob), Mathf.Sin(walked * 2.8f) * 0.4f * bob, 1.04f, new Vector2(960f, 540f));
            DrawStreetShell(HORIZON);

            // 가운데 점선이 다가온다.
            for (int i = 0; i < 7; i++)
            {
                float z = Approach(walked, 0.9f, 1.1f, 6 - i, 0.4f);
                Quad(Ground(-8f, z + 0.3f), Ground(8f, z + 0.3f), Ground(8f, z), Ground(-8f, z), Tint(PASSERBY, 70));
            }

            if (!quiet)
            {
                float fade = Mathf.Clamp01(1f - walked / 7f);
                for (int i = 0; i < 6; i++)
                {
                    float z = Approach(walked, 0.9f, 1.2f, 5 - i, 0.5f);
                    float side = i % 2 == 0 ? -1f : 1f;
                    Vector2 foot = Ground(side * 560f, z);
                    Color32 sign = Tint(NEON[(i * 3) % NEON.Length], (byte)(220f * fade));
                    Box(foot.x - 34f / z, HORIZON - 330f / z, 68f / z, 150f / z, sign);
                    Glow(foot.x, foot.y, 220f / z, 40f / z, Tint(sign, (byte)(50f * fade)));
                }
                for (int i = 0; i < 3; i++)
                {
                    // 마주 오는 사람들은 걸을수록 드물어진다.
                    float z = Approach(walked, 1.7f, 3.4f, 2 - i, 0.5f);
                    if (walked > 5.5f) continue;
                    Vector2 foot = Ground(i == 1 ? 250f : -270f, z);
                    Person(foot.x, foot.y, 330f / z, Tint(PASSERBY, 255), walked * 8f + i * 2f);
                }
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                float z = Approach(walked, 0.9f, 2.4f, 2 - i, 0.45f);
                Vector2 foot = Ground(-390f, z);
                Box(foot.x - 150f / z, foot.y - 118f / z, 300f / z, 104f / z, CAR);
                Quad(new Vector2(foot.x - 110f / z, foot.y - 118f / z), new Vector2(foot.x + 110f / z, foot.y - 118f / z),
                    new Vector2(foot.x + 84f / z, foot.y - 176f / z), new Vector2(foot.x - 84f / z, foot.y - 176f / z), WALL_DARK);
                Blob(foot.x - 96f / z, foot.y - 12f / z, 30f / z, 30f / z, 0f, BLACK, BLACK);
                Blob(foot.x + 96f / z, foot.y - 12f / z, 30f / z, 30f / z, 0f, BLACK, BLACK);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = Approach(walked, 0.9f, 3f, 2 - i, 0.45f);
                Vector2 foot = Ground(430f, z);
                Vector2 head = new Vector2(foot.x - 96f / z, HORIZON - 540f / z);
                Glow(foot.x - 120f / z, foot.y, 320f / z, 48f / z, Tint(LAMP, 80));
                Limb(foot, new Vector2(foot.x, HORIZON - 540f / z), 14f / z, 10f / z, POLE);
                Limb(new Vector2(foot.x, HORIZON - 536f / z), head, 9f / z, 7f / z, POLE);
                Glow(head.x, head.y, 190f / z, 170f / z, Tint(LAMP, 96));
                Blob(head.x, head.y, 20f / z, 12f / z, 0f, PALE, LAMP);
            }
        }

        /// <summary>
        /// 뒤를 돌아본 순간을 그린다. 처음 잠깐은 빠르게 돌아가는 화면이고, 그 뒤 가로등을 등진 검은 사람이 칼을 치켜들고 있다.
        /// t(이 장면에서 흐른 시간)를 사용하며, 길과 가로등 빛, 검은 사람을 그림에 더한다.
        /// </summary>
        private void DrawLookBack(float t)
        {
            Backdrop(NIGHT);
            if (t < 0.3f)
            {
                for (int i = 0; i < 16; i++)
                {
                    float x = Mathf.Repeat(Hash(i + 90) * WIDTH - t * 9000f, 2600f) - 600f;
                    Box(x, Hash(i + 50) * HEIGHT, 500f + Hash(i + 70) * 900f, 6f + Hash(i) * 20f, Tint(i % 3 == 0 ? LAMP : PASSERBY, 60));
                }
                return;
            }

            SetView(Vector2.zero, 0f, 1f + (t - 0.3f) * 0.04f, new Vector2(960f, 540f));
            DrawStreetShell(560f);
            Glow(960f, 330f, 640f, 500f, Tint(LAMP, 170));
            Glow(960f, 720f, 720f, 120f, Tint(LAMP, 70));
            Limb(new Vector2(1010f, 560f), new Vector2(1010f, 70f), 10f, 8f, POLE);
            Blob(1010f, 64f, 26f, 14f, 0f, PALE, LAMP);

            // 실루엣 둘레에 가는 빛 테를 먼저 깔고 그 위에 검은 몸을 그린다.
            _inflate = 5f;
            DrawKnifeMan(Tint(LAMP, 150));
            _inflate = 0f;
            DrawKnifeMan(BLACK);
            Limb(new Vector2(1206f, 100f), new Vector2(1136f, 28f), 4f, 1f, PALE);
        }

        /// <summary>
        /// 칼을 치켜든 사람의 윤곽을 한 가지 색으로 그린다.
        /// color를 사용하며, 머리와 몸통, 치켜든 팔, 칼날을 그림에 더한다.
        /// </summary>
        private void DrawKnifeMan(Color32 color)
        {
            Blob(960f, 215f, 105f, 125f, 0f, color, color);
            Box(915f, 300f, 90f, 70f, color);
            Blob(735f, 392f, 62f, 52f, 0f, color, color);
            Blob(1185f, 392f, 62f, 52f, 0f, color, color);
            Quad(new Vector2(700f, 372f), new Vector2(1220f, 372f), new Vector2(1170f, 1120f), new Vector2(750f, 1120f), color);
            Limb(new Vector2(1185f, 380f), new Vector2(1300f, 236f), 112f, 92f, color);
            Limb(new Vector2(1300f, 236f), new Vector2(1226f, 142f), 92f, 72f, color);
            Blob(1222f, 128f, 48f, 44f, 0f, color, color);
            Quad(new Vector2(1188f, 118f), new Vector2(1232f, 96f), new Vector2(1128f, 18f), new Vector2(1128f, 18f), color);
        }

        /// <summary>
        /// 검은 화면 위에 튄 혈흔을 그린다.
        /// t(이 장면에서 흐른 시간)를 사용하며, 첫 칸은 검은 화면만 두고 그 뒤 핏자국 두 무더기를 그림에 더한다.
        /// </summary>
        private void DrawBlood(float t)
        {
            Backdrop(BLACK);
            if (t < 0.08f) return;
            DrawSplash(new Vector2(560f, 760f), -30f, 64, 1.5f, 0, t - 0.08f);
            if (t >= 0.45f) DrawSplash(new Vector2(1180f, 420f), -60f, 22, 0.8f, 200, t - 0.45f);
        }

        /// <summary>
        /// 한 방향으로 튄 핏자국 한 무더기를 그린다.
        /// origin(튀기 시작한 자리), angle(튄 방향), count(방울 수), size(크기 배율), seed(모양 번호), age(튄 뒤 흐른 시간)를 사용하며, 방울과 흘러내리는 줄기를 그림에 더한다.
        /// </summary>
        private void DrawSplash(Vector2 origin, float angle, int count, float size, int seed, float age)
        {
            for (int i = 0; i < count; i++)
            {
                float reach = Mathf.Pow(Hash(seed + i * 3), 1.5f) * 620f * size;
                float direction = angle * Mathf.Deg2Rad + (Hash(seed + i * 3 + 1) - 0.5f) * 0.9f * (0.3f + reach / 600f);
                Vector2 at = origin + new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * reach;
                float radius = Mathf.Lerp(46f, 6f, reach / (620f * size)) * size * (0.6f + Hash(seed + i * 3 + 2) * 0.8f);
                Blob(at.x, at.y, radius * (1f + reach / 400f), radius * 0.8f, direction * Mathf.Rad2Deg, BLOOD, BLOOD);
                // 큰 방울은 아래로 흘러내린다.
                if (radius > 26f) Box(at.x - radius * 0.22f, at.y, radius * 0.44f, Mathf.Min(150f, age * 110f * Hash(seed + i)), BLOOD);
            }
        }

        /// <summary>
        /// 여자의 윗몸이 화면 안으로 떨어질 때의 높이를 구한다.
        /// t(이 장면에서 흐른 시간)를 사용하며, 제자리에서 위로 떨어진 거리(픽셀, 음수가 위)를 반환한다.
        /// </summary>
        private static float FallOffset(float t)
        {
            if (t < 0.35f) return -900f * (1f - (t / 0.35f) * (t / 0.35f));
            if (t < 0.6f) return -28f * Mathf.Sin((t - 0.35f) / 0.25f * Mathf.PI);
            return 0f;
        }

        /// <summary>
        /// 길바닥 높이에서 본 쓰러진 여자와 가방, 립스틱을 그린다.
        /// fall(윗몸이 떨어지는 중의 높이), bagSeconds와 lipstickSeconds(가방과 립스틱이 나온 뒤 흐른 시간, 음수면 없음), lift(화면이 들려 올라간 정도 0~1)를 사용하며, 기울어진 바닥 장면을 그림에 더한다.
        /// </summary>
        private void DrawFallen(float fall, float bagSeconds, float lipstickSeconds, float lift)
        {
            Backdrop(NIGHT);
            SetView(new Vector2(0f, lift * 1500f), 8f - lift * 14f, 1.1f, new Vector2(960f, 540f));
            Glow(430f, 400f, 560f, 320f, Tint(LAMP, 70));
            Box(-400f, 500f, WIDTH + 800f, 1100f, new Color32(20, 22, 28, 255), new Color32(42, 44, 50, 255));
            for (int i = 0; i < 46; i++)
            {
                float depth = Hash(i * 2 + 300);
                Box(Hash(i * 2 + 301) * 2100f - 90f, 520f + depth * depth * 560f, 20f + depth * 60f, 2f + depth * 3f, new Color32(70, 72, 80, 70));
            }

            // 윗몸은 화면 왼쪽 안쪽으로 이어진다.
            Quad(new Vector2(-80f, 470f + fall), new Vector2(770f, 520f + fall), new Vector2(850f, 850f + fall), new Vector2(-120f, 810f + fall),
                new Color32(40, 44, 58, 255), COAT, COAT, new Color32(40, 44, 58, 255));
            Blob(770f, 690f + fall, 170f, 190f, 0f, COAT, COAT);
            Blob(1160f, 640f + fall, 250f, 215f, 0f, HAIR, HAIR);
            Limb(new Vector2(1190f, 800f + fall), new Vector2(1440f, 860f + fall), 60f, 6f, HAIR);
            Limb(new Vector2(1170f, 830f + fall), new Vector2(1350f, 915f + fall), 44f, 5f, HAIR);
            Blob(1040f, 650f + fall, 215f, 190f, 0f, SKIN, SKIN);
            Glow(1040f, 790f + fall, 210f, 70f, new Color32(0, 0, 0, 110));
            Blob(1222f, 610f + fall, 120f, 186f, 0f, HAIR, HAIR);
            Limb(new Vector2(1010f, 650f + fall), new Vector2(1086f, 650f + fall), 15f, 8f, new Color32(184, 156, 140, 255));
            Blob(930f, 652f + fall, 12f, 34f, 0f, new Color32(74, 30, 36, 255), new Color32(74, 30, 36, 255));

            // 눈은 뜬 채다. 옆으로 누워 있어 두 눈이 위아래로 놓인다.
            for (int i = 0; i < 2; i++)
            {
                float eyeY = (i == 0 ? 585f : 715f) + fall;
                Limb(new Vector2(1170f, eyeY - 42f), new Vector2(1170f, eyeY + 42f), 10f, 6f, HAIR);
                Blob(1120f, eyeY, 25f, 45f, 0f, PALE, PALE);
                Blob(1120f, eyeY, 20f, 22f, 0f, new Color32(52, 34, 28, 255), new Color32(30, 20, 18, 255));
                Blob(1120f, eyeY, 9f, 10f, 0f, BLACK, BLACK);
                Blob(1113f, eyeY - 8f, 5f, 5f, 0f, PALE, PALE);
            }

            if (bagSeconds >= 0f)
            {
                float drop = bagSeconds < 0.25f ? -520f * (1f - bagSeconds / 0.25f) : -20f * Mathf.Max(0f, Mathf.Sin((bagSeconds - 0.25f) / 0.2f * Mathf.PI)) * (bagSeconds < 0.45f ? 1f : 0f);
                Limb(new Vector2(260f, 710f + drop), new Vector2(200f, 610f + drop), 14f, 14f, BAG);
                Limb(new Vector2(200f, 610f + drop), new Vector2(350f, 550f + drop), 14f, 14f, BAG);
                Limb(new Vector2(350f, 550f + drop), new Vector2(480f, 700f + drop), 14f, 14f, BAG);
                Slab(380f, 800f + drop, 300f, 200f, -8f, BAG);
                Slab(376f, 744f + drop, 300f, 92f, -8f, new Color32(66, 40, 32, 255));
                Blob(380f, 790f + drop, 14f, 14f, 0f, LAMP, LAMP);
            }
            if (lipstickSeconds >= 0f)
            {
                float roll = 1f - Mathf.Pow(1f - Mathf.Clamp01(lipstickSeconds / 2.4f), 3f);
                Vector2 at = Vector2.Lerp(new Vector2(540f, 850f), new Vector2(1130f, 880f), roll);
                float angle = 12f + Mathf.Sin(lipstickSeconds * 9f) * 9f * (1f - roll);
                float grow = 1f + roll * 0.3f;
                Vector2 axis = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Slab(at.x, at.y, 130f * grow, 40f * grow, angle, new Color32(24, 24, 28, 255));
                Slab(at.x + axis.x * 30f * grow, at.y + axis.y * 30f * grow, 16f * grow, 42f * grow, angle, LAMP);
                Slab(at.x + axis.x * 84f * grow, at.y + axis.y * 84f * grow, 40f * grow, 28f * grow, angle, new Color32(196, 30, 52, 255));
            }
        }

        /// <summary>
        /// 검은 사람이 화면을 집어 들어 들여다보고 폴더를 닫는 장면을 그린다.
        /// t(이 장면에서 흐른 시간)를 사용하며, 손이 덮는 바닥 장면, 웃는 얼굴, 위에서 닫히는 검은 덮개를 차례로 그림에 더한다.
        /// </summary>
        private void DrawPickUp(float t)
        {
            if (t < 1.9f)
            {
                DrawFallen(0f, 10f, 10f, Ease(Mathf.Clamp01((t - 1f) / 0.9f)));
                SetView(Vector2.zero, 0f, 1f, new Vector2(960f, 540f));
                Vector2 reach = new Vector2(700f, -700f) * (1f - Ease(Mathf.Clamp01(t / 0.9f)));
                Blob(1560f + reach.x, 150f + reach.y, 460f, 340f, 0f, BLACK, BLACK);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 knuckle = new Vector2(1280f + i * 110f, 330f + i * 70f) + reach;
                    Limb(knuckle, knuckle + new Vector2(-360f + i * 30f, 210f), 150f, 104f, BLACK);
                }
                Limb(new Vector2(1760f, 420f) + reach, new Vector2(1600f, 860f) + reach, 170f, 120f, BLACK);
                return;
            }

            float held = Mathf.Min(t, 5.2f) - 1.9f;
            Backdrop(NIGHT);
            SetView(new Vector2(Mathf.Sin(held * 1.7f) * 10f, Mathf.Cos(held * 1.3f) * 8f), Mathf.Sin(held * 0.9f) * 1.2f, 1.05f, new Vector2(960f, 540f));
            Glow(960f, 380f, 920f, 720f, Tint(LAMP, 120));
            Blob(960f, 1260f, 920f, 430f, 0f, BLACK, BLACK);
            Blob(960f, 520f, 440f, 520f, 0f, BLACK, BLACK);

            // 웃는 입이 화면 가운데에서 점점 벌어진다. 눈은 위쪽에 가늘게 걸친다.
            float grin = Ease(Mathf.Clamp01(held / 1.4f));
            Crescent(960f, 690f, Mathf.Lerp(300f, 490f, grin), 48f, Mathf.Lerp(38f, 88f, grin), PALE);
            Slab(792f, 345f, 124f, 22f, 12f, PALE);
            Slab(1128f, 345f, 124f, 22f, -12f, PALE);

            if (t < 5.2f) return;
            // 폴더가 위에서 닫히며 화면을 덮는다.
            float close = Mathf.Clamp01((t - 5.2f) / 0.17f);
            SetView(Vector2.zero, 0f, 1f, new Vector2(960f, 540f));
            Box(-100f, -100f, WIDTH + 200f, 100f + (HEIGHT + 100f) * close, BLACK);
            if (close < 1f) Box(-100f, (HEIGHT + 100f) * close - 10f, WIDTH + 200f, 10f, POLE);
        }

        /// <summary>
        /// 멀리서 본 길과 화면 가운데의 골목을 그린다. 사람이 있으면 검은 사람이 여자를 앉혀 골목 안쪽으로 끌고 간다.
        /// t(이 장면에서 흐른 시간)와 people(사람을 그릴지)을 사용하며, 벽, 골목, 가로등, 차, 두 사람을 그림에 더한다.
        /// </summary>
        private void DrawAlley(float t, bool people)
        {
            Backdrop(NIGHT);
            Box(-50f, 230f, WIDTH + 100f, 430f, WALL);
            for (int i = 0; i < 9; i++)
            {
                float x = 70f + i * 212f;
                if (x > 760f && x < 1070f) continue;
                Box(x, 292f, 92f, 72f, WALL_DARK);
            }
            Box(-50f, 660f, WIDTH + 100f, 440f, new Color32(26, 28, 35, 255), new Color32(15, 16, 21, 255));
            Box(-50f, 658f, WIDTH + 100f, 6f, new Color32(38, 40, 50, 255));

            // 골목은 화면 가운데에서 안쪽으로 깊어지고 그 안은 빛이 없다.
            Color32 mouth = new Color32(32, 34, 43, 255);
            Color32 deep = new Color32(5, 6, 8, 255);
            Box(860f, 300f, 200f, 362f, deep);
            Quad(new Vector2(860f, 300f), new Vector2(930f, 344f), new Vector2(930f, 640f), new Vector2(860f, 662f), mouth, deep, deep, mouth);
            Quad(new Vector2(1060f, 300f), new Vector2(990f, 344f), new Vector2(990f, 640f), new Vector2(1060f, 662f), mouth, deep, deep, mouth);
            Quad(new Vector2(860f, 662f), new Vector2(1060f, 662f), new Vector2(990f, 640f), new Vector2(930f, 640f), mouth, mouth, deep, deep);

            // 사람이 사라진 뒤에는 가로등이 가끔 떨린다.
            float flicker = !people && Hash(Mathf.FloorToInt(t * 12f) + 500) > 0.9f ? 0.7f : 1f;
            Glow(635f, 250f, 340f, 270f, Tint(LAMP, (byte)(84f * flicker)));
            Quad(new Vector2(615f, 252f), new Vector2(655f, 252f), new Vector2(1040f, 790f), new Vector2(250f, 790f), Tint(LAMP, 16));
            Glow(640f, 784f, 460f, 108f, Tint(LAMP, (byte)(100f * flicker)));
            Limb(new Vector2(540f, 664f), new Vector2(540f, 250f), 12f, 8f, POLE);
            Limb(new Vector2(540f, 254f), new Vector2(630f, 242f), 8f, 6f, POLE);
            Blob(634f, 246f, 22f, 12f, 0f, PALE, LAMP);

            Quad(new Vector2(1470f, 612f), new Vector2(1700f, 612f), new Vector2(1652f, 548f), new Vector2(1516f, 548f), CAR);
            Box(1400f, 610f, 380f, 96f, CAR);
            Box(1528f, 558f, 112f, 46f, WALL_DARK);
            Blob(1482f, 706f, 34f, 34f, 0f, BLACK, BLACK);
            Blob(1700f, 706f, 34f, 34f, 0f, BLACK, BLACK);

            if (people && t < 10.6f) DrawDragging(t);
        }

        /// <summary>
        /// 검은 사람이 쓰러진 여자에게 가방을 걸고, 앉혀서 골목 안쪽으로 끌고 가는 모습을 그린다.
        /// t(이 장면에서 흐른 시간)를 사용하며, 두 사람을 그림에 더한다. 골목에 들어갈수록 작아지고 어두워진다.
        /// </summary>
        private void DrawDragging(float t)
        {
            float sit = Ease(Mathf.Clamp01((t - 2.5f) / 1.5f));
            float drag = Mathf.Clamp01((t - 4f) / 6.5f);
            // 한 걸음씩 끊어서 끌고 간다.
            float pulled = (Mathf.Floor(drag * 9f) + Ease(Mathf.Repeat(drag * 9f, 1f))) / 9f;
            if (drag >= 1f) pulled = 1f;
            Vector2 hip = Vector2.Lerp(new Vector2(960f, 830f), new Vector2(960f, 648f), pulled);
            float size = Mathf.Lerp(1f, 0.5f, pulled);
            float dark = Mathf.Clamp01((pulled - 0.5f) / 0.42f);
            Color32 shadow = new Color32(3, 4, 6, 255);

            // 끌고 가는 동안 검은 사람은 여자의 뒤, 골목 쪽에 있다.
            float bend = Ease(Mathf.Clamp01((t - 1.2f) / 0.5f));
            float behind = Ease(Mathf.Clamp01((t - 2.5f) / 1.2f));
            Vector2 killerFoot = Vector2.Lerp(new Vector2(hip.x + 130f, hip.y + 12f), new Vector2(hip.x - 50f, hip.y + 26f), bend);
            killerFoot = Vector2.Lerp(killerFoot, new Vector2(hip.x, hip.y - 20f * size), behind);
            float killerHeight = 262f * size * (1f - 0.14f * bend);
            Vector2 killerShoulder = new Vector2(killerFoot.x, killerFoot.y - killerHeight * 0.8f);
            Color32 rim = Tint(LAMP, (byte)(120f * (1f - dark)));
            if (behind > 0.5f) DrawLitStander(killerFoot, killerHeight, rim);

            float tilt = (1f - sit) * 90f * Mathf.Deg2Rad;
            Vector2 up = new Vector2(-Mathf.Sin(tilt), -Mathf.Cos(tilt));
            Vector2 neck = hip + up * 112f * size;
            Vector2 head = hip + up * 136f * size + new Vector2(0f, sit * 12f * size);
            Color32 coat = Color32.Lerp(COAT, shadow, dark);
            Color32 legs = Color32.Lerp(LEGS, shadow, dark);
            Color32 hair = Color32.Lerp(HAIR, shadow, dark);

            // 앉으면 다리는 이쪽으로 뻗어 짧게 보이고 신발 바닥이 크게 보인다.
            Vector2 leftFoot = hip + Vector2.Lerp(new Vector2(150f, -6f), new Vector2(-26f, 38f), sit) * size;
            Vector2 rightFoot = hip + Vector2.Lerp(new Vector2(150f, 8f), new Vector2(26f, 38f), sit) * size;
            Limb(hip + new Vector2(-12f, 0f) * size, leftFoot, 30f * size, 26f * size, legs);
            Limb(hip + new Vector2(12f, 0f) * size, rightFoot, 30f * size, 26f * size, legs);
            Blob(leftFoot.x, leftFoot.y, 13f * size, (9f + 8f * sit) * size, 0f, hair, hair);
            Blob(rightFoot.x, rightFoot.y, 13f * size, (9f + 8f * sit) * size, 0f, hair, hair);
            Limb(neck + new Vector2(-30f, 8f) * size * sit, hip + new Vector2(-44f, 4f) * size * sit, 16f * size, 13f * size, coat);
            Limb(neck + new Vector2(30f, 8f) * size * sit, hip + new Vector2(44f, 4f) * size * sit, 16f * size, 13f * size, coat);
            Limb(hip, neck, 62f * size, 56f * size, coat);
            Blob(head.x, head.y, 24f * size, 25f * size, 0f, Color32.Lerp(SKIN, shadow, dark), Color32.Lerp(SKIN, shadow, dark));
            // 고개가 앞으로 떨어져 머리카락이 얼굴을 거의 가린다.
            Blob(head.x, head.y - (7f - 2f * sit) * size, 27f * size, (21f + 2f * sit) * size, 0f, hair, hair);

            if (t >= 1.8f)
            {
                // 가방은 목에 걸려 가슴 앞에 온다.
                Color32 bag = Color32.Lerp(BAG, shadow, dark);
                Vector2 chest = hip + up * 60f * size + new Vector2(0f, 8f * size * sit);
                Limb(neck + new Vector2(-18f, 0f) * size, chest + new Vector2(-14f, -12f) * size, 4f * size, 4f * size, bag);
                Limb(neck + new Vector2(18f, 0f) * size, chest + new Vector2(14f, -12f) * size, 4f * size, 4f * size, bag);
                Slab(chest.x, chest.y, 36f * size, 28f * size, 0f, bag);
            }

            if (behind <= 0.5f)
            {
                DrawLitStander(killerFoot, killerHeight, rim);
                return;
            }
            // 두 손은 여자의 양어깨를 잡는다.
            Limb(killerShoulder + new Vector2(-34f, 0f) * size, neck + new Vector2(-30f, 6f) * size, 20f * size, 16f * size, BLACK);
            Limb(killerShoulder + new Vector2(34f, 0f) * size, neck + new Vector2(30f, 6f) * size, 20f * size, 16f * size, BLACK);
        }

        /// <summary>
        /// 서 있는 검은 사람을 둘레의 가는 빛 테와 함께 그린다.
        /// foot(발 자리), height(키), rim(빛 테의 색과 투명도)을 사용하며, 빛 테와 검은 몸을 그림에 더한다.
        /// </summary>
        private void DrawLitStander(Vector2 foot, float height, Color32 rim)
        {
            _inflate = 2.5f;
            DrawStander(foot, height, rim);
            _inflate = 0f;
            DrawStander(foot, height, BLACK);
        }

        /// <summary>
        /// 서 있는 사람을 한 가지 색으로 그린다.
        /// foot(발 자리), height(키), color를 사용하며, 다리와 몸통, 머리를 그림에 더한다.
        /// </summary>
        private void DrawStander(Vector2 foot, float height, Color32 color)
        {
            Vector2 hip = new Vector2(foot.x, foot.y - height * 0.47f);
            Vector2 shoulder = new Vector2(foot.x, foot.y - height * 0.82f);
            Limb(new Vector2(foot.x - height * 0.07f, foot.y), hip, height * 0.1f, height * 0.12f, color);
            Limb(new Vector2(foot.x + height * 0.07f, foot.y), hip, height * 0.1f, height * 0.12f, color);
            Limb(hip, shoulder, height * 0.26f, height * 0.32f, color);
            Blob(foot.x, foot.y - height * 0.91f, height * 0.085f, height * 0.095f, 0f, color, color);
        }

        /// <summary>
        /// 눈높이에서 본 길의 바닥과 양쪽 벽을 그린다.
        /// horizon(길이 모이는 높이)을 사용하며, 바닥, 차도, 벽을 그림에 더한다.
        /// </summary>
        private void DrawStreetShell(float horizon)
        {
            Box(-200f, horizon, WIDTH + 400f, HEIGHT - horizon + 300f, GROUND);
            Quad(new Vector2(930f, horizon), new Vector2(990f, horizon), new Vector2(1760f, HEIGHT + 200f), new Vector2(160f, HEIGHT + 200f), ROAD);
            Quad(new Vector2(-200f, horizon - 420f), new Vector2(880f, horizon - 25f), new Vector2(880f, horizon), new Vector2(-200f, horizon + 430f), WALL_DARK, WALL, WALL, WALL_DARK);
            Quad(new Vector2(WIDTH + 200f, horizon - 420f), new Vector2(1040f, horizon - 25f), new Vector2(1040f, horizon), new Vector2(WIDTH + 200f, horizon + 430f), WALL_DARK, WALL, WALL, WALL_DARK);
        }

        /// <summary>
        /// 걷는 사람 하나를 그린다.
        /// x와 foot(발 자리), height(키), color, phase(걸음 위상)를 사용하며, 두 다리와 몸통, 머리를 그림에 더한다.
        /// </summary>
        private void Person(float x, float foot, float height, Color32 color, float phase)
        {
            float hip = foot - height * 0.48f;
            float shoulder = foot - height * 0.82f;
            float swing = Mathf.Sin(phase) * height * 0.12f;
            Limb(new Vector2(x, hip), new Vector2(x + swing, foot), height * 0.1f, height * 0.07f, color);
            Limb(new Vector2(x, hip), new Vector2(x - swing, foot), height * 0.1f, height * 0.07f, color);
            Box(x - height * 0.11f, shoulder, height * 0.22f, hip - shoulder + height * 0.04f, color);
            Blob(x, shoulder - height * 0.1f, height * 0.085f, height * 0.095f, 0f, color, color);
        }

        /// <summary>
        /// 걸어갈수록 다가오는 사물의 거리를 구한다.
        /// walked(걸은 시간), speed(다가오는 빠르기), spacing(사물 사이 거리), index(멀리서부터의 순서), near(가장 가까운 거리)를 사용하며, 거리(1이 기준)를 반환한다.
        /// </summary>
        private static float Approach(float walked, float speed, float spacing, int index, float near)
        {
            return near + Mathf.Repeat(-walked * speed, spacing) + index * spacing;
        }

        /// <summary>
        /// 길 위의 한 점이 화면에서 보이는 자리를 구한다.
        /// side(길 가운데에서 옆으로 벗어난 거리)와 distance(앞쪽 거리)를 사용하며, 화면 좌표를 반환한다.
        /// </summary>
        private static Vector2 Ground(float side, float distance)
        {
            return new Vector2(960f + side / distance, HORIZON + 300f / distance);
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

        /// <summary>
        /// 양 끝이 올라간 초승달 모양의 웃는 입을 그린다.
        /// 가운데 자리(centerX, centerY), width(너비), rise(양 끝이 올라간 높이), thickness(가운데 두께), color를 사용하며, 띠 모양 사각형들을 그림에 더한다.
        /// </summary>
        private void Crescent(float centerX, float centerY, float width, float rise, float thickness, Color32 color)
        {
            const int SEGMENTS = 18;
            for (int i = 0; i < SEGMENTS; i++)
            {
                float left = -1f + i * 2f / SEGMENTS;
                float right = -1f + (i + 1) * 2f / SEGMENTS;
                Quad(new Vector2(centerX + left * width * 0.5f, centerY - rise * left * left),
                    new Vector2(centerX + right * width * 0.5f, centerY - rise * right * right),
                    new Vector2(centerX + right * width * 0.5f, centerY + thickness - (rise + thickness) * right * right),
                    new Vector2(centerX + left * width * 0.5f, centerY + thickness - (rise + thickness) * left * left), color);
            }
        }
    }
}
