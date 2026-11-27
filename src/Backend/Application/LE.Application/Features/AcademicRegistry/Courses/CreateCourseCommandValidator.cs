using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

namespace LE.Application.Features.AcademicRegistry.Courses;

public sealed class CreateCourseCommandValidator : AbstractValidator<CreateCourseCommand>
{
    public CreateCourseCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CourseRequestValidator());
    }
}
