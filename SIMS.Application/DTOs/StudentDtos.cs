using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class StudentDto
{
    public Guid Id { get; set; }
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
    [Display(Name = "Date of Birth")]
    public DateTime DateOfBirth { get; set; }
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;
    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}

public class CreateStudentDto
{
    [Required(ErrorMessage = "Student ID is required.")]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;
    [Required(ErrorMessage = "First name is required.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Last name is required.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string UserId { get; set; } = string.Empty; // Will be set by Controller
}

public class UpdateStudentDto
{
    public Guid Id { get; set; }
    [Required(ErrorMessage = "First name is required.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Last name is required.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;
    [Display(Name = "Date of Birth")]
    public DateTime DateOfBirth { get; set; }
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;
    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }
}
