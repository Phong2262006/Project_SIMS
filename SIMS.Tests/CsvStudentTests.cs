using Moq;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Infrastructure;

namespace SIMS.Tests;

public sealed class CsvStudentTests
{
    [Fact]
    public async Task Unit_GetAll_ReturnsRepositoryRecords()
    {
        var repository = new Mock<ICsvStudentRepository>();
        repository.Setup(x => x.GetAllAsync()).ReturnsAsync(new[]
        {
            new CsvStudentRecord { StudentId = "SV001", FullName = "Test Student", Email = "test@sims.edu", Major = "CS", GPA = 3.5m }
        });
        var service = new CsvStudentService(repository.Object);

        var result = await service.GetAllAsync();

        Assert.Single(result);
        repository.Verify(x => x.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task Unit_GetById_WithBlankId_ReturnsNullWithoutRepositoryCall()
    {
        var repository = new Mock<ICsvStudentRepository>();
        var service = new CsvStudentService(repository.Object);

        var result = await service.GetByIdAsync("  ");

        Assert.Null(result);
        repository.Verify(x => x.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Unit_Add_ReturnsFalseForDuplicateStudentId()
    {
        var repository = new Mock<ICsvStudentRepository>();
        repository.Setup(x => x.ExistsAsync("SV001")).ReturnsAsync(true);
        var service = new CsvStudentService(repository.Object);
        var student = new CsvStudentRecord { StudentId = "SV001", FullName = "Test", Email = "test@sims.edu", Major = "CS", GPA = 3.2m };

        var added = await service.AddAsync(student);

        Assert.False(added);
        repository.Verify(x => x.AddAsync(It.IsAny<CsvStudentRecord>()), Times.Never);
    }

    [Fact]
    public async Task Unit_Add_ValidRecordCallsRepository()
    {
        var repository = new Mock<ICsvStudentRepository>();
        repository.Setup(x => x.ExistsAsync("SV002")).ReturnsAsync(false);
        repository.Setup(x => x.AddAsync(It.IsAny<CsvStudentRecord>())).Returns(Task.CompletedTask);
        var service = new CsvStudentService(repository.Object);
        var student = new CsvStudentRecord { StudentId = "SV002", FullName = "Test", Email = "test@sims.edu", Major = "CS", GPA = 3.2m };

        var added = await service.AddAsync(student);

        Assert.True(added);
        repository.Verify(x => x.AddAsync(student), Times.Once);
    }

    [Fact]
    public async Task Integration_ReadsTenThousandRowsAndFindsByDictionaryKey()
    {
        var path = CreateTempCsv(10_000);
        try
        {
            var repository = new CsvStudentRepository(path);

            var all = await repository.GetAllAsync();
            var record = await repository.GetByIdAsync("SV09999");

            Assert.Equal(10_000, all.Count);
            Assert.NotNull(record);
            Assert.Equal("SV09999", record!.StudentId);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Integration_BlocksDuplicateStudentId()
    {
        var path = CreateTempCsv(3);
        try
        {
            var repository = new CsvStudentRepository(path);
            await Assert.ThrowsAsync<InvalidOperationException>(() => repository.AddAsync(new CsvStudentRecord
            {
                StudentId = "SV00002", FullName = "Duplicate", Email = "dup@sims.edu", Major = "CS", GPA = 3.0m
            }));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Integration_SkipsMalformedRowsSafely()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sims-malformed-{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(path,
            "StudentId,FullName,Email,Major,GPA\n" +
            "SV001,Good Student,good@sims.edu,CS,3.50\n" +
            "BAD,Missing GPA,missing@sims.edu,CS,not-a-number\n" +
            "too,few,columns\n" +
            "SV002,Another Student,another@sims.edu,IS,3.75\n");
        try
        {
            var repository = new CsvStudentRepository(path);

            var all = await repository.GetAllAsync();

            Assert.Equal(2, all.Count);
            Assert.NotNull(await repository.GetByIdAsync("SV001"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Integration_ExportCreatesCsvWithHeader()
    {
        var path = CreateTempCsv(2);
        try
        {
            var repository = new CsvStudentRepository(path);

            var bytes = await repository.ExportToCsvBytesAsync();
            var text = System.Text.Encoding.UTF8.GetString(bytes);

            Assert.StartsWith("StudentId,FullName,Email,Major,GPA", text);
            Assert.Contains("SV00001", text);
        }
        finally { File.Delete(path); }
    }

    private static string CreateTempCsv(int count)
    {
        var path = Path.Combine(Path.GetTempPath(), $"sims-csv-{Guid.NewGuid():N}.csv");
        using var writer = new StreamWriter(path, false, System.Text.Encoding.UTF8);
        writer.WriteLine("StudentId,FullName,Email,Major,GPA");
        for (var i = 1; i <= count; i++)
            writer.WriteLine($"SV{i:00000},Student {i},student{i}@sims.edu,Computer Science,{(2.5m + i % 15 / 10m):0.00}");
        return path;
    }
}
