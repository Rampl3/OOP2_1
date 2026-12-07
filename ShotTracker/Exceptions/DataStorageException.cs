using System;

namespace ShotTracker.Exceptions
{
    /// <summary>
    /// Собственное исключение: ошибка при чтении или записи файла с данными.
    /// «Оборачивает» исходную ошибку (IOException, JsonException и т.д.),
    /// чтобы окнам приложения не нужно было знать про все виды файловых ошибок.
    /// </summary>
    public class DataStorageException : Exception
    {
        /// <summary>
        /// Создаёт исключение.
        /// </summary>
        /// <param name="message">Текст ошибки для пользователя.</param>
        /// <param name="filePath">Путь к файлу, с которым возникла проблема.</param>
        /// <param name="innerException">Исходное исключение.</param>
        public DataStorageException(string message, string filePath, Exception innerException)
            : base(message, innerException)
        {
            FilePath = filePath;
        }

        /// <summary>Путь к файлу, с которым возникла ошибка.</summary>
        public string FilePath { get; }
    }
}
