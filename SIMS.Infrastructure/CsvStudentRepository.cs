using System.Diagnostics;
using System.Globalization;
using System.Text;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Infrastructure;

public sealed class CsvStudentRepository : ICsvStudentRepository
{
    private readonly string _filePath;
    private readonly Dictionary<string, CsvStudentRecord> _students = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _studentIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _gate = new(1, 1);

    public long LastOperationMilliseconds { get; private set; }

    public CsvStudentRepository(string filePath)
    {
        _filePath = filePath;
        EnsureCsvFileExists();
    }

    public async Task<IReadOnlyList<CsvStudentRecord>> GetAllAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        await _gate.WaitAsync();
        try
        {
            await LoadAsync();
            return _students.Values.ToList();
        }
        finally
        {
            _gate.Release();
            stopwatch.Stop();
            LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        }
    }

    public async Task<CsvStudentRecord?> GetByIdAsync(string studentId)
    {
        var stopwatch = Stopwatch.StartNew();
        await _gate.WaitAsync();
        try
        {
            await LoadAsync();
            return _students.TryGetValue(studentId.Trim(), out var student) ? student : null;
        }
        finally
        {
            _gate.Release();
            stopwatch.Stop();
            LastOperationMilliseconds = stopwatch.ElapsedMilliseconds;
        }
    }

    public async Task<bool> ExistsAsync(string studentId)
    {
        await _gate.WaitAsync();
        try
        {
            await LoadAsync();
            return _studentIds.Contains(studentId.Trim());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task AddAsync(CsvStudentRecord student)
    {
        ArgumentNullException.ThrowIfNull(student);
        var id = student.StudentId.Trim();
        if (string.IsNullOrWhiteSpace(id)) throw new FormatException("StudentId is required.");

        await _gate.WaitAsync();
        try
        {
            await LoadAsync();
            if (_studentIds.Contains(id)) throw new InvalidOperationException($"Student ID '{id}' already exists.");

            await using var writer = new StreamWriter(_filePath, append: true, new UTF8Encoding(false));
            await writer.WriteLineAsync(FormatCsvLine(id, student.FullName, student.Email, student.Major, student.GPA));

            var record = new CsvStudentRecord
            {
                StudentId = id,
                FullName = student.FullName.Trim(),
                Email = student.Email.Trim(),
                Major = student.Major.Trim(),
                GPA = student.GPA
            };
            _students[id] = record;
            _studentIds.Add(id);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<byte[]> ExportToCsvBytesAsync()
    {
        var records = await GetAllAsync();
        var text = new StringBuilder();
        text.AppendLine("StudentId,FullName,Email,Major,GPA");
        foreach (var record in records)
            text.AppendLine(FormatCsvLine(record.StudentId, record.FullName, record.Email, record.Major, record.GPA));
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    private async Task LoadAsync()
    {
        _students.Clear();
        _studentIds.Clear();

        using var reader = new StreamReader(_filePath, Encoding.UTF8);
        var header = await reader.ReadLineAsync();
        if (header is null) return;

        while (await reader.ReadLineAsync() is { } line)
        {
            try
            {
                var fields = SplitCsvLine(line);
                if (fields.Count < 5) continue;

                var id = fields[0].Trim();
                if (string.IsNullOrWhiteSpace(id) ||
                    !decimal.TryParse(fields[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var gpa) ||
                    gpa < 0 || gpa > 4)
                    continue;

                if (!_studentIds.Add(id)) continue;

                _students[id] = new CsvStudentRecord
                {
                    StudentId = id,
                    FullName = fields[1].Trim(),
                    Email = fields[2].Trim(),
                    Major = fields[3].Trim(),
                    GPA = gpa
                };
            }
            catch
            {
                // Skip malformed CSV rows so the application remains available.
            }
        }
    }

    private void EnsureCsvFileExists()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        if (!File.Exists(_filePath))
        {
            using var writer = new StreamWriter(_filePath, false, new UTF8Encoding(false));
            writer.WriteLine("StudentId,FullName,Email,Major,GPA");
            var majors = new[] { "Computer Science", "Software Engineering", "Information Systems", "Data Science", "Cyber Security" };
            for (var i = 1; i <= 10_000; i++)
            {
                var gpa = 2.0m + ((i * 7) % 200) / 100m;
                var line = FormatCsvLine($"SV{i:00000}", $"Student {i}", $"student{i}@sims.edu", majors[(i - 1) % majors.Length], gpa);
                writer.WriteLine(line);
            }
        }
    }

    private static List<string> SplitCsvLine(string line)
    {
        var values = new List<string>();
        var value = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    value.Append('"');
                    i++;
                }
                else inQuotes = !inQuotes;
            }
            else if (character == ',' && !inQuotes)
            {
                values.Add(value.ToString());
                value.Clear();
            }
            else value.Append(character);
        }
        values.Add(value.ToString());
        return values;
    }

    private static string FormatCsvLine(params object[] values)
    {
        var result = values.Select(value =>
        {
            var text = value switch
            {
                decimal decimalValue => decimalValue.ToString("0.00", CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value?.ToString() ?? string.Empty
            };
            return text.Contains(',') || text.Contains('"') || text.Contains('\n')
                ? "\"" + text.Replace("\"", "\"\"") + "\""
                : text;
        });
        return string.Join(',', result);
    }
}
