using SemiTest.Domain.Specifications;
using SemiTest.Infrastructure.Specifications;
using Xunit;

namespace SemiTest.Infrastructure.Tests;

public class SpecificationValidatorTests
{
    private readonly JsonSchemaSpecificationValidator _validator = new();

    [Fact]
    public async Task ValidateStructural_ValidSpecificationJson_ReturnsSuccess()
    {
        var json = """
        {
          "schemaVersion": "1.0",
          "specificationCode": "MOSFET-TEST-001",
          "version": 1,
          "deviceModel": "DEMO-MOSFET",
          "steps": [
            {
              "stepCode": "LEAK-001",
              "parameter": "leakage_current",
              "unit": "uA",
              "minimum": 0.0,
              "maximum": 10.0,
              "stimulus": {
                "voltage": 4.0,
                "unit": "V"
              }
            }
          ]
        }
        """;

        var result = await _validator.ValidateStructuralAsync(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateStructural_MissingRequiredField_ReturnsFailure()
    {
        var invalidJson = """
        {
          "schemaVersion": "1.0",
          "version": 1
        }
        """;

        var result = await _validator.ValidateStructuralAsync(invalidJson);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }
}
