using System;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Сравнение двух игроков в одной зоне площадки.
    /// Это структура (как CourtPoint): маленькая, неизменяемая (readonly),
    /// хранит зону, два счётчика бросков и результат сравнения.
    /// </summary>
    public readonly struct ZoneComparison
    {
        /// <summary>
        /// Создаёт сравнение по зоне.
        /// </summary>
        /// <param name="zone">Зона площадки.</param>
        /// <param name="first">Броски первого игрока в этой зоне.</param>
        /// <param name="second">Броски второго игрока в этой зоне.</param>
        /// <param name="minAttempts">Сколько бросков нужно у каждого, чтобы сравнение имело смысл.</param>
        public ZoneComparison(CourtZone zone, ShotCounter first, ShotCounter second, int minAttempts)
        {
            Zone = zone;
            First = first;
            Second = second;
            IsComparable = first.Attempts >= minAttempts && second.Attempts >= minAttempts;
        }

        /// <summary>Зона площадки.</summary>
        public CourtZone Zone { get; }

        /// <summary>Броски первого игрока в зоне.</summary>
        public ShotCounter First { get; }

        /// <summary>Броски второго игрока в зоне.</summary>
        public ShotCounter Second { get; }

        /// <summary>
        /// Можно ли сравнивать: у обоих игроков в зоне достаточно бросков.
        /// </summary>
        public bool IsComparable { get; }

        /// <summary>
        /// Разница процентов: процент первого минус процент второго (в процентных пунктах).
        /// Тип double? (nullable): если сравнивать нельзя, значение null — «разницы нет».
        /// </summary>
        public double? Difference => IsComparable ? First.Percentage - Second.Percentage : (double?)null;

        /// <summary>
        /// Разница в виде текста: «+17», «−8», «0» или «—», если сравнивать нельзя.
        /// </summary>
        public string DifferenceText
        {
            get
            {
                if (Difference == null)
                {
                    return "—";
                }

                double rounded = Math.Round(Difference.Value);
                if (rounded > 0)
                {
                    return $"+{rounded:F0}";
                }

                return rounded < 0 ? $"−{-rounded:F0}" : "0";
            }
        }
    }
}
