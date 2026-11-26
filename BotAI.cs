namespace SnakeCore
{
    public static class BotAI
    {
        public static SnakeEntity CreateBot(Point botStartPosition, SnakeColor color, Direction dir)
        {
            SnakeEntity bot = new SnakeEntity();
            switch (color)
            {
                SnakeColor.Purple{
                    bot.BodyColor = color;
                    bot.Body.Add(botStartPosition);
                    bot.PendingGrowth += 3;
                    DirectionsQueue.Enqueue(dir);
                }
            }
            return bot;
        }

        public static void ChooseNextDirection(SnakeEntity bot, GameEngine engine)
        {
            Direction nextDir;
            Array directions = Enum.GetValues(typeof(Direction));
            nextDir = (Direction)directions.GetValues(new Random().Next(0,directions.Length));
            
            switch(bot.BodyColor)
            {
                SnakeColor.Purple{
                    bot.DirectionsQueue.Enqueue(dir);
                }
            }
        }

        private static Food ChooseNearestFood(Point head, List<Food> foods)
        {

        }

    }
}