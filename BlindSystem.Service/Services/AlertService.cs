using BlindSystem.Domain.Entities.ActionEntity;
using BlindSystem.Infrastructure.Data.DBContext;
using BlindSystem.Service.Interfaces;

namespace BlindSystem.Service.Services
{
    public class AlertService : IAlertService
    {
        private readonly BlindSystemDbContext _dbContext;

        public AlertService(BlindSystemDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task EnqueueSosNotificationAsync(Alert alert)
        {
            await _dbContext.AlertNotificationOutbox.AddAsync(new AlertNotificationOutbox
            {
                Alert = alert
            });
        }
    }
}
