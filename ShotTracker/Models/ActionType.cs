namespace ShotTracker.Models
{
    /// <summary>
    /// Вид действия на тактической доске (инструмент, которым рисуют стрелку).
    /// </summary>
    public enum ActionType
    {
        /// <summary>Движение без мяча.</summary>
        Move,

        /// <summary>Передача.</summary>
        Pass,

        /// <summary>Заслон.</summary>
        Screen,

        /// <summary>Ведение мяча.</summary>
        Dribble
    }
}
