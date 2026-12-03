namespace SnakeCore
{
    using System;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Collections.Generic;

    public static class ThemeHelper
    {
        private static SolidBrush _gradientBrush = new SolidBrush(Color.White);

        private static Color GetColor(string colorName)
        {
            Color color = Color.FromName(colorName);
            if (color.IsKnownColor)
            {
                return color;
            }
            return Color.White;
        }

        private static Color GetDarkerColor(Color color, float factor = 0.6f)
        {
            int r = Math.Max(0, Math.Min(255, (int)(color.R * factor)));
            int g = Math.Max(0, Math.Min(255, (int)(color.G * factor)));
            int b = Math.Max(0, Math.Min(255, (int)(color.B * factor)));
            Color darkColor = Color.FromArgb(r, g, b);
            return darkColor;
        }

        public static Brush GetBrush(string colorName)
        {
            Color color = GetColor(colorName);
            Brush brush = new SolidBrush(color);
            return brush;
        }

        public static void DrawSnake(Graphics g, SnakeEntity snake, int cellSize, Brush outlineBrush)
        {
            if (snake == null || snake.Body.Count == 0) return;
            Rectangle[] outerRects = GetSnakeRibbonRects(snake, cellSize, 0);
            if (outerRects.Length == 0) return;
            g.FillRectangles(outlineBrush, outerRects);


            List<Rectangle> nodes = GetSnakeNodes(snake, cellSize);
            if (nodes.Count == 1)
            {
                Rectangle singleRect = new Rectangle(nodes[0].X + 2, nodes[0].Y + 2, cellSize - 5, cellSize - 5);
                g.FillRectangle(GetGradientBrush(snake.BodyColor.ToString(), 0f), singleRect);
            }
            else
            {
                for (int i = nodes.Count - 2; i >= 0; i--)
                {
                    Rectangle A = nodes[i];
                    Rectangle B = nodes[i + 1];
                    PointF p1 = new PointF(A.X + A.Width / 2f, A.Y + A.Height / 2f);
                    PointF p2 = new PointF(B.X + B.Width / 2f, B.Y + B.Height / 2f);

                    if (p1 == p2 || Math.Abs(p1.X - p2.X) > cellSize || Math.Abs(p1.Y - p2.Y) > cellSize) continue;

                    float t1 = (float)i / (nodes.Count - 1);
                    float t2 = (float)(i + 1) / (nodes.Count - 1);
                    Color color1 = GetGradientColor(snake.BodyColor.ToString(), t1);
                    Color color2 = GetGradientColor(snake.BodyColor.ToString(), t2);

                    using (LinearGradientBrush brush = new LinearGradientBrush(p1, p2, color1, color2))
                    {
                        brush.WrapMode = WrapMode.TileFlipXY;
                        using (Pen pen = new Pen(brush, cellSize - 5))
                        {
                            pen.StartCap = LineCap.Square;
                            pen.EndCap = LineCap.Square;
                            g.DrawLine(pen, p1, p2);
                        }
                    }
                }
            }

        }

        private static Color GetGradientColor(string colorName, float t)
        {
            Color baseColor = GetColor(colorName);
            Color tailColor = Color.FromArgb((int)(baseColor.R + (255 - baseColor.R) * 0.3f), (int)(baseColor.G + (255 - baseColor.G) * 0.3f), (int)(baseColor.B + (255 - baseColor.B) * 0.3f));
            Color headColor = GetDarkerColor(baseColor, 0.75f);
            int r = Math.Max(0, Math.Min(255, (int)(headColor.R + (tailColor.R - headColor.R) * t)));
            int g = Math.Max(0, Math.Min(255, (int)(headColor.G + (tailColor.G - headColor.G) * t)));
            int b = Math.Max(0, Math.Min(255, (int)(headColor.B + (tailColor.B - headColor.B) * t)));
            return Color.FromArgb(r, g, b);
        }

        public static Brush GetGradientBrush(string colorName, float t)
        {
            _gradientBrush.Color = GetGradientColor(colorName, t);
            return _gradientBrush;
        }

        public static Pen GetDarkerPen(string colorName, float width = 2f)
        {
            Color color = GetColor(colorName);
            Color darkColor = GetDarkerColor(color);
            Pen pen = new Pen(darkColor, width);
            pen.Alignment = PenAlignment.Inset;
            return pen;
        }

        public static Brush GetDarkerBrush(string colorName)
        {
            Color color = GetColor(colorName);
            Color darkColor = GetDarkerColor(color);
            Brush brush = new SolidBrush(darkColor);
            return brush;
        }

        public static Point[] GetDiamondPoints(float x, float y, int cellSize/*координаты клетки на сетке*/)
        {
            int size = cellSize - 1;
            int halfCell = size / 2;
            int px = (int)(x * cellSize) + 1;
            int py = (int)(y * cellSize) + 1;
            return new Point[] {
                new Point(px + halfCell, py),
                new Point(px + size, py + halfCell),
                new Point(px + halfCell, py + size),
                new Point(px, py + halfCell)
            };
        }


        public static Rectangle GetCellRect(float x, float y, int cellSize)
        {
            int px = (int)(x * cellSize) + 1; //+2 |
            int py = (int)(y * cellSize) + 1; //+2 | => для более заметных отступов
            int size = cellSize - 1; //-3   |
            return new Rectangle(px, py, size, size);
        }

        public static Rectangle GetInterpolatedRect(Point previous, Point current, float progress, int cellSize)
        {
            if (Math.Abs(current.X - previous.X) > 1 || Math.Abs(current.Y - previous.Y) > 1)
                return GetCellRect(current.X, current.Y, cellSize);
            float interpX = previous.X + (current.X - previous.X) * progress;
            float interpY = previous.Y + (current.Y - previous.Y) * progress;

            return GetCellRect(interpX, interpY, cellSize);
        }

        private static List<Rectangle> GetSnakeNodes(SnakeEntity snake, int cellSize)
        {
            if (snake == null || snake.Body.Count == 0) return new List<Rectangle>();
            List<Rectangle> nodes = new List<Rectangle>();
            List<Point> prevBody = snake.PreviousBody.Count > 0 ? snake.PreviousBody : snake.Body;
            for (int i = 0; i < snake.Body.Count; i++)
            {
                if (i == 0)
                {
                    nodes.Add(GetInterpolatedRect(prevBody[i], snake.Body[i], snake.MoveProgress, cellSize));
                }

                else if (i == snake.Body.Count - 1)
                {
                    if (snake.Body.Count == prevBody.Count && snake.PreviousBody.Count > 0)
                    {
                        nodes.Add(GetCellRect(snake.Body[i].X, snake.Body[i].Y, cellSize));
                        nodes.Add(GetInterpolatedRect(prevBody[i], snake.Body[i], snake.MoveProgress, cellSize));
                    }
                    else
                    {
                        nodes.Add(GetCellRect(snake.Body[i].X, snake.Body[i].Y, cellSize));
                    }
                }

                else
                {
                    nodes.Add(GetCellRect(snake.Body[i].X, snake.Body[i].Y, cellSize));
                }
            }
            return nodes;
        }

        public static Rectangle[] GetSnakeRibbonRects(SnakeEntity snake, int cellSize, int padding)
        {
            List<Rectangle> nodes = GetSnakeNodes(snake, cellSize);
            List<Rectangle> result = new List<Rectangle>();

            if (nodes.Count == 1)
            {
                result.Add(new Rectangle(nodes[0].X + padding, nodes[0].Y + padding, cellSize - 1 - padding * 2, cellSize - 1 - padding * 2));
                return result.ToArray();
            }

            for (int i = 0; i < nodes.Count - 1; i++)
            {
                Rectangle A = nodes[i];
                Rectangle B = nodes[i + 1];

                if (Math.Abs(A.X - B.X) > cellSize || Math.Abs(A.Y - B.Y) > cellSize)
                {
                    Rectangle rectA = new Rectangle(A.X + padding, A.Y + padding, cellSize - 1 - padding * 2, cellSize - 1 - padding * 2);
                    Rectangle rectB = new Rectangle(B.X + padding, B.Y + padding, cellSize - 1 - padding * 2, cellSize - 1 - padding * 2);
                    result.Add(rectA);
                    result.Add(rectB);
                }
                else
                {
                    int left = Math.Min(A.X, B.X);
                    int top = Math.Min(A.Y, B.Y);
                    int width = Math.Max(A.X, B.X) - left + cellSize - 1;
                    int height = Math.Max(A.Y, B.Y) - top + cellSize - 1;
                    Rectangle rect = new Rectangle(left + padding, top + padding, width - padding * 2, height - padding * 2);
                    result.Add(rect);
                }
            }
            return result.ToArray();
        }
    }
}