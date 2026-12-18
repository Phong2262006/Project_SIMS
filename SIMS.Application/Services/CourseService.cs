using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
    {
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var depts = await _unitOfWork.Repository<Department>().GetAllAsync();
        
        return courses.Select(c => new CourseDto
        {
            Id = c.Id,
            Code = c.Code,
            Title = c.Title,
            Credits = c.Credits,
            DepartmentName = depts.FirstOrDefault(d => d.Id == c.DepartmentId)?.Name ?? "N/A",
            AssignedFacultyName = c.AssignedFacultyId != null ? "Assigned" : "Unassigned"
        });
    }

    public async Task<Course?> GetCourseByIdAsync(Guid id)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(id);
    }

    public async Task<bool> CreateCourseAsync(CreateCourseDto dto)
    {
        var course = new Course
        {
            Code = dto.Code,
            Title = dto.Title,
            Description = dto.Description,
            Credits = dto.Credits,
            DepartmentId = dto.DepartmentId,
            AssignedFacultyId = dto.AssignedFacultyId,
            PrerequisiteCourseId = dto.PrerequisiteCourseId
        };

        await _unitOfWork.Repository<Course>().AddAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateCourseAsync(UpdateCourseDto dto)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.Id);
        if (course == null) return false;

        course.Title = dto.Title;
        course.Description = dto.Description;
        course.Credits = dto.Credits;
        course.DepartmentId = dto.DepartmentId;
        course.AssignedFacultyId = dto.AssignedFacultyId;
        course.PrerequisiteCourseId = dto.PrerequisiteCourseId;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null) return false;

        _unitOfWork.Repository<Course>().Remove(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return await _unitOfWork.Repository<Department>().GetAllAsync();
    }

    public async Task<IEnumerable<Faculty>> GetFacultiesAsync()
    {
        return await _unitOfWork.Repository<Faculty>().GetAllAsync();
    }

    public async Task<CourseAssignmentPageDto> GetCourseAssignmentPageAsync()
    {
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync()).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToDictionary(s => s.Id);
        var studentsById = students.ToDictionary(s => s.Id);
        var coursesById = courses.ToDictionary(c => c.Id);

        return new CourseAssignmentPageDto
        {
            Students = students.Select(student =>
            {
                var name = users.TryGetValue(student.UserId, out var user)
                    ? $"{user.FirstName} {user.LastName}".Trim()
                    : "Name unavailable";
                var department = departments.TryGetValue(student.DepartmentId, out var dept) ? dept.Name : "Unknown Programme";
                return new StudentCourseOptionDto
                {
                    Id = student.Id,
                    Label = $"{student.StudentId} - {name} (Programme: {department})"
                };
            }).OrderBy(option => option.Label),
            Courses = courses.Select(course =>
            {
                var department = departments.TryGetValue(course.DepartmentId, out var dept) ? dept.Name : "Unknown Programme";
                return new StudentCourseOptionDto
                {
                    Id = course.Id,
                    Label = $"{course.Code} - {course.Title} (Programme: {department})"
                };
            }).OrderBy(option => option.Label),
            Enrollments = enrollments
                .Where(enrollment => studentsById.ContainsKey(enrollment.StudentId) && coursesById.ContainsKey(enrollment.CourseId))
                .Select(enrollment =>
                {
                    var student = studentsById[enrollment.StudentId];
                    var course = coursesById[enrollment.CourseId];
                    var studentName = users.TryGetValue(student.UserId, out var user)
                        ? $"{user.FirstName} {user.LastName}".Trim()
                        : "Name unavailable";
                    return new CourseEnrollmentRowDto
                    {
                        StudentId = student.StudentId,
                        StudentName = studentName,
                        CourseCode = course.Code,
                        CourseTitle = course.Title,
                        DepartmentName = departments.TryGetValue(course.DepartmentId, out var dept) ? dept.Name : "Unknown Programme",
                        SemesterName = semesters.TryGetValue(enrollment.SemesterId, out var semester) ? semester.Name : "Unknown Semester"
                    };
                })
                .OrderBy(row => row.StudentId)
                .ThenBy(row => row.CourseCode)
                .ToList()
        };
    }

    public async Task<CourseAssignmentResultDto> AssignStudentToCourseAsync(CourseAssignmentDto assignment)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(assignment.StudentId);
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(assignment.CourseId);
        if (student == null || course == null)
        {
            return new CourseAssignmentResultDto { Message = "Assignment failed: Student or course could not be found." };
        }

        var existingEnrollment = await _unitOfWork.Repository<Enrollment>()
            .FindAsync(enrollment => enrollment.StudentId == student.Id && enrollment.CourseId == course.Id);
        if (existingEnrollment.Any())
        {
            return new CourseAssignmentResultDto
            {
                Message = "Assignment failed: Student is already enrolled in this course."
            };
        }

        if (student.DepartmentId != course.DepartmentId)
        {
            return new CourseAssignmentResultDto
            {
                Message = "Assignment rejected: Selected course does not belong to the student's Academic Programme."
            };
        }

        var activeSemester = (await _unitOfWork.Repository<Semester>().GetAllAsync()).FirstOrDefault(semester => semester.IsActive);
        if (activeSemester == null)
        {
            return new CourseAssignmentResultDto { Message = "Assignment failed: No active semester is available." };
        }

        await _unitOfWork.Repository<Enrollment>().AddAsync(new Enrollment
        {
            StudentId = student.Id,
            CourseId = course.Id,
            SemesterId = activeSemester.Id,
            EnrollmentDate = DateTime.UtcNow
        });
        await _unitOfWork.CompleteAsync();

        return new CourseAssignmentResultDto
        {
            Succeeded = true,
            Message = "Course assigned successfully to student based on Academic Programme."
        };
    }
}
