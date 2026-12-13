using System;
using System.Collections.Generic;
using System.Linq;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Расчёт статистики по броскам. Статический класс:
    /// хранить ему нечего, он только считает.
    /// </summary>
    public static class ShotStatistics
    {
        /// <summary>
        /// Процент попаданий для любого набора бросков.
        /// Обобщённый метод: T может быть Shot или любым его наследником,
        /// поэтому метод подходит и для всех бросков, и, например,
        /// только для трёхочковых (IEnumerable&lt;ThreePointShot&gt;).
        /// </summary>
        /// <typeparam name="T">Тип броска.</typeparam>
        /// <param name="shots">Броски.</param>
        /// <returns>Процент от 0 до 100.</returns>
        public static double Percentage<T>(IEnumerable<T> shots) where T : Shot
        {
            int attempts = 0;
            int made = 0;

            foreach (T shot in shots)
            {
                attempts++;
                if (shot.IsMade)
                {
                    made++;
                }
            }

            return attempts == 0 ? 0 : 100.0 * made / attempts;
        }

        /// <summary>
        /// Эффективный процент с игры (eFG%) — баскетбольная метрика,
        /// которая учитывает, что трёхочковый стоит больше двухочкового:
        /// eFG% = (попадания с игры + 0,5 × попадания трёхочковых) / броски с игры.
        /// Штрафные не учитываются.
        /// </summary>
        public static double EffectiveFieldGoalPercentage(IEnumerable<Shot> shots)
        {
            List<Shot> fieldGoals = shots.Where(shot => !(shot is FreeThrow)).ToList();
            if (fieldGoals.Count == 0)
            {
                return 0;
            }

            int made = fieldGoals.Count(shot => shot.IsMade);
            int madeThrees = fieldGoals.OfType<ThreePointShot>().Count(shot => shot.IsMade);

            return 100.0 * (made + 0.5 * madeThrees) / fieldGoals.Count;
        }

        /// <summary>
        /// Очки за бросок: сколько очков в среднем приносит одна попытка.
        /// Например, 1,1 очка за бросок — хорошо, 0,8 — слабо.
        /// </summary>
        /// <param name="shots">Набор бросков.</param>
        /// <returns>Сумма набранных очков, делённая на число бросков (0, если бросков нет).</returns>
        public static double PointsPerShot(IEnumerable<Shot> shots)
        {
            List<Shot> list = shots.ToList();
            if (list.Count == 0)
            {
                return 0;
            }

            return (double)list.Sum(shot => shot.GetScoredPoints()) / list.Count;
        }

        /// <summary>
        /// Статистика по каждой зоне площадки.
        /// </summary>
        /// <returns>Словарь: зона → счётчик бросков. В словаре есть все зоны, даже пустые.</returns>
        public static Dictionary<CourtZone, ShotCounter> GetZoneStats(IEnumerable<Shot> shots)
        {
            var result = new Dictionary<CourtZone, ShotCounter>();
            foreach (CourtZone zone in Enum.GetValues(typeof(CourtZone)))
            {
                result[zone] = new ShotCounter();
            }

            foreach (Shot shot in shots)
            {
                ShotCounter counter = result[shot.Zone];
                counter.Register(shot.IsMade);
                result[shot.Zone] = counter;
            }

            return result;
        }

        /// <summary>
        /// Находит зону с лучшим процентом попаданий.
        /// Учитываются только зоны, где было не меньше minAttempts бросков.
        /// </summary>
        /// <returns>Зона или null, если подходящих зон нет.</returns>
        public static CourtZone? GetBestZone(Dictionary<CourtZone, ShotCounter> zoneStats, int minAttempts)
        {
            var candidates = zoneStats.Where(pair => pair.Value.Attempts >= minAttempts).ToList();
            if (candidates.Count == 0)
            {
                return null;
            }

            return candidates.OrderByDescending(pair => pair.Value.Percentage).First().Key;
        }

        /// <summary>
        /// Находит зону с худшим процентом попаданий.
        /// </summary>
        /// <returns>Зона или null, если подходящих зон нет.</returns>
        public static CourtZone? GetWorstZone(Dictionary<CourtZone, ShotCounter> zoneStats, int minAttempts)
        {
            var candidates = zoneStats.Where(pair => pair.Value.Attempts >= minAttempts).ToList();
            if (candidates.Count == 0)
            {
                return null;
            }

            return candidates.OrderBy(pair => pair.Value.Percentage).First().Key;
        }
    }
}
