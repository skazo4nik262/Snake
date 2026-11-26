namespace SnakeCore
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;
    using System.IO;

    public class Food
    {
        public int X {get; set;}
        public int Y {get; set;}
        public bool IsBonus {get; set;}
        public int VerticalDir {get;set;}
        public int PreviousY {get;set;}
        public float MoveProgress {get;set;}
        public float StepDuration {get; set;}
        public Food()
        {
            StepDuration = 120f;
            MoveProgress = 0f;
            VerticalDir = 0;
        }
    }

    public enum Direction {Up, Down, Left, Right}

    public class GameEngine
    {
        public int GridWidth {get; private set;}
        public int GridHeight {get; private set;}

        public SnakeEntity Player {get; private set;}

        public List<Point> Obstacles {get; private set;}

        public List<Food> Foods {get; private set;}

        public List<SnakeEntity> Enemies {get; private set;}

        public int Score {get; private set;}
        public int HighScore {get; private set;}
        public bool IsGameOver {get; private set;}
        public bool WrapWalls {get; set;}

        public event Action OnScoreChanged;
        public event Action OnGameOver;
        public event Action OnGameModeChanged;


        private Random rnd = new Random();
        private int tickCount = 0;
        private string _highScorePath;
        private float foodSpawnTimer;
        private float enemySpawnTimer;

        public GameEngine(int width, int height, string highScorePath)
        {
            foodSpawnTimer = 5000f;
            enemySpawnTimer = 10000f;
            _highScorePath = highScorePath;
            WrapWalls = false;
            Player = new SnakeEntity();
            Foods = new List<Food>();
            Obstacles = new List<Point>();
            Enemies = new List<SnakeEntity>();
            GridHeight = height;
            GridWidth = width;
            if (File.Exists(highScorePath))
            {
                int savedScore;
                if (int.TryParse(File.ReadAllText(highScorePath), out savedScore)) HighScore = savedScore;
            }
            Reset();
        }

        public void Reset()
        {
            IsGameOver = false;
            Score = 0;
            tickCount = 0;

            Player = new SnakeEntity();
            GeneratePlayerSnake();

            Obstacles.Clear();
            GenerateObstacles();

            Foods.Clear();
            SpawnFood();

            Enemies.Clear();

            foodSpawnTimer = 5000f;
            enemySpawnTimer = 10000f;

            if (OnScoreChanged != null) {OnScoreChanged.Invoke();}
        }



        public void Update(float deltaTime)
        {
            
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
                if (Foods.Count < 10)
                {
                    foodSpawnTimer = 5000f;
                    SpawnFood();
                }
            }

            foreach (Food food in Foods.Where(s=>s.IsBonus).ToList())
            {
                food.MoveProgress += deltaTime / food.StepDuration / 2;
                if (food.MoveProgress >= 1.0f)
                {
                    food.MoveProgress -= 1.0f;
                    food.PreviousY = food.Y;
                    int nextY = food.Y + food.VerticalDir;
                    if(nextY < 0 || nextY >= GridHeight)
                    {
                        food.VerticalDir *= -1;
                        nextY = food.Y + food.VerticalDir;
                    }
                    food.Y = nextY;
                    if (food.X == Player.Body[0].X && food.Y == Player.Body[0].Y)
                    {
                        Score += 50;
                        Player.PendingGrowth += 2;
                        Foods.Remove(food);
                        if (OnScoreChanged != null) {OnScoreChanged.Invoke();}
                    }
                }
            }
            
            if (Player.UpdateProgress(deltaTime) == false) return;
            else
            {
                tickCount++;
                Player.MoveStep(WrapWalls, GridWidth, GridHeight);

                if (!Player.IsAlive) {EndGame(); return;}

                Point head = Player.Body[0];

                if (Obstacles.Any(s=>s == head)) {EndGame(); return;}

                Food eatenFood = Foods.FirstOrDefault(s=>s.X == head.X && s.Y == head.Y);
                if (eatenFood != null)
                {
                    Foods.Remove(eatenFood);
                    if (eatenFood.IsBonus == false) {Score += 10;}
                    else { Score += 50; Player.PendingGrowth += 2;}
                    
                    if (OnScoreChanged != null) {OnScoreChanged.Invoke();}
                }
                else
                {
                    if (Player.PendingGrowth > 0) Player.PendingGrowth--;
                    else Player.RemoveTail();
                }
            }
        }

        public string GetStatusTitle()
        {
            string mode = WrapWalls ? "Порталы" : "Стены";
            return string.Format("Snake [{0}] | Счёт: {1} | Рекорд: {2}", mode, Score, HighScore);
        }

        public void ChangeGameMode()
        {
            WrapWalls = !WrapWalls;
            if (OnGameModeChanged != null) {OnGameModeChanged.Invoke();}
        }

        private void EndGame()
        {
            IsGameOver = true;
            if (Score > HighScore)
            {
                HighScore = Score;
                File.WriteAllText(_highScorePath, HighScore.ToString());
            }
            if (OnGameOver != null) {OnGameOver.Invoke();}
        }

        private void SpawnFood()
        {
            List<Point> freeCells = new List<Point>();
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    if (!(Player.Body.Any(s => s.X == x && s.Y == y) || Obstacles.Any(s => s.X == x && s.Y == y)) && !(Foods.Any(s=>s.X == x && s.Y == y)))
                    {
                        freeCells.Add(new Point(x, y));
                    }
                }
            }
            if (freeCells.Count == 0)
            {
                EndGame();
                return;
            }

            Point chosen = freeCells[rnd.Next(0, freeCells.Count)];

            bool isBonus = rnd.Next(0,10) == 0;
            tickCount = 0;
            Foods.Add(new Food{X = chosen.X, Y = chosen.Y, IsBonus = isBonus, VerticalDir = rnd.Next(0,2) == 0 ? -1 : 1, PreviousY = chosen.Y});
            
        }

        private void GenerateObstacles()
        {
            List<Point> freeCells = new List<Point>();
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    if(!(Player.Body.Any(s=>s.X==x && s.Y==y)) && !(Math.Abs(x-Player.Body[0].X) <= 3 && Math.Abs(y-Player.Body[0].Y) <= 3))
                        freeCells.Add(new Point(x, y));
                }
            }
            
            int obstaclesCount = rnd.Next(3, 10);
            for (int i = 0; i < obstaclesCount; i++)
            {
                if (freeCells. Count != 0)
                {
                    int index = rnd.Next(0, freeCells.Count);
                    Point chosen = freeCells[index];
                    Obstacles.Add(chosen);
                    freeCells.RemoveAt(index);
                }
            }
        }

        private void GeneratePlayerSnake()
        {
            Player.Body.Add(new Point(){X = GridWidth / 2, Y = GridHeight / 2});
            // Player.Body.Add(new Point(){X = (GridWidth / 2) - 1, Y = GridHeight / 2});
            // Player.Body.Add(new Point(){X = (GridWidth / 2) - 2, Y = GridHeight / 2});
            Player.PreviousBody = new List<Point>(Player.Body);
            Player.BodyColor = SnakeColor.Orange;
            Player.PendingGrowth += 2;
        }

        private void SpawnEnemy()
        {
            return;
        }
    }
}