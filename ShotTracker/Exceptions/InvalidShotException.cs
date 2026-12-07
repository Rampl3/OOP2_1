using System;
using ShotTracker.Models;

namespace ShotTracker.Exceptions
{
    /// <summary>
    /// Собственное исключение: бросок нельзя создать
    /// (например, пользователь кликнул за пределами площадки).
    /// Наследуется от стандартного класса Exception.
    /// </summary>
    public class InvalidShotException : Exception
    {
        /// <summary>
        /// Создаёт исключение с сообщением и точкой, в которой произошла ошибка.
        /// </summary>
        /// <param name="message">Текст ошибки для пользователя.</param>
        /// <param name="point">Точка, где был отмечен бросок.</param>
        public InvalidShotException(string message, CourtPoint point)
            : base(message)
        {
            Point = point;
        }

        /// <summary>Точка, в которой попытались отметить бросок.</summary>
        public CourtPoint Point { get; }
    }
}
