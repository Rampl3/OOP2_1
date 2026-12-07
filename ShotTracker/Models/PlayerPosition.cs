namespace ShotTracker.Models
{
    /// <summary>
    /// Игровая позиция баскетболиста.
    /// </summary>
    public enum PlayerPosition
    {
        /// <summary>Разыгрывающий защитник (PG).</summary>
        PointGuard,

        /// <summary>Атакующий защитник (SG).</summary>
        ShootingGuard,

        /// <summary>Лёгкий форвард (SF).</summary>
        SmallForward,

        /// <summary>Тяжёлый форвард (PF).</summary>
        PowerForward,

        /// <summary>Центровой (C).</summary>
        Center
    }
}
