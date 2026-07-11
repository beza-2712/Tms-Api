using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TmsApi.Data;
using TmsApi.Entities;
using TmsApi.Service;
using TmsApi.Persistence;
using TmsApi.Filters;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi(); // Required for MapOpenApi and MapScalarApiReference

builder.Services.AddControllers(options =>
{
    options.Filters.Add<AuditLogFilter>();
});

// Authentication / Authorization
builder.Services
    .AddAuthentication("Training")
    .AddScheme<AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);
builder.Services.AddAuthorization();

// Services
builder.Services.AddSingleton<EnrollmentWorker>();         
builder.Services.AddSingleton<IEnrollmentService, EnrollmentService>(); 

builder.Services.AddOptions<PaymentOptions>()
    .BindConfiguration("Payments")
    .ValidateDataAnnotations()
    .ValidateOnStart(); 

// ProblemDetails registration
builder.Services.AddProblemDetails();


builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.AddDbContext<TmsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("TmsDatabase"))
    .LogTo(Console.WriteLine, LogLevel.Information) // Log SQL to output window
    .EnableSensitiveDataLogging()); // Show parameters in query logs (dev only)
 builder.Services.AddScoped<ICourseService, CourseService>();
var app = builder.Build();

// Middleware order
app.UseMiddleware<RequestLoggingMiddleware>(); // outer wrapper
// app.UseProblemDetails();    // format errors/status codes as JSON
app.UseExceptionHandler();    // catch exceptions
app.UseStatusCodePages();    // wrap empty-body codes
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi(); 
app.MapScalarApiReference();
 // Required for MapOpenApi and MapScalarApiReference 


// Endpoints
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001", 
    letterGrade = "A"
})).RequireAuthorization();

app.MapGet("/api/enrollments/worker-smoke", (EnrollmentWorker worker) =>
{
    worker.ProcessBatch();
    return Results.Ok("processed");
});

app.MapPost("/api/enrollments/test", async (IEnrollmentService service) =>
{
    // … your test logic …
    return Results.Ok("Logging test completed - check console for structured logs");
});

// Test route that throws
app.MapGet("/api/error", () =>
{
    throw new TmsDatabaseException("Simulated database failure for ProblemDetails testing");
});

app.MapControllers();


// Seed test data at startup
using (var scope = app.Services.CreateScope())
{
var context = scope.ServiceProvider.GetRequiredService<TmsDbContext>();
    context.Database.Migrate(); // Applies any pending migrations; keeps migration history intact
if (!context.Students.Any())
{
    var students = new List<Student>
{
    new() { RegistrationNumber = "TMS-2026-0001", Name = "AliceSmith", GPA = 3.8m, IsActive = true },
    new() { RegistrationNumber = "TMS-2026-0002", Name = "Bob Jones", GPA = 2.9m, IsActive = true },
    new() { RegistrationNumber = "TMS-2026-0003", Name = "Charlie Brown", GPA = 3.4m, IsActive = false },
    new() { RegistrationNumber = "TMS-2026-0004", Name = "DianaPrince", GPA = 3.9m, IsActive = true },
    new() { RegistrationNumber = "TMS-2026-0005", Name = "EvanWright", GPA = 2.5m, IsActive = true }
};
context.Students.AddRange(students);

    var courses = new List<Course>
{
    new() { Code = "CS-101", Title = "Introduction to ComputerScience", MaxCapacity = 30 },
    new() { Code = "CS-201", Title = "Data Structures and Algorithms", MaxCapacity = 25 },
    new() { Code = "MAT-101", Title = "Calculus I", MaxCapacity =40 }
};
context.Courses.AddRange(courses);

context.SaveChanges();
    var enrollments = new List<Enrollment>
{
new() { StudentId = students[0].Id, CourseId = courses[0].Id, Grade = 4.0m },
new() { StudentId = students[0].Id, CourseId = courses[1].Id, Grade = 3.6m },
new() { StudentId = students[1].Id, CourseId = courses[0].Id, Grade = 2.8m },
new() { StudentId = students[3].Id, CourseId = courses[1].Id, Grade = 3.9m }
};
context.Enrollments.AddRange(enrollments);

context.SaveChanges();
}
}
////////M6_s2
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<TmsDbContext>();

    await DataSeeder.SeedAsync(context);
}
app.Run();
