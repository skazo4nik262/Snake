namespace SnakeCore
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;
    public static class BotAI
    {
        private static Random rnd = new Random();

        public static SnakeEntity CreateBot(Point botStartPosition, SnakeColor color, Direction dir)
        {
            SnakeEntity bot = new SnakeEntity();
            bot.BodyColor = color;
            bot.Body.Add(botStartPosition);
            bot.PreviousBody = new List<Point>(bot.Body);
            bot.CurrentDirection = dir;
            switch (color)
            {
                case SnakeColor.Purple:
                    bot.PendingGrowth += 3;
                    bot.StepDuration = 140f;
                    bot.ScoreMultiplier = 5;
                    break;
                case SnakeColor.Pink:
                    bot.PendingGrowth += 7;
                    bot.StepDuration = 140f;
                    bot.ScoreMultiplier = 20;
                    break;
                case SnakeColor.Yellow:
                    bot.PendingGrowth += 2;
                    bot.StepDuration = 60f;
                    bot.ScoreMultiplier = 350;
                    break;
                case SnakeColor.Red:
                    bot.PendingGrowth += 11;
                    bot.StepDuration = 120f;
                    bot.ScoreMultiplier = 50;
                    break;
                case SnakeColor.Black:
                    bot.PendingGrowth += 19;
                    bot.StepDuration = 100f;
                    bot.ScoreMultiplier = 100;
                    break;
                case SnakeColor.Cyan:
                    bot.PendingGrowth += 23;
                    bot.StepDuration = 85f;
                    bot.ScoreMultiplier = 150;
                    break;

            }
            return bot;
        }

        public static void ChooseNextDirection(SnakeEntity bot, GameEngine engine)
        {
            Direction nextDir;
            Direction[] directions = (Direction[])Enum.GetValues(typeof(Direction));
            List<Direction> possibleDirections = new List<Direction>();
            int nextX = 0;
            int nextY = 0;
            foreach (Direction dir in directions)
            {
                nextX = bot.Body[0].X;
                nextY = bot.Body[0].Y;
                if(dir == Direction.Up) nextY--;
                else if(dir == Direction.Down) nextY++;
                else if(dir == Direction.Left) nextX--;
                else if(dir == Direction.Right) nextX++;

                if(!engine.WrapWalls && (nextX < 0 || nextX >= engine.GridWidth || nextY < 0 || nextY >= engine.GridHeight))
                {
                    continue;
                }

                else if (engine.WrapWalls)
                {
                    if (nextX < 0) nextX = engine.GridWidth - 1;
                    else if (nextX >= engine.GridWidth) nextX = 0;
                    else if (nextY < 0 ) nextY = engine.GridHeight -1;
                    else if (nextY >= engine.GridHeight) nextY = 0;
                }
                
                if (engine.Obstacles.Any(s=>s.X == nextX && s.Y == nextY) || engine.Player.Body.Any(s=>s.X == nextX && s.Y == nextY) || bot.Body.Any(s=>s.X == nextX && s.Y == nextY) || engine.Enemies.Any(e=>e.Body.Any(s=>s.X == nextX && s.Y == nextY)))
                    continue;
                
                if(bot.CheckDirectionPossible(dir))
                {
                    possibleDirections.Add(dir);
                }
            }
            if (possibleDirections.Count == 0) return;
            nextDir = possibleDirections[rnd.Next(0,possibleDirections.Count)];
            
            Point? target = null;



            Food food = ChooseNearestFood(bot.Body[0], engine.Foods);
            switch(bot.BodyColor)
            {
                case SnakeColor.Purple:
                    if (food != null)
                        target = new Point(){X = food.X, Y = food.Y};
                    break;
                
                case SnakeColor.Pink:
                    if (food != null)
                        target = new Point(){X = food.X, Y = food.Y};
                    break;
                
                case SnakeColor.Red:
                    target = engine.Player.Body[0];
                    break;
                case SnakeColor.Black:
                    target = engine.Player.Body[0];
                    break;
                case SnakeColor.Cyan:
                    target = engine.Player.Body[0];
                    break;
            }
            if (target != null)
            {
                Direction bestDir = nextDir;
                float minDist = 100000f;
                foreach (Direction dir in possibleDirections)
                {
                    nextX = bot.Body[0].X;
                    nextY = bot.Body[0].Y;
                    if(dir == Direction.Up) nextY--;
                    else if(dir == Direction.Down) nextY++;
                    else if(dir == Direction.Left) nextX--;
                    else if(dir == Direction.Right) nextX++;

                    if (engine.WrapWalls)
                    {
                        if (nextX < 0) nextX = engine.GridWidth - 1;
                        else if (nextX >= engine.GridWidth) nextX = 0;
                        else if (nextY < 0 ) nextY = engine.GridHeight -1;
                        else if (nextY >= engine.GridHeight) nextY = 0;
                    }

                    float dist = ManhattanDistance(target.Value.X, target.Value.Y, nextX, nextY);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        bestDir = dir;
                    }

                }
                nextDir = bestDir;
            }
            bot.ChangeDirection(nextDir);
        }

        private static Food ChooseNearestFood(Point head, List<Food> foods)
        {
            if (foods.Count == 0) return null;
            Food resultFood = new Food();
            float min = 10000f;
            for (int i = 0; i < foods.Count; i++)
            {
                Food food = foods[i];
                float dist = ManhattanDistance(food.X, food.Y, head.X, head.Y);
                if (dist < min)
                {
                    min = dist;
                    resultFood = food;
                }
            }
            return resultFood;
        }

        private static float ManhattanDistance(int targetX, int targetY, int startX, int startY)
        {
            return Math.Abs(startX - targetX) + Math.Abs(startY - targetY);
        }
    }
}