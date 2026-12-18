using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class CsvStudentController : Controller
{
    private const int PageSize = 20;
    private readonly ICsvStudentService _csvStudentService;

    public CsvStudentController(ICsvStudentService csvStudentService)
    {
        _csvStudentService = csvStudentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? studentId, int page = 1)
    {
        var stopwatch = Stopwatch.StartNew();
        var all = await _csvStudentService.GetAllAsync();

        CsvStudentRecord? searchResult = null;
        if (!string.IsNullOrWhiteSpace(studentId))
        {
            searchResult = await _csvStudentService.GetByIdAsync(studentId);
        }

        page = Math.Max(1, page);
        var totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (decimal)PageSize));
        page = Math.Min(page, totalPages);
        var students = all.Skip((page - 1) * PageSize).Take(PageSize).ToList();
        stopwatch.Stop();

        return View(new CsvStudentIndexViewModel
        {
            Students = students,
            SearchStudentId = studentId,
            SearchResult = searchResult,
            TotalRecords = all.Count,
            PageNumber = page,
            PageSize = PageSize,
            TotalPages = totalPages,
            ProcessingMilliseconds = stopwatch.ElapsedMilliseconds
        });
    }

    [HttpGet]
    public IActionResult Add() => View(new AddCsvStudentViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddCsvStudentViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var record = new CsvStudentRecord
        {
            StudentId = model.StudentId.Trim(),
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Major = model.Major.Trim(),
            GPA = model.GPA
        };

        var added = await _csvStudentService.AddAsync(record);
        if (!added)
        {
            ModelState.AddModelError(nameof(model.StudentId), "The Student ID already exists or the data is invalid.");
            return View(model);
        }

        TempData["SuccessMessage"] = "CSV student record added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var bytes = await _csvStudentService.ExportToCsvBytesAsync();
        return File(bytes, "text/csv", "students_large.csv");
    }
}
