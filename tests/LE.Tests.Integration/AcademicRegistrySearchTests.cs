using LE.Application.Features.AcademicRegistry.Courses;
using LE.Application.Features.AcademicRegistry.Departments;
using LE.Application.Features.AcademicRegistry.Faculties;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.AcademicRegistry.Programmes;
using LE.Application.Features.AcademicRegistry.Terms;
using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Departments.Entities;
using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Programmes.Enums;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.AcademicRegistry;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.AcademicRegistry.Offerings.Repositories;
using LE.Persistence.Features.AcademicRegistry.Students.Repositories;
using LE.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace LE.Tests.Integration;

/// <summary>
/// Academic registry searches ignore case on every provider. PostgreSQL compares text case-sensitively, so these tests
/// run the real list handlers against it: "intro" must find "Introduction to Statistics", and codes match in any case.
/// </summary>
public abstract class AcademicRegistrySearchTests<TFixture> : IClassFixture<TFixture>, IAsyncLifetime where TFixture : DbFixture
{
    private readonly DbContextOptions<AcademicRegistryDBContext> _options;
    private readonly TestTenantProvider _tenant = new() { TenantId = Guid.CreateVersion7() };

    protected AcademicRegistrySearchTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        var builder = new DbContextOptionsBuilder<AcademicRegistryDBContext>();

        // <db:PostgreSql>
        if (fixture is PostgreSqlDbFixture)
        {
            builder.UseNpgsql(fixture.GetConnectionString());
        }
        // </db:PostgreSql>

        _options = builder.Options;
    }

    public async Task InitializeAsync()
    {
        await using var context = NewContext();
        await context.Database.EnsureCreatedAsync();
        var faculty = Faculty.Create("sci", "Faculty of Science");
        context.Faculties.Add(faculty);
        context.Faculties.Add(Faculty.Create("bus", "Business_School 100%"));
        var department = Department.Create(faculty.Id, "MAT", "Mathematics and Statistics", null);
        context.Departments.Add(department);
        context.Programmes.Add(Programme.Create(department.Id, "BSC-STA", "Bachelor of Science in Statistics", ProgrammeLevel.Degree, 8));
        var course = Course.Create(department.Id, "STA 101", "Introduction to Statistics", 3);
        context.Courses.Add(course);
        context.Courses.Add(Course.Create(department.Id, "MAT 201", "Linear Algebra", 3));
        var term = AcademicTerm.Create("Semester One 2027", TermKind.Semester, new DateOnly(2027, 1, 11), new DateOnly(2027, 5, 7));
        context.Terms.Add(term);
        context.CourseOfferings.Add(CourseOffering.Create(course.Id, term.Id, null));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData("science", "Faculty of Science")]
    [InlineData("SCIENCE", "Faculty of Science")]
    [InlineData(" Sci ", "Faculty of Science")]
    [InlineData("_school", "Business_School 100%")]
    [InlineData("100%", "Business_School 100%")]
    public async Task Faculty_search_ignores_case_and_matches_typed_wildcards_literally(string search, string expected)
    {
        await using var context = NewContext();
        var response = await new FacultyHandler(Unit(context)).Handle(new GetFacultiesQuery(1, 20, search), CancellationToken.None);

        Assert.True(response.IsSuccess, response.Message);
        Assert.Equal([expected], response.Data!.Items.Select(item => item.Name));
    }

    [Theory]
    [InlineData("s%e")]
    [InlineData("s_ience")]
    [InlineData("geography")]
    public async Task Faculty_search_finds_nothing_for_text_no_faculty_contains(string search)
    {
        await using var context = NewContext();
        var response = await new FacultyHandler(Unit(context)).Handle(new GetFacultiesQuery(1, 20, search), CancellationToken.None);

        Assert.True(response.IsSuccess, response.Message);
        Assert.Empty(response.Data!.Items);
    }

    [Theory]
    [InlineData("statistics")]
    [InlineData("sta 101")]
    [InlineData("INTRODUCTION")]
    public async Task Course_and_offering_searches_match_code_or_title_in_any_case(string search)
    {
        await using var context = NewContext();
        var unit = Unit(context);

        var courses = await new CourseHandler(unit).Handle(new GetCoursesQuery(1, 20, search, null), CancellationToken.None);
        var offerings = await new OfferingHandler(unit, Substitute.For<ISender>(), TimeProvider.System).Handle(new GetOfferingsQuery(1, 20, search, null), CancellationToken.None);

        Assert.True(courses.IsSuccess, courses.Message);
        Assert.Equal(["STA 101"], courses.Data!.Items.Select(item => item.Code));
        Assert.True(offerings.IsSuccess, offerings.Message);
        Assert.Equal(["STA 101"], offerings.Data!.Items.Select(item => item.CourseCode));
    }

    [Fact]
    public async Task Department_programme_and_term_searches_ignore_case()
    {
        await using var context = NewContext();
        var unit = Unit(context);

        var departments = await new DepartmentHandler(unit, Substitute.For<ISender>()).Handle(new GetDepartmentsQuery(1, 20, "mathematics", null), CancellationToken.None);
        var programmes = await new ProgrammeHandler(unit).Handle(new GetProgrammesQuery(1, 20, "bachelor OF science", null), CancellationToken.None);
        var terms = await new TermHandler(unit).Handle(new GetTermsQuery(1, 20, "semester one", null), CancellationToken.None);

        Assert.Equal(["Mathematics and Statistics"], departments.Data!.Items.Select(item => item.Name));
        Assert.Equal(["Bachelor of Science in Statistics"], programmes.Data!.Items.Select(item => item.Name));
        Assert.Equal(["Semester One 2027"], terms.Data!.Items.Select(item => item.Name));
    }

    private AcademicRegistryDBContext NewContext()
    {
        return new(_options, TimeProvider.System, _tenant, new TestActorProvider());
    }

    private static AcademicRegistryUnitOfWork Unit(AcademicRegistryDBContext context)
    {
        return new(
        context,
        new CourseOfferingRepository(context),
        new RosterRepository(context),
        Substitute.For<IPublisher>(),
        NullLogger<AcademicRegistryUnitOfWork>.Instance);
    }

    private sealed class TestTenantProvider : ICurrentTenantProvider
    {
        public Guid TenantId
        {
            get; set;
        }
    }

    private sealed class TestActorProvider : ICurrentActorProvider
    {
        public string ActorId => "AcademicRegistrySearchTests";
    }
}
