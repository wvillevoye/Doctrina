using Doctrina.Modules.Academic.Application;
using Microsoft.EntityFrameworkCore;

namespace Doctrina.Modules.Academic.Tests;

// Spec academic-admin, requirement "Beheerders kunnen een cursus aanmaken" (the service behind the form).
public sealed class BeheerdersKunnenEenCursusAanmaken
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AcademicType Courses => AcademicTypes.Find("courses")!;

    [Fact]
    public async Task CursusAanmaken()
    {
        await using var db = await AcademicDatabase.CreateAsync(Ct);
        await using var context = db.CreateContext();

        var result = await Courses.CreateAsync(context, "Doctrina", Fields.Course("C100", "Statistics"), Ct);

        Assert.Equal(UpsertOutcome.Created, result.Value);
        var course = Assert.Single(await context.Courses.AsNoTracking().ToListAsync(Ct));
        Assert.Equal(("Statistics", "Doctrina"), (course.Name, course.Source));
    }

    [Fact]
    public async Task OngeldigeInvoer()
    {
        await using var db = await AcademicDatabase.CreateAsync(Ct);
        await using var context = db.CreateContext();

        var result = await Courses.CreateAsync(context, "Doctrina", Fields.Course("C100", ""), Ct);

        Assert.True(result.IsFailure);
        Assert.Contains("name", result.Error!.Details!.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Empty(await context.Courses.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task DubbelCourseId()
    {
        await using var db = await AcademicDatabase.CreateAsync(Ct);
        await using var context = db.CreateContext();
        await Courses.CreateAsync(context, "Doctrina", Fields.Course("C100", "Statistics"), Ct);

        var result = await Courses.CreateAsync(context, "Doctrina", Fields.Course("C100", "Other name"), Ct);

        Assert.Equal(Courses.DuplicateExternalIdCode, result.Error!.Code);
        Assert.Equal("Statistics", Assert.Single(await context.Courses.AsNoTracking().ToListAsync(Ct)).Name);
    }
}
