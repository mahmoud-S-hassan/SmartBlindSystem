using BlindSystem.Domain.Entities.ActionEntity;

namespace BlindSystem.Service.Interfaces
{
    public interface IAlertService
    {
        Task EnqueueSosNotificationAsync(Alert alert);
    }
}
