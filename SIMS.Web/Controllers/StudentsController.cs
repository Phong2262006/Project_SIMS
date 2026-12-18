using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController : Controller
{
    private readonly IStudentService _studentService;
    private readonly UserManager<AppUser> _userManager;

    public StudentsController(IStudentService studentService, UserManager<AppUser> userManager)
    {
        _studentService = studentService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var students = await _studentService.GetAllStudentsAsync();
        foreach (var student in students)
        {
            var appUser = await GetStudentUserAsync(student);
            if (appUser != null)
            {
                student.FirstName = appUser.FirstName;
                student.LastName = appUser.LastName;
                student.Email = appUser.Email ?? "";
            }
        }
        return View(students);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto model)
    {
        model.StudentId = model.StudentId?.Trim() ?? "";
        model.FirstName = model.FirstName?.Trim() ?? "";
        model.LastName = model.LastName?.Trim() ?? "";

        var students = await _studentService.GetAllStudentsAsync();
        if (students.Any(s => s.StudentId.Equals(model.StudentId, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.StudentId), "A student with this Student ID already exists.");
        }

        var departments = await _studentService.GetDepartmentsAsync();
        if (model.DepartmentId == Guid.Empty || !departments.Any(d => d.Id == model.DepartmentId))
        {
            ModelState.AddModelError(nameof(model.DepartmentId), "Please select a valid department.");
        }

        if (model.DateOfBirth == default)
        {
            ModelState.AddModelError(nameof(model.DateOfBirth), "Date of birth is required.");
        }
        else if (model.DateOfBirth > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DateOfBirth), "Date of birth cannot be in the future.");
        }

        if (ModelState.IsValid)
        {
            // 1. Create Identity User
            var email = $"{model.StudentId.ToLowerInvariant()}@sims.com";
            var newUser = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = model.FirstName,
                LastName = model.LastName
            };

            var result = await _userManager.CreateAsync(newUser, $"Sims@{model.StudentId}1");
            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(newUser, "Student");
                if (roleResult.Succeeded)
                {
                    model.UserId = newUser.Id;
                    if (await _studentService.CreateStudentAsync(model))
                    {
                        TempData["SuccessMessage"] = "Student created successfully!";
                        return RedirectToAction(nameof(Index));
                    }

                    ModelState.AddModelError("", "The student record could not be saved.");
                }

                var cleanupResult = await _userManager.DeleteAsync(newUser);
                foreach (var error in roleResult.Errors.Concat(cleanupResult.Errors))
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
        }
        
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        // Get AppUser for name
        var appUser = await GetStudentUserAsync(student);
        
        var model = new UpdateStudentDto
        {
            Id = student.Id,
            FirstName = appUser?.FirstName ?? "",
            LastName = appUser?.LastName ?? "",
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };

        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateStudentDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _studentService.UpdateStudentAsync(model);

            // Update AppUser names
            var student = await _studentService.GetStudentByIdAsync(id);
            if (student != null)
            {
                var appUser = await GetStudentUserAsync(student);
                if (appUser != null)
                {
                    appUser.FirstName = model.FirstName;
                    appUser.LastName = model.LastName;
                    await _userManager.UpdateAsync(appUser);
                }
            }

            TempData["SuccessMessage"] = "Student updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student != null)
        {
            // Delete Identity user
            var appUser = await GetStudentUserAsync(student);
            if (appUser != null)
            {
                await _userManager.DeleteAsync(appUser);
            }

            // Delete Student
            await _studentService.DeleteStudentAsync(id);
            TempData["SuccessMessage"] = "Student deleted successfully!";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<AppUser?> GetStudentUserAsync(StudentDto student)
    {
        if (!string.IsNullOrWhiteSpace(student.UserId))
        {
            var user = await _userManager.FindByIdAsync(student.UserId);
            if (user != null) return user;
        }

        var email = $"{student.StudentId.Trim().ToLowerInvariant()}@sims.com";
        return await _userManager.FindByEmailAsync(email)
            ?? await _userManager.FindByNameAsync(email);
    }
}
