using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ICsvStudentService
{
    Task<IReadOnlyList<CsvStudentRecord>> GetAllAsync();
    Task<CsvStudentRecord?> GetByIdAsync(string studentId);
    Task<bool> AddAsync(CsvStudentRecord student);
    Task<byte[]> ExportToCsvBytesAsync();
}
