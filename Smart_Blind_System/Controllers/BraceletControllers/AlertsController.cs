using BlindSystem.Domain.Entities.ActionEntity;
using BlindSystem.Domain.Entities.DevicesEntities;
using BlindSystem.Infrastructure.Data.DBContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Smart_Blind_System.API.DTOs.BraceletDtos;

namespace Smart_Blind_System.API.Controllers.BraceletControllers
{
    public class AlertsController : BaseController
    {

        private readonly BlindSystemDbContext _dbContext;
        public AlertsController(BlindSystemDbContext DbContext)
        {
            _dbContext = DbContext;
        }

        [Authorize]
        [HttpPost("send-sos")]

        public async Task<ActionResult> SendSos([FromForm] AlertCreateDto dto)
        {
            Guid userGuid = GetUserId();
            if (userGuid == Guid.Empty) return Unauthorized();
            Guid deviceGuid = Guid.Parse(dto.DeviceId);
            var ownsDevice = await _dbContext.Devices
                .AnyAsync(device => device.Id == deviceGuid && device.OwnerUserId == userGuid);
            if (!ownsDevice) return NotFound("Device not found.");
            var alter = new Alert
            {
                UserId = userGuid,
                DeviceId = deviceGuid,
                Description = dto.Description,
                Location = new BlindSystem.Domain.Entities.UserEntity.GeoLocation
                {
                    Latitude = dto.Latitude,
                    Longitude = dto.Longitude,
                    CapturedAt = DateTime.UtcNow
                },
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                AlertType = dto.AlertType,
                CreatedAt = DateTime.UtcNow

            };

            await _dbContext.Alerts.AddAsync(alter);
            await _dbContext.SaveChangesAsync();

            var contacts = await _dbContext.EmergencyContect
                .Where(u => u.UserId == userGuid)
                .ToListAsync();

            return Ok(new
            {
                Message = "SOS Received and Logged",
                ContactCount = contacts.Count
            });

        }
    }
}
