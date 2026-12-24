using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>수사 단말에서 사용하는 도트 그림과 각 그림의 클릭 기준점을 보관한다.</summary>
    internal sealed class CrtCursorSet
    {
        internal enum Shape { Default, Arrow, Point, Grip, Text, Wait, SizeWide, SizeTall, SizeRising, SizeFalling }

        private const int SIZE = 16;
        private readonly Dictionary<Shape, (Texture2D texture, Vector2 hotspot, Vector2Int[] dots)> _images = new();
        private readonly int _scale;
        private Shape _current;

        /// <summary>도트 배율 scale을 적용해 모양별 커서 그림과 클릭점을 준비한다.</summary>
        internal CrtCursorSet(int scale)
        {
            _scale = scale;
            string[] arrow =
            {
                "#",
                "##",
                "#w#",
                "#ww#",
                "#www#",
                "#wwww#",
                "#wwwww#",
                "#wwwwww#",
                "#wwwwwww#",
                "#wwwwssss#",
                "#wwws#####",
                "#ws#ws#",
                "##.#ww#",
                "#...#ws#",
                "....#ss#",
                ".....##"
            };
            Add(Shape.Arrow, 0, 0, arrow);

            string[] point =
            {
                ".....##",
                "....#ww#",
                "....#ww#",
                "....#ww#",
                "....#ww###",
                "....#ww#ww###",
                "....#ww#ww#ws##",
                ".##.#ww#ww#ww#s#",
                "#ww##wwwwwwww#s#",
                ".#ww#wwwwwwwwws#",
                "..#wwwwwwwwwwws#",
                "...#wwwwwwwwwss#",
                "....#wwwwwwwss#",
                ".....#sssssss#",
                ".....#wwwwaas#",
                ".....#########"
            };
            Add(Shape.Point, 5, 0, point);
            // 가리키는 손과 같은 손등이 보이고, 손가락을 접어 잡은 모양이다.
            Add(Shape.Grip, 7, 7, new[]
            {
                "",
                "",
                "",
                "",
                "",
                "....##.##.##",
                "...#ww#ww#ww###",
                "...#ww#ww#ww#ws#",
                "..##ww#ww#ww#ws#",
                ".#w#wwwwwwwwwws#",
                ".#wwwwwwwwwwwws#",
                "..#wwwwwwwwwwss#",
                "...#wwwwwwwwss#",
                "....#ssssssss#",
                "....#wwwwwaas#",
                "....##########"
            });
            Add(Shape.Text, 7, 7, new[]
            {
                "...####..####",
                "...#ww####ww#",
                "...###wwww###",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "......#ww#",
                "...###wwww###",
                "...#ww####ww#",
                "...####..####"
            });
            Add(Shape.Wait, 7, 7, new[]
            {
                "..############",
                "..#wwwwwwwwss#",
                "..############",
                "...#wwwwwwws#",
                "...#waaaaaas#",
                "....#waaaas#",
                ".....#waas#",
                "......#aa#",
                "......#wa#",
                ".....#wwas#",
                "....#wwawws#",
                "...#wwaaaaws#",
                "...#aaaaaaas#",
                "..############",
                "..#wwwwwwwwss#",
                "..############"
            });
            Add(Shape.SizeWide, 7, 7, new[]
            {
                "",
                "",
                "",
                "",
                "...###....###",
                "..##w#....#w##",
                ".##ww######ww##",
                ".#wwwwwwwwwwww#",
                ".##ww######ww##",
                "..##w#....#w##",
                "...###....###"
            });
            Add(Shape.SizeTall, 7, 7, new[]
            {
                "",
                "......###",
                ".....##w##",
                "....##www##",
                "....#wwwww#",
                "....###w###",
                "......#w#",
                "......#w#",
                "......#w#",
                "......#w#",
                "....###w###",
                "....#wwwww#",
                "....##www##",
                ".....##w##",
                "......###"
            });
            Add(Shape.SizeRising, 7, 7, new[]
            {
                "",
                "",
                "........######",
                "........#wwww#",
                "........##www#",
                "........##www#",
                ".......##w##w#",
                "......##w#####",
                "..#####w##",
                "..#w##w##",
                "..#www##",
                "..#www##",
                "..#wwww#",
                "..######"
            });
            Add(Shape.SizeFalling, 7, 7, new[]
            {
                "",
                "",
                "..######",
                "..#wwww#",
                "..#www##",
                "..#www##",
                "..#w##w##",
                "..#####w##",
                "......##w#####",
                ".......##w##w#",
                "........##www#",
                "........##www#",
                "........#wwww#",
                "........######"
            });
        }

        /// <summary>rows의 도트 그림을 텍스처로 만들고 왼쪽 위 기준 x, y를 shape의 클릭점으로 등록한다.</summary>
        private void Add(Shape shape, int x, int y, string[] rows)
        {
            int width = SIZE * _scale;
            Color32[] pixels = new Color32[width * width];
            List<Vector2Int> dots = new List<Vector2Int>();
            Color32 blue = new Color32(79, 210, 255, 255);
            for (int row = 0; row < rows.Length; row++)
            {
                for (int col = 0; col < rows[row].Length; col++)
                {
                    Color32 color = rows[row][col] switch
                    {
                        '#' => new Color32(9, 15, 24, 255),
                        'w' => new Color32(255, 255, 250, 255),
                        's' => new Color32(171, 194, 207, 255),
                        'a' => blue,
                        _ => default
                    };
                    if (color.a == 0) continue;
                    int screenY = SIZE - 1 - row;
                    dots.Add(new Vector2Int(col, screenY));
                    int start = screenY * _scale * width + col * _scale;
                    for (int dy = 0; dy < _scale; dy++)
                        for (int dx = 0; dx < _scale; dx++)
                            pixels[start + dy * width + dx] = color;
                }
            }

            Texture2D texture = new Texture2D(width, width, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };
#if UNITY_EDITOR
            // 편집기에만 있는 속성이라 빌드에서는 뺀다.
            texture.alphaIsTransparency = true;
#endif
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _images.Add(shape, (texture, new Vector2(x, y) * _scale, dots.ToArray()));
        }

        /// <summary>마우스 위치 point에 shape를 놓았을 때 외곽 픽셀이 차지하는 화면 좌표를 모두 반환한다.</summary>
        internal Vector2[] ScreenPixels(Shape shape, Vector2 point)
        {
            Vector2[] pixels = new Vector2[_images[shape].dots.Length * _scale * _scale];
            // 클릭점은 그림 왼쪽 위에서 재고 점은 아래에서 재므로 세로 기준을 맞춘다.
            Vector2 corner = point - new Vector2(_images[shape].hotspot.x, SIZE * _scale - 1f - _images[shape].hotspot.y);
            int index = 0;
            foreach (Vector2Int dot in _images[shape].dots)
                for (int y = 0; y < _scale; y++)
                    for (int x = 0; x < _scale; x++)
                        pixels[index++] = corner + new Vector2(dot.x * _scale + x, dot.y * _scale + y);
            return pixels;
        }

        /// <summary>요청한 shape가 달라지면 마우스 그림과 클릭점을 함께 교체하고 기본 상태에서는 시스템 커서로 되돌린다.</summary>
        internal void Show(Shape shape)
        {
            if (_current == shape) return;
            _current = shape;
            if (shape == Shape.Default)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                return;
            }
            var image = _images[shape];
            Cursor.SetCursor(image.texture, image.hotspot, CursorMode.Auto);
        }

        /// <summary>준비한 커서 그림을 모두 해제하고 보관 목록을 비운다.</summary>
        internal void Release()
        {
            foreach (var image in _images.Values) Object.Destroy(image.texture);
            _images.Clear();
        }
    }
}
