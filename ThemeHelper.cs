namespace SnakeCore
{
    using System;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Collections.Generic;

    public static class ThemeHelper
    {
        private static Color GetColor(string colorName)
        {
            Color color  = Color.FromName(colorName);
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
            Color darkColor = Color.FromArgb(r,g,b);
            return darkColor;
        }

        public static Brush GetBrush(string colorName)
        {
            Color color = GetColor(colorName);
            Brush brush = new SolidBrush(color);
            return brush;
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
            return new Rectangle(px,py,size,size);
        }

        public static Rectangle GetInterpolatedRect(Point previous, Point current, float progress, int cellSize)
        {
            if (Math.Abs(current.X - previous.X) > 1 || Math.Abs(current.Y - previous.Y) > 1)
                return GetCellRect(current.X, current.Y, cellSize);
            float interpX = previous.X + (current.X - previous.X) * progress;
            float interpY = previous.Y + (current.Y - previous.Y) * progress;

            return GetCellRect(interpX, interpY, cellSize);
        }

        public static Rectangle[] GetSnakeRibbonRects(SnakeEntity snake, int cellSize, int padding)
        {
            List<Rectangle> nodes = new List<Rectangle>();
            List<Rectangle> result = new List<Rectangle>();

            for (int i = 0; i < snake.Body.Count; i++)
            {
                if (i == 0)
                {
                    nodes.Add(GetInterpolatedRect(snake.PreviousBody[i], snake.Body[i], snake.MoveProgress, cellSize));
                }

                else if (i == snake.Body.Count - 1)
                {
                    if (snake.Body.Count == snake.PreviousBody.Count)
                    {
                        nodes.Add(GetCellRect(snake.Body[i].X, snake.Body[i].Y, cellSize));
                        nodes.Add(GetInterpolatedRect(snake.PreviousBody[i], snake.Body[i], snake.MoveProgress, cellSize));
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
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                Rectangle A = nodes[i];
                Rectangle B = nodes[i+1];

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