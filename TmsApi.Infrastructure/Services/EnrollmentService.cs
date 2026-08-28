
using Microsoft.Extensions.Logging;
namespace TmsApi.Infrastructure.Services;

public record EnrollmentRecord(
    string Id,
    int StudentId,
    string StudentName,
    int CourseId,
    string CourseName,
    string Status,
    DateTime EnrolledAt);

public interface IEnrollmentService
{
    Task<EnrollmentRecord> EnrollAsync(
        string studentId,
        string courseCode);

    Task<EnrollmentRecord?> GetByIdAsync(string id);

    Task<IReadOnlyList<EnrollmentRecord>> GetAllAsync();

    Task<bool> DeleteAsync(string id);

    Task<IReadOnlyList<EnrollmentRecord>> GetByCourseAsync(string courseCode);

    Task<bool> ApproveAsync(string id);
}

public class EnrollmentService : IEnrollmentService
{
    private readonly Dictionary<string, EnrollmentRecord> _store = new();
    private readonly ILogger<EnrollmentService> _logger;

   public EnrollmentService(ILogger<EnrollmentService> logger)
{
    _logger = logger;

    _store["enr-001"] = new EnrollmentRecord(
        "enr-001",
        1,
        "Liya Kebede",
        1,
        "Introduction to Computer Science",
        "Pending",
        DateTime.UtcNow);

    _store["enr-002"] = new EnrollmentRecord(
        "enr-002",
        2,
        "Abebe Bekele",
        2,
        "Data Structures and Algorithms",
        "Pending",
        DateTime.UtcNow);

    _store["enr-003"] = new EnrollmentRecord(
        "enr-003",
        3,
        "Sara Ahmed",
        3,
        "Calculus I",
        "Approved",
        DateTime.UtcNow);
}

  public Task<EnrollmentRecord> EnrollAsync(
    string studentId,
    string courseCode)
{
    var existing = _store.Values
        .FirstOrDefault(e =>
            e.StudentId.ToString() == studentId &&
            e.CourseName == courseCode);

    if (existing is not null)
    {
        _logger.LogWarning(
            "Duplicate enrollment attempt {StudentId} already in {CourseCode} (record {EnrollmentId})",
            studentId,
            courseCode,
            existing.Id);

        return Task.FromResult(existing);
    }

    var id = Guid.NewGuid().ToString("N")[..8];

    var record = new EnrollmentRecord(
        id,
        int.Parse(studentId),
        "Unknown Student",
        0,
        courseCode,
        "Pending",
        DateTime.UtcNow);

    _store[id] = record;

    _logger.LogInformation(
        "Enrolled {StudentId} in {CourseCode} record {EnrollmentId}",
        studentId,
        courseCode,
        id);

    return Task.FromResult(record);
}
    public Task<EnrollmentRecord?> GetByIdAsync(string id)
    {
        _store.TryGetValue(id, out var record);

        if (record is null)
        {
            _logger.LogWarning(
                "Enrollment {EnrollmentId} not found",
                id);
        }

        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<EnrollmentRecord>> GetAllAsync()
    {
        IReadOnlyList<EnrollmentRecord> all =
            _store.Values.ToList();

        return Task.FromResult(all);
    }

    public Task<bool> DeleteAsync(string id)
    {
        var removed = _store.Remove(id);

        if (removed)
        {
            _logger.LogInformation(
                "Deleted enrollment {EnrollmentId}",
                id);
        }
        else
        {
            _logger.LogWarning(
                "Delete failed enrollment {EnrollmentId} not found",
                id);
        }

        return Task.FromResult(removed);
    }
public Task<IReadOnlyList<EnrollmentRecord>> GetByCourseAsync(string courseCode)
{
    IReadOnlyList<EnrollmentRecord> enrollments =
        _store.Values
            .Where(e => e.CourseName == courseCode)
            .ToList();

    return Task.FromResult(enrollments);
}
public Task<bool> ApproveAsync(string id)
{
    if (!_store.TryGetValue(id, out var enrollment))
    {
        _logger.LogWarning(
            "Approval failed. Enrollment {EnrollmentId} not found",
            id);

        return Task.FromResult(false);
    }

    if (enrollment.Status != "Pending")
    {
        _logger.LogWarning(
            "Enrollment {EnrollmentId} is already {Status}",
            id,
            enrollment.Status);

        return Task.FromResult(false);
    }

    var approved = enrollment with
    {
        Status = "Approved"
    };

    _store[id] = approved;

    _logger.LogInformation(
        "Enrollment {EnrollmentId} approved",
        id);

    return Task.FromResult(true);
}
}
public class TmsDatabaseException(string message)
    :Exception(message);

