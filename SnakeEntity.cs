namespace SnakeCore
{
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;
    public enum SnakeColor {Red, Yellow,Cyan, Black, Orange, Pink, Purple}

    public class SnakeEntity
    {
        public List<Point> Body {get;set;}
        public List<Point> PreviousBody {get;set;}
        public Direction CurrentDirection {get;set;}
        public Queue<Direction> DirectionsQueue {get;set;}
        public float MoveProgress {get;set;}
        public bool IsAlive {get;set;}
        public bool IsBoosting {get;set;}
        public float StepDuration {get;set;}
        public int PendingGrowth {get;set;}
        public SnakeColor BodyColor {get; set;}
        public int ScoreMultiplier {get;set;}

        public SnakeEntity()
        {
            Body = new List<Point>();
            PreviousBody = new List<Point>();
            DirectionsQueue = new Queue<Direction>();
            MoveProgress = 0f;
            IsAlive = true;
            IsBoosting = false;
            StepDuration = 120f;
            BodyColor = SnakeColor.Purple;
            ScoreMultiplier = 1;
        }

        public bool UpdateProgress(float deltaTime)
        {
            float boost = IsBoosting ? 2f : 1f;
            float progress = deltaTime * boost / StepDuration;
            MoveProgress += progress;
            if (MoveProgress >= 1.0f)
            {
                MoveProgress -= 1.0f;
                return true;
            }
            return false;
        }

        public void ChangeDirection(Direction newDirection)
        {
            Direction lastDirection = GetLastDirection();
            if (CheckDirectionPossible(newDirection))
            {
                if (DirectionsQueue.Count <=2)
                {
                    if (lastDirection == newDirection) return;
                    DirectionsQueue.Enqueue(newDirection);
                }
            }
        }

        private Direction GetLastDirection()
        {
            Direction lastDirection;
            if (DirectionsQueue.Count > 0) {lastDirection = DirectionsQueue.Last();} else {lastDirection = CurrentDirection;}
            return lastDirection;
        }

        public bool CheckDirectionPossible(Direction newDirection)
        {
            Direction lastDirection = GetLastDirection();
            if(newDirection == Direction.Up && lastDirection == Direction.Down) return false;
            if(newDirection == Direction.Down && lastDirection == Direction.Up) return false;
            if(newDirection == Direction.Left && lastDirection == Direction.Right) return false;
            if(newDirection == Direction.Right && lastDirection == Direction.Left) return false;
            return true;
        }

        public void MoveStep(bool wrapWalls, int gridWidth, int gridHeight)
        {
            if (IsAlive)
            {
                PreviousBody = new List<Point>(Body);

                if (DirectionsQueue.Count > 0)
                    CurrentDirection = DirectionsQueue.Dequeue();
                
                Point head = Body[0];
                if (CurrentDirection == Direction.Up)
                    head.Y--;
                if (CurrentDirection == Direction.Down)
                    head.Y++;
                if (CurrentDirection == Direction.Left)
                    head.X--;
                if (CurrentDirection == Direction.Right)
                    head.X++;

                if (!wrapWalls)
                {
                    if (head.X < 0 || head.X >= gridWidth || head.Y < 0 || head.Y >= gridHeight)
                    {
                        IsAlive = false;
                        return;
                    }
                }
                else
                {
                    if (head.X < 0) head.X = gridWidth - 1;
                    else if (head.X >= gridWidth) head.X = 0;
                    else if (head.Y < 0 ) head.Y = gridHeight -1;
                    else if (head.Y >= gridHeight) head.Y = 0;
                }

                if (Body.Any(s=>s == head))
                {
                    IsAlive = false;
                    return;
                }

                Body.Insert(0, head);
            }
        }

        public void RemoveTail()
        {
            if (Body.Count > 0)
                Body.RemoveAt(Body.Count - 1);
        }

    }    
}   