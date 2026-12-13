using System;
using System.Collections.Generic;
using System.Linq;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Сравнение двух игроков. Ничего не хранит в файлах — всё считается на лету из бросков.
    /// Пример композиции: внутри две сводки PlayerShotSummary и список ZoneComparison по всем зонам.
    /// </summary>
    public class PlayerComparison
    {
        /// <summary>Сколько бросков в зоне нужно у каждого игрока, чтобы сравнивать эту зону.</summary>
        public const int MinAttempts = 5;

        /// <summary>
        /// Разница меньше этого числа процентных пунктов считается «примерно одинаково».
        /// </summary>
        public const double NoticeableDifference = 3;

        private readonly List<ZoneComparison> _zones;

        /// <summary>
        /// Создаёт сравнение двух игроков по их броскам.
        /// </summary>
        /// <param name="first">Первый игрок.</param>
        /// <param name="firstShots">Броски первого игрока.</param>
        /// <param name="second">Второй игрок.</param>
        /// <param name="secondShots">Броски второго игрока.</param>
        /// <exception cref="ArgumentNullException">Если не передан один из игроков.</exception>
        /// <exception cref="ArgumentException">Если оба раза передан один и тот же игрок.</exception>
        public PlayerComparison(Player first, IEnumerable<Shot> firstShots, Player second, IEnumerable<Shot> secondShots)
        {
            if (first == null)
            {
                throw new ArgumentNullException(nameof(first));
            }

            if (second == null)
            {
                throw new ArgumentNullException(nameof(second));
            }

            if (first.Id == second.Id)
            {
                throw new ArgumentException("Выберите двух разных игроков.");
            }

            First = first;
            Second = second;
            FirstSummary = PlayerShotSummary.FromShots(firstShots);
            SecondSummary = PlayerShotSummary.FromShots(secondShots);

            _zones = new List<ZoneComparison>();
            foreach (CourtZone zone in Enum.GetValues(typeof(CourtZone)))
            {
                _zones.Add(new ZoneComparison(
                    zone,
                    FirstSummary.ZoneStats[zone],
                    SecondSummary.ZoneStats[zone],
                    MinAttempts));
            }
        }

        /// <summary>Первый игрок.</summary>
        public Player First { get; }

        /// <summary>Второй игрок.</summary>
        public Player Second { get; }

        /// <summary>Сводка по броскам первого игрока.</summary>
        public PlayerShotSummary FirstSummary { get; }

        /// <summary>Сводка по броскам второго игрока.</summary>
        public PlayerShotSummary SecondSummary { get; }

        /// <summary>Сравнение по каждой из 15 зон (только для чтения).</summary>
        public IReadOnlyList<ZoneComparison> Zones => _zones;

        /// <summary>
        /// Считает, в скольких зонах первый игрок заметно сильнее второго.
        /// </summary>
        public int CountZonesWhereFirstIsBetter()
        {
            return _zones.Count(zone => zone.Difference >= NoticeableDifference);
        }

        /// <summary>
        /// Считает, в скольких зонах второй игрок заметно сильнее первого.
        /// </summary>
        public int CountZonesWhereSecondIsBetter()
        {
            return _zones.Count(zone => zone.Difference <= -NoticeableDifference);
        }

        /// <summary>
        /// Возвращает зоны с самой большой разницей (по модулю). Учитываются только сравнимые зоны.
        /// </summary>
        /// <param name="count">Сколько зон вернуть.</param>
        public List<ZoneComparison> GetBiggestDifferences(int count)
        {
            return _zones
                .Where(zone => zone.IsComparable)
                .OrderByDescending(zone => Math.Abs(zone.Difference.Value))
                .Take(count)
                .ToList();
        }
    }
}
