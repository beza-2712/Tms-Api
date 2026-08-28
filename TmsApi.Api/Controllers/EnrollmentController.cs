using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using TmsApi.Infrastructure.Services;
using TmsApi.Application.Hubs;

namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/enrollments")]
[Tags("Enrollments")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class EnrollmentController(
    IEnrollmentService enrollmentService,
    IHubContext<TmsHub, ITmsHubClient> hubContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EnrollmentRecord>), StatusCodes.Status200OK)]
    [EndpointSummary("List all enrollments")]
    [EndpointDescription("Returns a list of all student enrollments.")]
    public async Task<IActionResult> GetAll()
    {
        var enrollments = await enrollmentService.GetAllAsync();
        return Ok(enrollments);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EnrollmentRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get an enrollment by ID")]
    [EndpointDescription("Returns a single enrollment. Returns 404 if the enrollment does not exist.")]
    public async Task<IActionResult> GetById(string id)
    {
        var record = await enrollmentService.GetByIdAsync(id);

        return record is not null
            ? Ok(record)
            : NotFound();
    }

    [HttpPost]
    [ProducesResponseType(typeof(EnrollmentRecord), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [EndpointSummary("Create a new enrollment")]
    [EndpointDescription("Enrolls a student in a course.")]
    public async Task<IActionResult> Create([FromBody] CreateEnrollmentRequest request)
    {
        var record = await enrollmentService.EnrollAsync(
            request.StudentId,
            request.CourseCode);

        return CreatedAtAction(
            nameof(GetById),
            new { id = record.Id },
            record);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Delete an enrollment")]
    [EndpointDescription("Deletes an enrollment by its ID.")]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await enrollmentService.DeleteAsync(id);

        return deleted
            ? NoContent()
            : NotFound();
    }
    
    [HttpPost("{id}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(string id)
    {
        var approved = await enrollmentService.ApproveAsync(id);

        if (approved)
        {
            // Broadcast status change to all connected Angular clients
            await hubContext.Clients.All.ReceiveEnrollmentStatusUpdated(id, "Approved");
            return NoContent();
        }

        return NotFound();
    }
}

public record CreateEnrollmentRequest(string StudentId, string CourseCode);