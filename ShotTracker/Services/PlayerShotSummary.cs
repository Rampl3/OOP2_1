using System.Collections.Generic;
using System.Linq;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Сводка по броскам одного игрока: сколько бросил, сколько попал, проценты, очки и статистика по зонам.
    /// Класс неизменяемый: все свойства только для чтения, а объект создаётся
    /// одним статическим методом FromShots.
    /// </summary>
    public class PlayerShotSummary
    {
        /// <summary>
        /// Закрытый конструктор: снаружи объект создаётся только через FromShots.
        /// </summary>
        private PlayerShotSummary(
            int attempts,
            int made,
            double percentage,
            double effectiveFieldGoalPercentage,
            int points,
            double pointsPerShot,
            IReadOnlyDictionary<CourtZone, ShotCounter> zoneStats)
        {
            Attempts = attempts;
            Made = made;
            Percentage = percentage;
            EffectiveFieldGoalPercentage = effectiveFieldGoalPercentage;
            Points = points;
            PointsPerShot = pointsPerShot;
            ZoneStats = zoneStats;
        }

        /// <summary>Количество бросков (вместе со штрафными).</summary>
        public int Attempts { get; }

        /// <summary>Количество попаданий.</summary>
        public int Made { get; }

        /// <summary>Процент попаданий по всем броскам.</summary>
        public double Percentage { get; }

        /// <summary>Эффективный процент бросков с игры (eFG%).</summary>
        public double EffectiveFieldGoalPercentage { get; }

        /// <summary>Сумма набранных очков.</summary>
        public int Points { get; }

        /// <summary>Сколько очков в среднем приносит один бросок.</summary>
        public double PointsPerShot { get; }

        /// <summary>Попытки и попадания по каждой из 15 зон.</summary>
        public IReadOnlyDictionary<CourtZone, ShotCounter> ZoneStats { get; }

        /// <summary>
        /// Считает сводку по набору бросков. Внутри использует готовые методы ShotStatistics.
        /// </summary>
        /// <param name="shots">Броски игрока.</param>
        /// <returns>Готовая сводка.</returns>
        public static PlayerShotSummary FromShots(IEnumerable<Shot> shots)
        {
            List<Shot> list = shots?.ToList() ?? new List<Shot>();

            return new PlayerShotSummary(
                list.Count,
                list.Count(shot => shot.IsMade),
                ShotStatistics.Percentage(list),
                ShotStatistics.EffectiveFieldGoalPercentage(list),
                list.Sum(shot => shot.GetScoredPoints()),
                ShotStatistics.PointsPerShot(list),
                ShotStatistics.GetZoneStats(list));
        }
    }
}
