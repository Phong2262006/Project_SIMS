using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public sealed class CsvStudentService : ICsvStudentService
{
    private readonly ICsvStudentRepository _repository;

    public CsvStudentService(ICsvStudentRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<CsvStudentRecord>> GetAllAsync() => _repository.GetAllAsync();

    public Task<CsvStudentRecord?> GetByIdAsync(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId)) return Task.FromResult<CsvStudentRecord?>(null);
        return _repository.GetByIdAsync(studentId);
    }

    public async Task<bool> AddAsync(CsvStudentRecord student)
    {
        ArgumentNullException.ThrowIfNull(student);
        if (string.IsNullOrWhiteSpace(student.StudentId) ||
            string.IsNullOrWhiteSpace(student.FullName) ||
            string.IsNullOrWhiteSpace(student.Email) ||
            string.IsNullOrWhiteSpace(student.Major) ||
            student.GPA < 0 || student.GPA > 4)
            return false;

        if (await _repository.ExistsAsync(student.StudentId)) return false;

        await _repository.AddAsync(student);
        return true;
    }

    public Task<byte[]> ExportToCsvBytesAsync() => _repository.ExportToCsvBytesAsync();
}
