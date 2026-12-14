namespace ShotTracker.Models
{
    /// <summary>
    /// Вид розыгрыша на тактической доске.
    /// </summary>
    public enum PlayCategory
    {
        /// <summary>Пик-н-ролл: заслон игроку с мячом и выход к кольцу.</summary>
        PickAndRoll,

        /// <summary>Моушн: передачи и перемещения без заранее заданной схемы.</summary>
        Motion,

        /// <summary>Изоляция: один игрок играет один на один.</summary>
        Isolation,

        /// <summary>Заготовленная комбинация (например, хорнс).</summary>
        SetPlay,

        /// <summary>Вбрасывание из-за лицевой или боковой линии.</summary>
        OutOfBounds
    }
}
