using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Фишка игрока на тактической доске: номер, команда и место на площадке.
    /// Структура: маленькая и неизменяемая. Чтобы «передвинуть» фишку,
    /// создаётся новая фишка с другой точкой (метод MoveTo).
    /// </summary>
    public readonly struct PlayerToken
    {
        /// <summary>
        /// Создаёт фишку.
        /// </summary>
        /// <param name="number">Номер игрока (1–5).</param>
        /// <param name="side">Нападение или защита.</param>
        /// <param name="position">Точка на площадке.</param>
        [JsonConstructor]
        public PlayerToken(int number, TeamSide side, CourtPoint position)
        {
            Number = number;
            Side = side;
            Position = position;
        }

        /// <summary>Номер игрока (1–5). У защитника — номер нападающего, которого он опекает.</summary>
        public int Number { get; }

        /// <summary>Нападение или защита.</summary>
        public TeamSide Side { get; }

        /// <summary>Точка на площадке.</summary>
        public CourtPoint Position { get; }

        /// <summary>
        /// Возвращает такую же фишку, но в другой точке.
        /// </summary>
        /// <param name="position">Новая точка.</param>
        public PlayerToken MoveTo(CourtPoint position)
        {
            return new PlayerToken(Number, Side, position);
        }
    }
}
