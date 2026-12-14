namespace ShotTracker.Models
{
    /// <summary>
    /// Как выглядит стрелка действия: какой линией рисуется и чем заканчивается.
    /// Структура (как CourtPoint): маленькая и неизменяемая (readonly).
    /// Модель только говорит, КАКАЯ нужна стрелка, а рисует её CourtDrawer.
    /// </summary>
    public readonly struct ArrowStyle
    {
        /// <summary>
        /// Создаёт стиль стрелки.
        /// </summary>
        /// <param name="line">Вид линии.</param>
        /// <param name="end">Вид конца стрелки.</param>
        public ArrowStyle(LineKind line, EndKind end)
        {
            Line = line;
            End = end;
        }

        /// <summary>Вид линии.</summary>
        public LineKind Line { get; }

        /// <summary>Вид конца стрелки.</summary>
        public EndKind End { get; }
    }
}
