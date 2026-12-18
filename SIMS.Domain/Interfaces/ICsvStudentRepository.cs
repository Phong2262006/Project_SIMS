using SIMS.Domain.Entities;

namespace SIMS.Domain.Interfaces;

public interface ICsvStudentRepository
{
    Task<IReadOnlyList<CsvStudentRecord>> GetAllAsync();
    Task<CsvStudentRecord?> GetByIdAsync(string studentId);
    Task AddAsync(CsvStudentRecord student);
    Task<bool> ExistsAsync(string studentId);
    Task<byte[]> ExportToCsvBytesAsync();
}
