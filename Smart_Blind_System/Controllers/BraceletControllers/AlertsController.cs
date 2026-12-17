using BlindSystem.Domain.Entities.ActionEntity;
using BlindSystem.Domain.Entities.DevicesEntities;
using BlindSystem.Domain.Entities.UserEntity;
using BlindSystem.Infrastructure.Data.DBContext;
using BlindSystem.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Smart_Blind_System.API.DTOs.BraceletDtos;

namespace Smart_Blind_System.API.Controllers.BraceletControllers
{
    public class AlertsController : BaseController
    {

        private readonly BlindSystemDbContext _dbContext;
        private readonly IAlertService _alertService;

        public AlertsController(BlindSystemDbContext DbContext, IAlertService alertService)
        {
            _dbContext = DbContext;
            _alertService = alertService;
        }

        [Authorize]
        [HttpPost("send-sos")]

        public async Task<ActionResult> SendSos([FromForm] AlertCreateDto dto)
        {
            Guid userGuid = GetUserId();
            if (userGuid == Guid.Empty) return Unauthorized();
            if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));
            if (dto.DeviceId is not Guid deviceGuid || deviceGuid == Guid.Empty)
                return BadRequest("DeviceId is required.");
            if (dto.Latitude is not double latitude || !double.IsFinite(latitude) || latitude is < -90 or > 90)
                return BadRequest("Latitude must be between -90 and 90.");
            if (dto.Longitude is not double longitude || !double.IsFinite(longitude) || longitude is < -180 or > 180)
                return BadRequest("Longitude must be between -180 and 180.");

            var ownsDevice = await _dbContext.Devices
                .AnyAsync(device => device.Id == deviceGuid && device.OwnerUserId == userGuid);
            if (!ownsDevice) return NotFound("Device not found.");

            var alert = new Alert
            {
                UserId = userGuid,
                DeviceId = deviceGuid,
                Description = dto.Description,
                Latitude = latitude,
                Longitude = longitude,
                Location = new GeoLocation
                {
                    Latitude = latitude,
                    Longitude = longitude,
                    CapturedAt = DateTime.UtcNow
                },
                AlertType = dto.AlertType,
                CreatedAt = DateTime.UtcNow

            };

            await _dbContext.Alerts.AddAsync(alert);
            await _alertService.EnqueueSosNotificationAsync(alert);
            await _dbContext.SaveChangesAsync();

            var contacts = await _dbContext.EmergencyContect
                .Where(u => u.UserId == userGuid)
                .ToListAsync();

            return Accepted(new
            {
                Message = "SOS recorded and notification queued.",
                ContactCount = contacts.Count
            });

        }
    }
}
