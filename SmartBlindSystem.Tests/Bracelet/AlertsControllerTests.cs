using BlindSystem.Infrastructure.Data.DBContext;
using Microsoft.EntityFrameworkCore;
using Smart_Blind_System.API.Controllers.BraceletControllers;
using Smart_Blind_System.API.DTOs.BraceletDtos;
using Xunit;

namespace SmartBlindSystem.Tests.Bracelet;

public class AlertsControllerTests
{
    [Fact]
    public async Task SendSos_PersistsDescriptionAndLocation()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var dto = new AlertCreateDto
        {
            UserId = Guid.NewGuid().ToString(),
            DeviceId = Guid.NewGuid().ToString(),
            Description = "Emergency assistance requested.",
            AlertType = "SOS",
            Latitude = 37.7749,
            Longitude = -122.4194
        };
        var controller = new AlertsController(dbContext);

        await controller.SendSos(dto);

        var alert = await dbContext.Alerts.SingleAsync();
        Assert.Equal(dto.Description, alert.Description);
        Assert.Equal(dto.Latitude, alert.Location.Latitude);
        Assert.Equal(dto.Longitude, alert.Location.Longitude);
    }
}
