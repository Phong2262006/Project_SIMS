using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Tests;

public sealed class CourseAssignmentTests
{
    [Fact]
    public async Task AssignStudentToCourse_WithMatchingAcademicProgramme_SavesEnrollment()
    {
        var student = new Student { Id = Guid.NewGuid(), DepartmentId = Guid.NewGuid() };
        var course = new Course { Id = Guid.NewGuid(), DepartmentId = student.DepartmentId };
        var semester = new Semester { Id = Guid.NewGuid(), IsActive = true };
        var (service, unitOfWork, enrollmentRepository) = CreateService(student, course, semester);

        var result = await service.AssignStudentToCourseAsync(new CourseAssignmentDto
        {
            StudentId = student.Id,
            CourseId = course.Id
        });

        Assert.True(result.Succeeded);
        Assert.Equal("Course assigned successfully to student based on Academic Programme.", result.Message);
        enrollmentRepository.Verify(repository => repository.AddAsync(It.Is<Enrollment>(enrollment =>
            enrollment.StudentId == student.Id &&
            enrollment.CourseId == course.Id &&
            enrollment.SemesterId == semester.Id)), Times.Once);
        unitOfWork.Verify(work => work.CompleteAsync(), Times.Once);
    }

    [Fact]
    public async Task AssignStudentToCourse_WithDifferentAcademicProgramme_RejectsWithoutSaving()
    {
        var student = new Student { Id = Guid.NewGuid(), DepartmentId = Guid.NewGuid() };
        var course = new Course { Id = Guid.NewGuid(), DepartmentId = Guid.NewGuid() };
        var semester = new Semester { Id = Guid.NewGuid(), IsActive = true };
        var (service, unitOfWork, enrollmentRepository) = CreateService(student, course, semester);

        var result = await service.AssignStudentToCourseAsync(new CourseAssignmentDto
        {
            StudentId = student.Id,
            CourseId = course.Id
        });

        Assert.False(result.Succeeded);
        Assert.Equal("Assignment rejected: Selected course does not belong to the student's Academic Programme.", result.Message);
        enrollmentRepository.Verify(repository => repository.AddAsync(It.IsAny<Enrollment>()), Times.Never);
        unitOfWork.Verify(work => work.CompleteAsync(), Times.Never);
    }

    private static (CourseService Service, Mock<IUnitOfWork> UnitOfWork, Mock<IGenericRepository<Enrollment>> EnrollmentRepository)
        CreateService(Student student, Course course, Semester semester)
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var studentRepository = new Mock<IGenericRepository<Student>>();
        var courseRepository = new Mock<IGenericRepository<Course>>();
        var enrollmentRepository = new Mock<IGenericRepository<Enrollment>>();
        var semesterRepository = new Mock<IGenericRepository<Semester>>();

        studentRepository.Setup(repository => repository.GetByIdAsync(student.Id)).ReturnsAsync(student);
        courseRepository.Setup(repository => repository.GetByIdAsync(course.Id)).ReturnsAsync(course);
        enrollmentRepository
            .Setup(repository => repository.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Enrollment, bool>>>()))
            .ReturnsAsync(Enumerable.Empty<Enrollment>());
        semesterRepository.Setup(repository => repository.GetAllAsync()).ReturnsAsync(new[] { semester });
        enrollmentRepository.Setup(repository => repository.AddAsync(It.IsAny<Enrollment>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(work => work.Repository<Student>()).Returns(studentRepository.Object);
        unitOfWork.Setup(work => work.Repository<Course>()).Returns(courseRepository.Object);
        unitOfWork.Setup(work => work.Repository<Enrollment>()).Returns(enrollmentRepository.Object);
        unitOfWork.Setup(work => work.Repository<Semester>()).Returns(semesterRepository.Object);
        unitOfWork.Setup(work => work.CompleteAsync()).ReturnsAsync(1);

        return (new CourseService(unitOfWork.Object), unitOfWork, enrollmentRepository);
    }
}
