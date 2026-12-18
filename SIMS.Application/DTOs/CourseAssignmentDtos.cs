using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class CourseAssignmentDto
{
    [Required]
    public Guid StudentId { get; set; }

    [Required]
    public Guid CourseId { get; set; }
}

public class CourseAssignmentPageDto : CourseAssignmentDto
{
    public IEnumerable<StudentCourseOptionDto> Students { get; set; } = [];
    public IEnumerable<StudentCourseOptionDto> Courses { get; set; } = [];
    public IEnumerable<CourseEnrollmentRowDto> Enrollments { get; set; } = [];
}

public class StudentCourseOptionDto
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class CourseEnrollmentRowDto
{
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
}

public class CourseAssignmentResultDto
{
    public bool Succeeded { get; set; }
    public string Message { get; set; } = string.Empty;
}
