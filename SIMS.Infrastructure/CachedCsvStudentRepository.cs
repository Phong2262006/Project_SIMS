using System.Diagnostics;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Infrastructure;

public sealed class CachedCsvStudentRepository : ICsvStudentRepository
{
    private readonly ICsvStudentRepository _inner;
    private readonly object _cacheLock = new();
    private Dictionary<string, CsvStudentRecord>? _cache;

    public long LastOperationMilliseconds { get; private set; }

    public CachedCsvStudentRepository(ICsvStudentRepository inner)
    {
        _inner = inner;
    }

    public async Task<IReadOnlyList<CsvStudentRecord>> GetAllAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        var cache = await GetCacheAsync();
        var result = cache.Values.ToList();
        stopwatch.Stop();
        LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        return result;
    }

    public async Task<CsvStudentRecord?> GetByIdAsync(string studentId)
    {
        var stopwatch = Stopwatch.StartNew();
        var cache = await GetCacheAsync();
        cache.TryGetValue(studentId.Trim(), out var record);
        stopwatch.Stop();
        LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        return record;
    }

    public async Task<bool> ExistsAsync(string studentId)
    {
        var stopwatch = Stopwatch.StartNew();
        var cache = await GetCacheAsync();
        var exists = cache.ContainsKey(studentId.Trim());
        stopwatch.Stop();
        LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        return exists;
    }

    public async Task AddAsync(CsvStudentRecord student)
    {
        await _inner.AddAsync(student);
        var cache = await GetCacheAsync();
        lock (_cacheLock)
            cache[student.StudentId.Trim()] = student;
    }

    public async Task<byte[]> ExportToCsvBytesAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        var bytes = await _inner.ExportToCsvBytesAsync();
        stopwatch.Stop();
        LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        return bytes;
    }

    private async Task<Dictionary<string, CsvStudentRecord>> GetCacheAsync()
    {
        if (_cache is not null) return _cache;
        lock (_cacheLock)
        {
            if (_cache is not null) return _cache;
        }

        var records = await _inner.GetAllAsync();
        var loaded = records.ToDictionary(
            record => record.StudentId,
            record => record,
            StringComparer.OrdinalIgnoreCase);

        lock (_cacheLock)
            _cache ??= loaded;
        return _cache;
    }
}
