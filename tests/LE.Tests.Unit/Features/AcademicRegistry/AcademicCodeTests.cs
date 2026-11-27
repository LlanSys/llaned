using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Entities;

namespace LE.Tests.Unit.Features.AcademicRegistry;

public sealed class AcademicCodeTests
{
    [Theory]
    [InlineData(" csc 301 ", "CSC 301")]
    [InlineData("csc\t\t301", "CSC 301")]
    [InlineData("Bsc-Cs", "BSC-CS")]
    [InlineData("  reg/2026/001  ", "REG/2026/001")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void NormaliseTrimsCollapsesWhitespaceAndUppercases(string? value, string expected)
    {
        Assert.Equal(expected, AcademicCode.Normalize(value));
    }

    [Fact]
    public void RequiredCodesRejectBlankAndOverlongValues()
    {
        Assert.Throws<AcademicRuleException>(() => AcademicCode.Require(" ", "Course code"));
        Assert.Throws<AcademicRuleException>(() => AcademicCode.Require(new string('A', AcademicCode.MaxLength + 1), "Course code"));
        Assert.Equal("CSC 301", Course.Create(Guid.CreateVersion7(), "csc   301", "Algorithms", 3).Code);
    }

    [Fact]
    public void RegistrationNumbersAndEmailsAreNormalised()
    {
        var student = Student.Create(" reg / 1 ", " Jane Doe ", " Jane@Example.EDU ", null);

        Assert.Equal("REG / 1", student.RegistrationNumber);
        Assert.Equal("Jane Doe", student.FullName);
        Assert.Equal("jane@example.edu", student.Email);
        Assert.Throws<AcademicRuleException>(() => Student.Create("REG/2", "Name", "not-an-email", null));
        Assert.Throws<AcademicRuleException>(() => Student.Create(" ", "Name", null, null));
    }
}
