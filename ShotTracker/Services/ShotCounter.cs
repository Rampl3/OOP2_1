namespace ShotTracker.Services
{
    /// <summary>
    /// Счётчик бросков: сколько попыток и сколько попаданий.
    /// Это структура — маленький набор из двух чисел, который копируется по значению.
    /// </summary>
    public struct ShotCounter
    {
        /// <summary>Количество бросков.</summary>
        public int Attempts { get; private set; }

        /// <summary>Количество попаданий.</summary>
        public int Made { get; private set; }

        /// <summary>Процент попаданий (0, если бросков не было).</summary>
        public double Percentage => Attempts == 0 ? 0 : 100.0 * Made / Attempts;

        /// <summary>
        /// Учитывает ещё один бросок.
        /// </summary>
        /// <param name="isMade">Попал ли игрок.</param>
        public void Register(bool isMade)
        {
            Attempts++;
            if (isMade)
            {
                Made++;
            }
        }

        /// <summary>
        /// Строка вида «7 из 12 (58,3%)».
        /// </summary>
        public override string ToString()
        {
            return $"{Made} из {Attempts} ({Percentage:F1}%)";
        }
    }
}
