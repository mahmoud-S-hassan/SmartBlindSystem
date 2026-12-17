using BlindSystem.Domain.Entities.MedicalEntity;
using BlindSystem.Infrastructure.Specification;
using Xunit;

namespace SmartBlindSystem.Tests.Specification;

public class MedicalProfileWithDetailsSpecTests
{
    [Fact]
    public void IncludesMedicationsForProfileWithMedications()
    {
        var profile = new MedicalProfile
        {
            Medications =
            [
                new Medication
                {
                    Name = "Medication",
                    Dosage = "10 mg",
                    Schedule = []
                }
            ]
        };
        var specification = new MedicalProfileWithDetailsSpec(Guid.NewGuid());

        Assert.Contains(
            specification.Include,
            include => ReferenceEquals(include.Compile()(profile), profile.Medications));
    }
}
