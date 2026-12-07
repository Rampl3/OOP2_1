using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using ShotTracker.Exceptions;
using ShotTracker.Models;

namespace ShotTracker.Data
{
    /// <summary>
    /// Обобщённое хранилище, которое держит объекты в памяти
    /// и сохраняет их в JSON-файл после каждого изменения.
    /// Один и тот же класс используется и для игроков (JsonRepository&lt;Player&gt;),
    /// и для тренировок (JsonRepository&lt;TrainingSession&gt;) — в этом смысл обобщений.
    /// </summary>
    /// <typeparam name="T">Тип сущности.</typeparam>
    public class JsonRepository<T> : IRepository<T> where T : EntityBase
    {
        /// <summary>
        /// Настройки JSON: красивые отступы и нормальная запись русских букв.
        /// static — одни настройки на все объекты класса.
        /// </summary>
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        private readonly string _filePath;
        private readonly List<T> _items;

        /// <summary>
        /// Создаёт хранилище и сразу загружает данные из файла.
        /// </summary>
        /// <param name="filePath">Путь к JSON-файлу.</param>
        /// <exception cref="DataStorageException">Если файл не удалось прочитать.</exception>
        public JsonRepository(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("Не указан путь к файлу данных.", nameof(filePath));
            }

            _filePath = filePath;
            _items = Load();
        }

        /// <summary>Путь к файлу, в котором хранятся данные.</summary>
        public string FilePath => _filePath;

        /// <inheritdoc />
        public IReadOnlyList<T> GetAll()
        {
            return _items.AsReadOnly();
        }

        /// <inheritdoc />
        public T GetById(Guid id)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }

        /// <inheritdoc />
        public void Add(T item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            item.Validate();

            if (GetById(item.Id) != null)
            {
                throw new InvalidOperationException("Объект с таким идентификатором уже существует.");
            }

            _items.Add(item);
            Save();
        }

        /// <inheritdoc />
        public void Update(T item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            item.Validate();

            int index = _items.FindIndex(existing => existing.Id == item.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException("Объект для изменения не найден.");
            }

            _items[index] = item;
            Save();
        }

        /// <inheritdoc />
        public bool Delete(Guid id)
        {
            int removedCount = _items.RemoveAll(item => item.Id == id);
            if (removedCount > 0)
            {
                Save();
            }

            return removedCount > 0;
        }

        /// <summary>
        /// Записывает все объекты в JSON-файл.
        /// </summary>
        /// <exception cref="DataStorageException">Если файл не удалось записать.</exception>
        private void Save()
        {
            try
            {
                string folder = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                string json = JsonSerializer.Serialize(_items, Options);
                File.WriteAllText(_filePath, json);
            }
            catch (IOException ex)
            {
                throw new DataStorageException($"Не удалось сохранить данные в файл {_filePath}.", _filePath, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new DataStorageException($"Нет доступа к файлу {_filePath}.", _filePath, ex);
            }
        }

        /// <summary>
        /// Читает объекты из JSON-файла. Если файла ещё нет — возвращает пустой список.
        /// </summary>
        /// <exception cref="DataStorageException">Если файл повреждён или недоступен.</exception>
        private List<T> Load()
        {
            if (!File.Exists(_filePath))
            {
                return new List<T>();
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<T>();
                }

                return JsonSerializer.Deserialize<List<T>>(json, Options) ?? new List<T>();
            }
            catch (JsonException ex)
            {
                throw new DataStorageException($"Файл данных повреждён: {_filePath}.", _filePath, ex);
            }
            catch (IOException ex)
            {
                throw new DataStorageException($"Не удалось прочитать файл {_filePath}.", _filePath, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new DataStorageException($"Нет доступа к файлу {_filePath}.", _filePath, ex);
            }
        }
    }
}
