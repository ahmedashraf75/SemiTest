using Microsoft.AspNetCore.Mvc;
using SemiTest.Application.Abstractions;
using SemiTest.Domain.Specifications;

namespace SemiTest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SpecificationsController : ControllerBase
{
    private readonly ISpecificationValidator _validator;
    private readonly ISpecificationRepository _repository;

    public SpecificationsController(
        ISpecificationValidator validator,
        ISpecificationRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateSpecification([FromBody] System.Text.Json.JsonElement payload)
    {
        var rawJson = payload.GetRawText();
        var structural = await _validator.ValidateStructuralAsync(rawJson);

        if (!structural.IsValid)
        {
            return BadRequest(new
            {
                Valid = false,
                Stage = "StructuralValidation",
                Errors = structural.Errors
            });
        }

        return Ok(new
        {
            Valid = true,
            Stage = "StructuralValidation",
            Message = "Specification matches JSON Schema."
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var specs = await _repository.GetAllAsync(cancellationToken);
        return Ok(specs);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var spec = await _repository.GetByIdAsync(id);
        if (spec is null)
            return NotFound(new { Message = $"Specification with ID {id} not found." });

        return Ok(spec);
    }
}
