using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

namespace LE.Application.Features.AcademicRegistry.Courses;

public sealed class UpdateCourseCommandValidator : AbstractValidator<UpdateCourseCommand>
{
    public UpdateCourseCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new CourseRequestValidator());
    }
}
