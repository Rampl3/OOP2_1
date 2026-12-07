using System;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Заполняет приложение демонстрационными данными
    /// (игроки и тренировки со случайными бросками), чтобы сразу
    /// можно было посмотреть, как работают площадка и статистика.
    /// </summary>
    public static class DemoDataGenerator
    {
        /// <summary>
        /// Добавляет двух демо-игроков с несколькими тренировками.
        /// </summary>
        /// <param name="data">Сервис данных.</param>
        public static void Fill(DataService data)
        {
            var random = new Random();

            var shooter = new Player("Космынин Арсений", 13, PlayerPosition.ShootingGuard, 191, 70);
            var bigMan = new Player("Павел Колмогоров", 23, PlayerPosition.PowerForward, 195, 90);
            data.Players.Add(shooter);
            data.Players.Add(bigMan);

            AddSessions(data, shooter, random, threeShare: 0.45);
            AddSessions(data, bigMan, random, threeShare: 0.1);
        }

        /// <summary>
        /// Добавляет игроку 5 тренировок за последние две недели.
        /// </summary>
        /// <param name="threeShare">Доля трёхочковых среди бросков с игры.</param>
        private static void AddSessions(DataService data, Player player, Random random, double threeShare)
        {
            for (int i = 0; i < 5; i++)
            {
                var session = new TrainingSession
                {
                    PlayerId = player.Id,
                    Date = DateTime.Today.AddDays(-3 * (4 - i)),
                    Location = "Спортзал университета",
                    Notes = "Демо-тренировка"
                };

                // С каждой тренировкой игрок бросает чуть лучше — видно прогресс.
                double progressBonus = 0.02 * i;

                for (int j = 0; j < 40; j++)
                {
                    CourtPoint point = RandomPoint(random, threeShare);
                    double chance = 0.72 - 0.055 * point.DistanceToBasket() + progressBonus;
                    session.AddShot(ShotFactory.CreateFieldGoal(point, random.NextDouble() < chance));
                }

                for (int j = 0; j < 10; j++)
                {
                    session.AddShot(ShotFactory.CreateFreeThrow(random.NextDouble() < 0.7 + progressBonus));
                }

                data.Sessions.Add(session);
            }
        }

        /// <summary>
        /// Случайная точка на площадке: ближе к кольцу или за трёхочковой линией.
        /// </summary>
        private static CourtPoint RandomPoint(Random random, double threeShare)
        {
            double roll = random.NextDouble();
            double distance;
            if (roll < 0.05)
            {
                distance = 8.7 + random.NextDouble() * 1.5;   // дальний бросок
            }
            else if (roll < threeShare)
            {
                distance = 6.95 + random.NextDouble() * 1.3;  // трёхочковый
            }
            else
            {
                distance = 0.5 + random.NextDouble() * 5.8;   // двухочковый
            }

            // Угол от -85° до +85° относительно направления от кольца к центру поля.
            double angle = (random.NextDouble() * 170 - 85) * Math.PI / 180;

            double x = CourtGeometry.BasketX + distance * Math.Sin(angle);
            double y = CourtGeometry.BasketY + distance * Math.Cos(angle);

            // Не выходим за пределы площадки.
            x = Math.Max(0.2, Math.Min(CourtGeometry.Width - 0.2, x));
            y = Math.Max(0.2, Math.Min(CourtGeometry.Length - 0.2, y));

            return new CourtPoint(x, y);
        }
    }
}
