using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShotTracker.Data;
using ShotTracker.Models;

namespace ShotTracker.Services
{
    /// <summary>
    /// Точка доступа ко всем данным приложения.
    /// Содержит три хранилища (игроки, тренировки и розыгрыши тактической доски) и операции,
    /// которые затрагивают несколько хранилищ сразу (например, удаление игрока вместе с тренировками).
    /// Окна работают с хранилищами через интерфейс IRepository, а не через конкретный класс.
    /// </summary>
    public class DataService
    {
        /// <summary>
        /// Создаёт сервис данных и загружает файлы из указанной папки.
        /// </summary>
        /// <param name="dataFolder">Папка, где лежат players.json, sessions.json и plays.json.</param>
        public DataService(string dataFolder)
        {
            DataFolder = dataFolder;
            Players = new JsonRepository<Player>(Path.Combine(dataFolder, "players.json"));
            Sessions = new JsonRepository<TrainingSession>(Path.Combine(dataFolder, "sessions.json"));
            Plays = new JsonRepository<Play>(Path.Combine(dataFolder, "plays.json"));
        }

        /// <summary>Папка с файлами данных.</summary>
        public string DataFolder { get; }

        /// <summary>Хранилище игроков.</summary>
        public IRepository<Player> Players { get; }

        /// <summary>Хранилище тренировок.</summary>
        public IRepository<TrainingSession> Sessions { get; }

        /// <summary>
        /// Хранилище розыгрышей тактической доски. Тот же обобщённый JsonRepository&lt;T&gt;,
        /// новый класс хранилища не понадобился.
        /// </summary>
        public IRepository<Play> Plays { get; }

        /// <summary>
        /// Возвращает тренировки игрока, от новых к старым.
        /// </summary>
        public List<TrainingSession> GetSessionsOf(Player player)
        {
            return Sessions.GetAll()
                .Where(session => session.PlayerId == player.Id)
                .OrderByDescending(session => session.Date)
                .ToList();
        }

        /// <summary>
        /// Возвращает все броски игрока из его тренировок.
        /// </summary>
        /// <param name="player">Игрок.</param>
        /// <param name="since">С какой даты брать тренировки; null — за всё время.</param>
        public List<Shot> GetShotsOf(Player player, DateTime? since)
        {
            return GetSessionsOf(player)
                .Where(session => since == null || session.Date >= since.Value)
                .SelectMany(session => session.Shots)
                .ToList();
        }

        /// <summary>
        /// Удаляет игрока вместе со всеми его тренировками.
        /// </summary>
        /// <returns>Сколько тренировок было удалено.</returns>
        public int DeletePlayer(Player player)
        {
            List<TrainingSession> sessions = GetSessionsOf(player);
            foreach (TrainingSession session in sessions)
            {
                Sessions.Delete(session.Id);
            }

            Players.Delete(player.Id);
            return sessions.Count;
        }
    }
}
