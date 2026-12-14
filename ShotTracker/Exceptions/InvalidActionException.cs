using System;
using ShotTracker.Models;

namespace ShotTracker.Exceptions
{
    /// <summary>
    /// Собственное исключение: действие на тактической доске нарисовать нельзя
    /// (стрелка за площадкой, слишком короткая, передача от игрока без мяча и т.д.).
    /// </summary>
    public class InvalidActionException : Exception
    {
        /// <summary>
        /// Создаёт исключение.
        /// </summary>
        /// <param name="message">Текст ошибки для пользователя.</param>
        /// <param name="actionType">Какое действие пытались создать.</param>
        public InvalidActionException(string message, ActionType actionType)
            : base(message)
        {
            ActionType = actionType;
        }

        /// <summary>Какое действие пытались создать.</summary>
        public ActionType ActionType { get; }
    }
}
