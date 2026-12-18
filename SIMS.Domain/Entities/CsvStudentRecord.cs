namespace SIMS.Domain.Entities;

public sealed class CsvStudentRecord
{
    public string StudentId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Major { get; init; } = string.Empty;
    public decimal GPA { get; init; }
}
