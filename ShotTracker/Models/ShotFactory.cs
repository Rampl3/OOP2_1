using ShotTracker.Exceptions;

namespace ShotTracker.Models
{
    /// <summary>
    /// «Фабрика» бросков: по точке на площадке сама решает,
    /// объект какого класса создать — двухочковый или трёхочковый.
    /// Благодаря этому окно с площадкой не знает правил подсчёта очков.
    /// </summary>
    public static class ShotFactory
    {
        /// <summary>
        /// Создаёт бросок с игры по точке на площадке.
        /// </summary>
        /// <param name="point">Точка, куда кликнул пользователь.</param>
        /// <param name="isMade">Попал ли игрок.</param>
        /// <returns>Объект TwoPointShot или ThreePointShot (возвращается как базовый тип Shot).</returns>
        /// <exception cref="InvalidShotException">Если точка за пределами площадки.</exception>
        public static Shot CreateFieldGoal(CourtPoint point, bool isMade)
        {
            if (!CourtGeometry.IsInsideCourt(point))
            {
                throw new InvalidShotException("Бросок отмечен за пределами площадки.", point);
            }

            if (CourtGeometry.IsBeyondThreePointLine(point))
            {
                return new ThreePointShot(point, isMade);
            }

            return new TwoPointShot(point, isMade);
        }

        /// <summary>
        /// Создаёт штрафной бросок.
        /// </summary>
        /// <param name="isMade">Попал ли игрок.</param>
        public static Shot CreateFreeThrow(bool isMade)
        {
            return new FreeThrow(isMade);
        }
    }
}
