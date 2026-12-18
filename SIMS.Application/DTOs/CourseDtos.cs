using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class CourseDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string AssignedFacultyName { get; set; } = string.Empty;
}

public class CreateCourseDto
{
    [Required(ErrorMessage = "Course code is required.")]
    [Display(Name = "Course Code")]
    public string Code { get; set; } = string.Empty;
    [Required(ErrorMessage = "Course title is required.")]
    [Display(Name = "Course Title")]
    public string Title { get; set; } = string.Empty;
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;
    [Required(ErrorMessage = "Credits are required."), Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    [Display(Name = "Credits")]
    public int Credits { get; set; }
    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }
    [Display(Name = "Assigned Faculty")]
    public Guid? AssignedFacultyId { get; set; }
    [Display(Name = "Prerequisite Course")]
    public Guid? PrerequisiteCourseId { get; set; }
}

public class UpdateCourseDto
{
    public Guid Id { get; set; }
    [Required(ErrorMessage = "Course title is required.")]
    [Display(Name = "Course Title")]
    public string Title { get; set; } = string.Empty;
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;
    [Required(ErrorMessage = "Credits are required."), Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    [Display(Name = "Credits")]
    public int Credits { get; set; }
    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }
    [Display(Name = "Assigned Faculty")]
    public Guid? AssignedFacultyId { get; set; }
    [Display(Name = "Prerequisite Course")]
    public Guid? PrerequisiteCourseId { get; set; }
}
