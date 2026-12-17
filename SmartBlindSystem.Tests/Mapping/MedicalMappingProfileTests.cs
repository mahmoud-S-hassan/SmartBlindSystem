using AutoMapper;
using BlindSystem.Domain.Entities.MedicalEntity;
using Microsoft.Extensions.Logging.Abstractions;
using Smart_Blind_System.API.DTOs.MedicalModuleDtos.MedicalProfileDtos;
using Smart_Blind_System.API.Mapping;
using Xunit;

namespace SmartBlindSystem.Tests.Mapping;

public class MedicalMappingProfileTests
{
    [Fact]
    public void Configuration_IsValid()
    {
        var configuration = new MapperConfiguration(config =>
            config.AddProfile<MedicalMappingProfile>(),
            NullLoggerFactory.Instance);

        configuration.AssertConfigurationIsValid();
    }

    [Fact]
    public void UpdateMedicationDto_MapsToMedication()
    {
        var configuration = new MapperConfiguration(config =>
            config.AddProfile<MedicalMappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = configuration.CreateMapper();
        var schedule = new List<DateTime> { DateTime.UtcNow };
        var dto = new UpdateMedicationDto
        {
            Name = "Medication",
            Dosage = "10 mg",
            Schedule = schedule
        };

        var medication = mapper.Map<Medication>(dto);

        Assert.Equal(dto.Name, medication.Name);
        Assert.Equal(dto.Dosage, medication.Dosage);
        Assert.Equal(schedule, medication.Schedule);
    }
}
