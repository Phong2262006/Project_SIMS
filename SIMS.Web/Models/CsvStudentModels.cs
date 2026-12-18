using System.ComponentModel.DataAnnotations;
using SIMS.Domain.Entities;

namespace SIMS.Web.Models;

public sealed class CsvStudentIndexViewModel
{
    public IReadOnlyList<CsvStudentRecord> Students { get; init; } = Array.Empty<CsvStudentRecord>();
    public string? SearchStudentId { get; init; }
    public CsvStudentRecord? SearchResult { get; init; }
    public int TotalRecords { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
    public long ProcessingMilliseconds { get; init; }
}

public sealed class AddCsvStudentViewModel
{
    [Required]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Major { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "4")]
    [Display(Name = "GPA")]
    public decimal GPA { get; set; }
}
