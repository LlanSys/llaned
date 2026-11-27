using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Features.AcademicRegistry.Offerings.Events;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Programmes.Enums;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.Domain.Features.AcademicRegistry.Students.Events;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;

namespace LE.Tests.Unit.Features.AcademicRegistry;

public sealed class AcademicEntityInvariantTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TermsActivateOnceWithoutOverlapAndBecomeReadOnlyWhenClosed()
    {
        var term = AcademicTerm.Create("2026/27 Semester 1", TermKind.Semester, new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 20));

        Assert.Equal(TermStatus.Planned, term.Status);
        Assert.Throws<AcademicRuleException>(() => term.Activate(overlapsAnotherActiveTerm: true));
        Assert.Throws<AcademicRuleException>(() => term.Close());
        term.Activate(overlapsAnotherActiveTerm: false);
        Assert.Throws<AcademicRuleException>(() => term.Activate(overlapsAnotherActiveTerm: false));
        term.Close();
        Assert.Equal(TermStatus.Closed, term.Status);
        Assert.Throws<AcademicRuleException>(() => term.Update("Renamed", TermKind.Semester, term.StartsOn, term.EndsOn));
        Assert.Throws<AcademicRuleException>(() =>
            AcademicTerm.Create("Backwards", TermKind.Term, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 1)));
    }

    [Fact]
    public void TermOverlapIsInclusiveOfBoundaryDays()
    {
        var term = AcademicTerm.Create("T1", TermKind.Trimester, new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 30));

        Assert.True(term.Overlaps(new DateOnly(2026, 4, 30), new DateOnly(2026, 8, 1)));
        Assert.False(term.Overlaps(new DateOnly(2026, 5, 1), new DateOnly(2026, 8, 1)));
    }

    [Fact]
    public void OfferingsNeedALeadLecturerToActivateAndKeepOneWhileActive()
    {
        var offering = CourseOffering.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), " b ");

        Assert.Equal("B", offering.GroupCode);
        Assert.Equal("A", CourseOffering.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), null).GroupCode);
        offering.AssignLecturer("user-1", LecturerRole.Assistant, Now);
        Assert.Throws<AcademicRuleException>(offering.Activate);
        offering.AssignLecturer("user-1", LecturerRole.Lead, Now);
        Assert.Single(offering.Lecturers);
        offering.Activate();
        Assert.Equal(OfferingStatus.Active, offering.Status);
        Assert.Throws<AcademicRuleException>(() => offering.UnassignLecturer("user-1"));
        Assert.Throws<AcademicRuleException>(() => offering.AssignLecturer("user-1", LecturerRole.Moderator, Now));
        offering.AssignLecturer("user-2", LecturerRole.Lead, Now);
        offering.UnassignLecturer("user-1");
        Assert.Equal(2, offering.DomainEvents.OfType<LecturerAssignedEvent>().Count(item => item.UserId == "user-1"));
        offering.Close();
        Assert.Throws<AcademicRuleException>(() => offering.AssignLecturer("user-3", LecturerRole.Assistant, Now));
    }

    [Fact]
    public void EnrollmentsWithdrawOnceAndCanBeReinstated()
    {
        var enrollment = Enrollment.Create(Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.False(enrollment.Reinstate());
        enrollment.Withdraw();
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Throws<AcademicRuleException>(enrollment.Withdraw);
        Assert.True(enrollment.Reinstate());
        Assert.Throws<AcademicRuleException>(() => Enrollment.Create(Guid.Empty, Guid.CreateVersion7()));
    }

    [Fact]
    public void StructureRecordsValidateTheirFields()
    {
        Assert.Throws<AcademicRuleException>(() => Programme.Create(Guid.CreateVersion7(), "BSC", "Degree", ProgrammeLevel.Degree, 0));
        Assert.Throws<AcademicRuleException>(() => Programme.Create(Guid.Empty, "BSC", "Degree", ProgrammeLevel.Degree, 8));
        Assert.Throws<AcademicRuleException>(() => Programme.Create(Guid.CreateVersion7(), "BSC", "Degree", (ProgrammeLevel)99, 8));
        Assert.Throws<AcademicRuleException>(() => Course.Create(Guid.CreateVersion7(), "CSC 301", "Algorithms", 61));
        Assert.Throws<AcademicRuleException>(() => Course.Create(Guid.CreateVersion7(), "CSC 301", " ", 3));
    }

    [Fact]
    public void StudentDetailUpdatesReportWhetherAnythingChanged()
    {
        var student = Student.Create("REG/1", "Jane Doe", null, null);

        Assert.False(student.UpdateDetails("Jane Doe", null, null));
        Assert.True(student.UpdateDetails("Jane W. Doe", null, null));
    }

    [Fact]
    public void RosterImportsRaiseAnEventWithTheirCounts()
    {
        var offeringId = Guid.CreateVersion7();
        var import = RosterImport.Record(offeringId, @"C:\fakepath\roster.csv", "actor", new RosterImportCounts(3, 2, 1, 2, 1, 0), "{}", Now);

        Assert.Equal("roster.csv", import.FileName);
        var raised = Assert.IsType<RosterImportedEvent>(Assert.Single(import.DomainEvents));
        Assert.Equal((offeringId, 2, 1, 2), (raised.OfferingId, raised.Created, raised.Updated, raised.Enrolled));
    }

    [Theory]
    [InlineData(@"C:\fakepath\roster.csv", "roster.csv")]
    [InlineData("/home/clerk/uploads/roster.csv", "roster.csv")]
    [InlineData(@"folder/sub\class list.csv", "class list.csv")]
    [InlineData("  roster.csv  ", "roster.csv")]
    [InlineData(@"C:\fakepath\", "roster.csv")]
    [InlineData(null, "roster.csv")]
    [InlineData("   ", "roster.csv")]
    public void RosterImportFileNamesKeepOnlyTheNameOnEveryPlatform(string? uploaded, string expected)
    {
        Assert.Equal(expected, RosterImport.NormalizeFileName(uploaded));
    }
}
