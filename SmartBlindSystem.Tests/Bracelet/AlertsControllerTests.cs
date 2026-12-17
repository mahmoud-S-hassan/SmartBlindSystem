using System.Security.Claims;
using BlindSystem.Domain.Entities.DevicesEntities;
using BlindSystem.Domain.Entities.Enums;
using BlindSystem.Infrastructure.Data.DBContext;
using BlindSystem.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
        var userId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        dbContext.Devices.Add(CreateDevice(deviceId, userId));
        await dbContext.SaveChangesAsync();
        var controller = CreateController(dbContext, userId);
        var dto = new AlertCreateDto
        {
            DeviceId = deviceId,
            Description = "Emergency assistance requested.",
            AlertType = "SOS",
            Latitude = 37.7749,
            Longitude = -122.4194
        };

        await controller.SendSos(dto);

        var alert = await dbContext.Alerts.SingleAsync();
        Assert.Equal(dto.Description, alert.Description);
        Assert.Equal(dto.Latitude, alert.Location.Latitude);
        Assert.Equal(dto.Longitude, alert.Location.Longitude);
        var notification = await dbContext.AlertNotificationOutbox.SingleAsync();
        Assert.Equal(alert.Id, notification.AlertId);
        Assert.Equal("Pending", notification.Status);
    }

    [Fact]
    public async Task SendSos_RejectsDeviceOwnedByAnotherUser()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var deviceId = Guid.NewGuid();
        dbContext.Devices.Add(CreateDevice(deviceId, Guid.NewGuid()));
        await dbContext.SaveChangesAsync();
        var controller = CreateController(dbContext, Guid.NewGuid());

        var result = await controller.SendSos(new AlertCreateDto
        {
            DeviceId = deviceId,
            Description = "Emergency assistance requested.",
            AlertType = "SOS",
            Latitude = 37.7749,
            Longitude = -122.4194
        });

        Assert.IsType<NotFoundObjectResult>(result);
        Assert.Empty(await dbContext.Alerts.ToListAsync());
    }

    [Fact]
    public async Task SendSos_RejectsMissingAuthenticatedUserId()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var controller = CreateController(dbContext, null);

        var result = await controller.SendSos(new AlertCreateDto());

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task SendSos_RejectsMissingOrEmptyDeviceId()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var controller = CreateController(dbContext, Guid.NewGuid());

        var missingDeviceResult = await controller.SendSos(new AlertCreateDto
        {
            Description = "Emergency assistance requested.",
            Latitude = 37.7749,
            Longitude = -122.4194
        });
        var emptyDeviceResult = await controller.SendSos(new AlertCreateDto
        {
            DeviceId = Guid.Empty,
            Description = "Emergency assistance requested.",
            Latitude = 37.7749,
            Longitude = -122.4194
        });

        Assert.IsType<BadRequestObjectResult>(missingDeviceResult);
        Assert.IsType<BadRequestObjectResult>(emptyDeviceResult);
    }

    [Fact]
    public async Task SendSos_RejectsMissingCoordinates()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var controller = CreateController(dbContext, Guid.NewGuid());

        var result = await controller.SendSos(new AlertCreateDto
        {
            DeviceId = Guid.NewGuid(),
            Description = "Emergency assistance requested."
        });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(-91, 0)]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    [InlineData(0, 181)]
    [InlineData(double.NaN, 0)]
    public async Task SendSos_RejectsOutOfRangeCoordinates(double latitude, double longitude)
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var controller = CreateController(dbContext, Guid.NewGuid());

        var result = await controller.SendSos(new AlertCreateDto
        {
            DeviceId = Guid.NewGuid(),
            Description = "Emergency assistance requested.",
            Latitude = latitude,
            Longitude = longitude
        });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SendSos_RejectsModelBindingErrors()
    {
        var options = new DbContextOptionsBuilder<BlindSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new BlindSystemDbContext(options);
        var controller = CreateController(dbContext, Guid.NewGuid());
        controller.ModelState.AddModelError(nameof(AlertCreateDto.DeviceId), "Invalid GUID.");

        var result = await controller.SendSos(new AlertCreateDto
        {
            DeviceId = Guid.NewGuid(),
            Description = "Emergency assistance requested.",
            Latitude = 37.7749,
            Longitude = -122.4194
        });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void SendSos_RequiresAuthorization()
    {
        var method = typeof(AlertsController).GetMethod(nameof(AlertsController.SendSos));

        Assert.NotNull(method?.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).SingleOrDefault());
    }

    private static Device CreateDevice(Guid deviceId, Guid ownerUserId) => new()
    {
        Id = deviceId,
        OwnerUserId = ownerUserId,
        Type = DeviceType.SmartBracelet,
        DeviceName = "Bracelet",
        SerialNumber = deviceId.ToString(),
        FrimWareVersion = "1.0"
    };

    private static AlertsController CreateController(BlindSystemDbContext dbContext, Guid? userId)
    {
        var claims = userId is null
            ? Array.Empty<Claim>()
            : new[] { new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()) };
        var controller = new AlertsController(dbContext, new AlertService(dbContext));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
            }
        };
        return controller;
    }
}
