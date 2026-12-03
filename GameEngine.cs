namespace SnakeCore
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;
    using System.IO;

    public class Food
    {
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsBonus { get; set; }
        public int VerticalDir { get; set; }
        public int PreviousY { get; set; }
        public float MoveProgress { get; set; }
        public float StepDuration { get; set; }
        public Food()
        {
            StepDuration = 120f;
            MoveProgress = 0f;
            VerticalDir = 0;
        }
    }

    public enum Direction { Up, Down, Left, Right }

    public class GameEngine
    {
        public int GridWidth { get; private set; }
        public int GridHeight { get; private set; }

        public SnakeEntity Player { get; private set; }

        public List<Point> Obstacles { get; private set; }

        public List<Food> Foods { get; private set; }

        public List<SnakeEntity> Enemies { get; private set; }

        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public bool IsGameOver { get; private set; }

        public event Action OnScoreChanged;
        public event Action OnGameOver;


        private Random rnd = new Random();
        private string _highScorePath;
        private float foodSpawnTimer;
        private float enemySpawnTimer;
        private const int MaxFoods = 10;
        private readonly HashSet<(SnakeEntity, SnakeEntity)> _resolvedPairs = new HashSet<(SnakeEntity, SnakeEntity)>();
        private static (SnakeEntity, SnakeEntity) PairKey(SnakeEntity a, SnakeEntity b)
        {
            return a.GetHashCode() <= b.GetHashCode() ? (a, b) : (b, a);
        }

        public GameEngine(int width, int height, string highScorePath)
        {
            foodSpawnTimer = 5000f;
            enemySpawnTimer = 10000f;
            _highScorePath = highScorePath;
            Player = new SnakeEntity();
            Foods = new List<Food>();
            Obstacles = new List<Point>();
            Enemies = new List<SnakeEntity>();
            GridHeight = height;
            GridWidth = width;
            try
            {
                if (File.Exists(highScorePath))
                {
                    int savedScore;
                    if (int.TryParse(File.ReadAllText(highScorePath), out savedScore)) HighScore = savedScore;
                }
            }
            catch { HighScore = 0; }
            Reset();
        }

        public void Reset()
        {
            IsGameOver = false;
            Score = 0;
            foodSpawnTimer = 5000f;
            enemySpawnTimer = 10000f;

            Obstacles.Clear();
            Foods.Clear();
            Enemies.Clear();

            Player = new SnakeEntity();
            GeneratePlayerSnake();
            GenerateObstacles();
            SpawnFood();



            if (OnScoreChanged != null) { OnScoreChanged.Invoke(); }
        }



        public void Update(float deltaTime)
        {
            _resolvedPairs.Clear();

            if (IsGameOver) return;

            foodSpawnTimer -= deltaTime;
            enemySpawnTimer -= deltaTime;

            if (enemySpawnTimer <= 0f)
            {
                enemySpawnTimer = 10000f;
                SpawnEnemy();
            }

            if (foodSpawnTimer <= 0f)
            {
                foodSpawnTimer = 5000f;
                if (Foods.Count < 10) SpawnFood();
            }

            foreach (Food food in Foods.Where(s => s.IsBonus).ToList())
            {
                if (Player.Body.Count == 0) continue;

                int nextY = food.Y + food.VerticalDir;
                if (!CanBonusMoveTo(food.X, nextY, food))
                {
                    food.VerticalDir *= -1;
                    nextY = food.Y + food.VerticalDir;
                }

                if (CanBonusMoveTo(food.X, nextY, food))
                {
                    food.PreviousY = food.Y;
                    food.Y = nextY;
                }

                food.MoveProgress += deltaTime / food.StepDuration / 2;
                if (food.MoveProgress >= 1.0f)
                {
                    food.MoveProgress -= 1.0f;
                    if (food.X == Player.Body[0].X && food.Y == Player.Body[0].Y)
                    {
                        Score += GetBaseScore() * 10;
                        Player.PendingGrowth += 4;
                        Foods.Remove(food);
                        if (OnScoreChanged != null) { OnScoreChanged.Invoke(); }
                    }
                }
            }

            if (Player.UpdateProgress(deltaTime))
            {
                Player.MoveStep(GridWidth, GridHeight);

                if (!Player.IsAlive) { EndGame(); return; }

                Point head = Player.Body[0];

                if (Obstacles.Any(s => s == head)) { EndGame(); return; }

                foreach (SnakeEntity bot in Enemies.ToList())
                {
                    ResolveHeadToHead(Player, bot);
                    if (!bot.IsAlive) KillBot(bot);
                    if (!Player.IsAlive) { EndGame(); return; }
                }

                if (!Player.IsAlive || Player.Body.Count == 0 ) { EndGame(); return; }
                head = Player.Body[0];

                if (HitsEnemyBody(head, deltaTime)) { EndGame(); return; }

                Food eatenFood = Foods.FirstOrDefault(s => s.X == head.X && s.Y == head.Y);
                if (eatenFood != null)
                {
                    Foods.Remove(eatenFood);
                    if (eatenFood.IsBonus == false) { Score += GetBaseScore(); }
                    else { Score += GetBaseScore() * 10; Player.PendingGrowth += 4; }

                    if (OnScoreChanged != null) { OnScoreChanged.Invoke(); }
                }
                else
                {
                    if (Player.PendingGrowth > 0) Player.PendingGrowth--;
                    else Player.RemoveTail();
                }
            }

            foreach (SnakeEntity bot in Enemies.ToList())
            {
                if (!bot.IsAlive || bot.Body.Count == 0) continue;
                if (bot.UpdateProgress(deltaTime) == false) continue;
                else
                {

                    BotAI.ChooseNextDirection(bot, this);
                    bot.MoveStep(GridWidth, GridHeight);
                    Point head = bot.Body[0];
                    if (!bot.IsAlive)
                    {
                        KillBot(bot);
                        continue;
                    }

                    ResolveHeadToHead(bot, Player);
                    if (!bot.IsAlive) { KillBot(bot); continue; }
                    foreach (SnakeEntity other in Enemies.Where(s => s != bot).ToList())
                    {
                        ResolveHeadToHead(bot, other);
                        if (!bot.IsAlive) { KillBot(bot); }
                        if (!other.IsAlive) { KillBot(other); }
                    }
                    if (!Player.IsAlive) { EndGame(); return; }
                    if (!bot.IsAlive) { KillBot(bot); continue; }

                    if (Enemies.Any(e => e != bot && e.Body.Skip(1).Any(s => s == head)))
                    {
                        KillBot(bot);
                        continue;
                    }
                    if (Player.Body.Skip(1).Any(s => s == head))
                    {
                        KillBot(bot);
                        continue;
                    }
                    if (Obstacles.Any(s => s == head))
                    {
                        KillBot(bot);
                        continue;
                    }
                    else
                    {
                        Food eatenFood = Foods.FirstOrDefault(s => s.X == head.X && s.Y == head.Y);
                        if (eatenFood != null)
                        {
                            Foods.Remove(eatenFood);
                            if (eatenFood.IsBonus == false) { continue; }
                            else { bot.PendingGrowth += 2; }
                        }
                        else
                        {
                            if (bot.PendingGrowth > 0) bot.PendingGrowth--;
                            else bot.RemoveTail();
                        }
                    }
                }
            }
        }


        public string GetStatusTitle()
        {
            return string.Format("Snake | Счёт: {0} | Рекорд: {1}", Score, HighScore);
        }

        private bool HitsEnemyBody(Point head, float deltaTime)
        {
            foreach (SnakeEntity e in Enemies)
            {
                if (!e.IsAlive || e.Body.Count == 0) continue;

                if (e.Body.Take(e.Body.Count - 1).Skip(1).Any(s => s == head))
                    return true;

                if (e.Body[e.Body.Count - 1] == head)
                {
                    bool tailWillMove = WillMoveThisTick(e, deltaTime) && e.PendingGrowth == 0;
                    if (!tailWillMove) return true;
                }
            }
            return false;
        }

        private bool WillMoveThisTick(SnakeEntity s, float deltaTime)
        {
            float boost = s.IsBoosting ? 2f : 1f;
            return s.MoveProgress + deltaTime * boost / s.StepDuration >= 1f;
        }

        private bool CanBonusMoveTo(int x, int y, Food food)
        {
            if (x < 0 || x >= GridWidth || y < 0 || y >= GridHeight) return false;

            Point cell = new Point(x, y);
            if (Obstacles.Contains(cell)) return false;
            if (Player.Body.Skip(1).Any(s => s == cell)) return false;
            if (Enemies.Any(e => e.Body.Contains(cell))) return false;
            if (Foods.Any(f => f != food && f.X == x && f.Y == y)) return false;
            return true;
        }

        private void ResolveHeadToHead(SnakeEntity a, SnakeEntity b)
        {
            if (!a.IsAlive || a.Body.Count == 0) { a.IsAlive = false; return; }
            if (!b.IsAlive || b.Body.Count == 0) { b.IsAlive = false; return; }

            bool swapped =
                a.PreviousBody.Count > 0 && b.PreviousBody.Count > 0 &&
                a.Body[0] == b.PreviousBody[0] &&
                b.Body[0] == a.PreviousBody[0];

            if (!swapped && a.Body[0] != b.Body[0]) return;

            var key = PairKey(a, b);
            if (!_resolvedPairs.Add(key)) return;

            a.Body.RemoveAt(0);
            a.RemoveTail();
            a.PreviousBody = new List<Point>(a.Body);
            if (a.Body.Count < 1) a.IsAlive = false;

            b.Body.RemoveAt(0);
            b.RemoveTail();
            b.PreviousBody = new List<Point>(b.Body);
            if (b.Body.Count < 1) b.IsAlive = false;

            if (OnScoreChanged != null) OnScoreChanged.Invoke();
        }

        private bool TryAddFood(Point cell, bool isBonus = false)
        {
            if (Foods.Count >= MaxFoods) return false;
            if (Foods.Any(f => f.X == cell.X && f.Y == cell.Y)) return false;
            if (Obstacles.Contains(cell)) return false;
            if (Player.Body.Contains(cell)) return false;
            if (Enemies.Any(e => e.Body.Contains(cell))) return false;

            Foods.Add(new Food
            {
                X = cell.X,
                Y = cell.Y,
                IsBonus = isBonus,
                PreviousY = cell.Y,
                VerticalDir = isBonus ? (rnd.Next(0, 2) == 0 ? -1 : 1) : 0
            });
            return true;
        }
        private void KillBot(SnakeEntity bot)
        {
            if (!Enemies.Contains(bot)) return;
            Enemies.Remove(bot);
            Score += GetBaseScore() * bot.ScoreMultiplier;
            if (OnScoreChanged != null) OnScoreChanged.Invoke();
            GenerateFoodAfterBotDeath(bot.Body);
        }

        private void EndGame()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            if (Score > HighScore)
            {
                HighScore = Score;
                TrySaveHighScore();
            }
            if (OnGameOver != null) { OnGameOver.Invoke(); }
        }

        private void TrySaveHighScore()
        {
            try
            {
                File.WriteAllText(_highScorePath, HighScore.ToString());
            }
            catch { }
        }

        public void SaveHighScoreIfNeeded()
        {
            if (Score > HighScore) HighScore = Score;
            TrySaveHighScore();
        }

        private List<Point> GetFreeCells()
        {
            if (Player.Body.Count == 0) return new List<Point>();
            List<Point> freeCells = new List<Point>();
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    if (
                        !(Player.Body.Any(s => s.X == x && s.Y == y)) &&
                        !(Math.Abs(x - Player.Body[0].X) <= 3 && Math.Abs(y - Player.Body[0].Y) <= 3) &&
                        !(Obstacles.Any(s => s.X == x && s.Y == y)) &&
                        !(Foods.Any(s => s.X == x && s.Y == y)) &&
                        !(Enemies.Any(e => e.Body.Any(s => s.X == x && s.Y == y)))
                    )
                    {
                        freeCells.Add(new Point(x, y));
                    }
                }
            }
            return freeCells;
        }
        private bool HasAnyFreeCells()
        {
            if (Player.Body.Count == 0) return false;
            List<Point> freeCells = new List<Point>();
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    if (
                        !(Player.Body.Any(s => s.X == x && s.Y == y)) &&
                        !(Obstacles.Any(s => s.X == x && s.Y == y)) &&
                        !(Foods.Any(s => s.X == x && s.Y == y)) &&
                        !(Enemies.Any(e => e.Body.Any(s => s.X == x && s.Y == y)))
                    )
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void SpawnFood()
        {
            List<Point> freeCells = GetFreeCells();
            if (freeCells.Count == 0)
            {
                if (!HasAnyFreeCells()) EndGame();
                return;
            }

            Point chosen = freeCells[rnd.Next(0, freeCells.Count)];

            bool isBonus = rnd.Next(0, 10) == 0;
            TryAddFood(chosen, isBonus);

        }

        private void GenerateObstacles()
        {
            List<Point> freeCells = GetFreeCells();

            int obstaclesCount = rnd.Next(3, 10);
            for (int i = 0; i < obstaclesCount; i++)
            {
                if (freeCells.Count != 0)
                {
                    int index = rnd.Next(0, freeCells.Count);
                    Point chosen = freeCells[index];
                    Obstacles.Add(chosen);
                    freeCells.RemoveAt(index);
                }
            }
        }

        private int GetBaseScore()
        {
            return 1000 + Math.Max(0, Player.Body.Count - 6) * 100;
        }

        private void GeneratePlayerSnake()
        {
            Player.Body.Add(new Point() { X = GridWidth / 2, Y = GridHeight / 2 });
            Player.PreviousBody = new List<Point>(Player.Body);
            Player.BodyColor = SnakeColor.Orange;
            Player.PendingGrowth += 4;
        }

        private void GenerateFoodAfterBotDeath(List<Point> body)
        {
            foreach (Point bodyPart in body)
            {
                if (rnd.Next(0, 4) != 0) continue;
                TryAddFood(bodyPart);
            }
        }

        private void SpawnEnemy()
        {
            List<Point> freeCells = GetFreeCells();
            if (freeCells.Count == 0) return;

            Point startCell = freeCells[rnd.Next(0, freeCells.Count)];

            List<SnakeColor> colors = Enum.GetValues(typeof(SnakeColor)).Cast<SnakeColor>().Where(s => s != SnakeColor.Orange).ToList();
            if (Score < 500000 || Enemies.Where(s => s.BodyColor == SnakeColor.Cyan).ToList().Count >= 1)
                colors.Remove(SnakeColor.Cyan);
            if (Score < 250000 || Enemies.Where(s => s.BodyColor == SnakeColor.Black).ToList().Count >= 1)
                colors.Remove(SnakeColor.Black);
            if (Score < 100000 || Enemies.Where(s => s.BodyColor == SnakeColor.Yellow).ToList().Count >= 2)
                colors.Remove(SnakeColor.Yellow);
            if (Score < 50000 || Enemies.Where(s => s.BodyColor == SnakeColor.Red).ToList().Count >= 2)
                colors.Remove(SnakeColor.Red);

            if (Enemies.Where(s => s.BodyColor == SnakeColor.Pink).ToList().Count >= 3)
                colors.Remove(SnakeColor.Pink);
            if (Enemies.Where(s => s.BodyColor == SnakeColor.Purple).ToList().Count >= 3)
                colors.Remove(SnakeColor.Purple);

            if (colors.Count == 0) return;


            SnakeColor color = colors[rnd.Next(0, colors.Count)];
            if (startCell.X < GridWidth / 2)
            {
                Enemies.Add(BotAI.CreateBot(startCell, color, Direction.Right));
            }
            else
            {
                Enemies.Add(BotAI.CreateBot(startCell, color, Direction.Left));
            }
        }

    }
}