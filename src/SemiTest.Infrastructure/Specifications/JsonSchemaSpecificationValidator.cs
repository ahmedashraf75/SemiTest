using System.Text.Json;
using Json.Schema;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Specifications;

namespace SemiTest.Infrastructure.Specifications;

public class JsonSchemaSpecificationValidator : ISpecificationValidator
{
    private readonly SpecificationRules _semanticRules = new();
    private readonly JsonSchema _schema;

    public JsonSchemaSpecificationValidator()
    {
        var schemaJson = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "title": "TestSpecification",
          "type": "object",
          "required": ["specificationCode", "version", "deviceModel", "steps"],
          "properties": {
            "schemaVersion": { "type": "string" },
            "specificationCode": { "type": "string", "minLength": 1 },
            "version": { "type": "integer", "minimum": 1 },
            "deviceModel": { "type": "string", "minLength": 1 },
            "steps": {
              "type": "array",
              "minItems": 1,
              "items": {
                "type": "object",
                "required": ["stepCode", "parameter", "unit", "minimum", "maximum"],
                "properties": {
                  "stepCode": { "type": "string", "minLength": 1 },
                  "parameter": { "type": "string", "minLength": 1 },
                  "unit": { "type": "string", "minLength": 1 },
                  "minimum": { "type": "number" },
                  "maximum": { "type": "number" },
                  "stimulus": {
                    "type": "object",
                    "required": ["voltage", "unit"],
                    "properties": {
                      "voltage": { "type": "number" },
                      "unit": { "type": "string" },
                      "current": { "type": "number" },
                      "currentUnit": { "type": "string" }
                    }
                  }
                }
              }
            }
          }
        }
        """;

        _schema = JsonSchema.FromText(schemaJson);
    }

    public Task<SpecificationValidationResult> ValidateStructuralAsync(string jsonContent, CancellationToken cancellationToken = default)
    {
        try
        {
            using var document = JsonDocument.Parse(jsonContent);
            var result = _schema.Evaluate(document.RootElement);

            if (!result.IsValid)
            {
                var errors = new List<string>();
                if (result.Errors != null)
                {
                    foreach (var kvp in result.Errors)
                    {
                        errors.Add($"{kvp.Key}: {kvp.Value}");
                    }
                }

                if (errors.Count == 0)
                {
                    errors.Add("JSON structure failed specification schema validation.");
                }

                return Task.FromResult(SpecificationValidationResult.Failure(errors));
            }

            return Task.FromResult(SpecificationValidationResult.Success());
        }
        catch (JsonException ex)
        {
            return Task.FromResult(SpecificationValidationResult.Failure($"Malformed JSON syntax: {ex.Message}"));
        }
    }

    public async Task<SpecificationValidationResult> ValidateAsync(
        TestSpecification specification,
        string? rawJson = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        if (!string.IsNullOrWhiteSpace(rawJson))
        {
            var structural = await ValidateStructuralAsync(rawJson, cancellationToken);
            if (!structural.IsValid)
                return structural;
        }

        return _semanticRules.Validate(specification);
    }
}
