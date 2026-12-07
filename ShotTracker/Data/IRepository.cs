using System;
using System.Collections.Generic;
using ShotTracker.Models;

namespace ShotTracker.Data
{
    /// <summary>
    /// Обобщённый (generic) интерфейс хранилища данных.
    /// T — тип хранимых объектов. Ограничение where T : EntityBase
    /// гарантирует, что у любого T есть Id и метод Validate.
    /// Интерфейс описывает ЧТО умеет хранилище (CRUD), но не КАК оно это делает.
    /// </summary>
    /// <typeparam name="T">Тип сущности.</typeparam>
    public interface IRepository<T> where T : EntityBase
    {
        /// <summary>Возвращает все объекты (Read).</summary>
        IReadOnlyList<T> GetAll();

        /// <summary>Ищет объект по идентификатору. Возвращает null, если не найден.</summary>
        T GetById(Guid id);

        /// <summary>Добавляет новый объект и сохраняет данные (Create).</summary>
        void Add(T item);

        /// <summary>Сохраняет изменения существующего объекта (Update).</summary>
        void Update(T item);

        /// <summary>Удаляет объект по идентификатору (Delete).</summary>
        /// <returns>true, если объект был удалён.</returns>
        bool Delete(Guid id);
    }
}
