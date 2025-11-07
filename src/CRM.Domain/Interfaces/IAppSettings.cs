namespace CRM.Domain.Interfaces;

/// <summary>
/// Глобальные настройки приложения, которые влияют на бизнес-логику.
/// </summary>
public interface IAppSettings
{
    /// <summary>
    /// Включено ли резервирование товара (операции RESERVE/RELEASE).
    /// </summary>
    bool ReservationEnabled { get; }
}
