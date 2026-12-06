using FluentAssertions;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Domain.UnitTests.Studies;

public sealed class StudyDomainTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 21, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Análisis de sangre", "analisis-de-sangre")]
    [InlineData("  Ecografía Abdominal  ", "ecografia-abdominal")]
    [InlineData("Orina", "orina")]
    public void StudyCategory_Create_GeneratesNormalizedSlug(string name, string expectedSlug)
    {
        Result<StudyCategory> result = StudyCategory.Create(Guid.NewGuid(), name);

        result.IsSuccess.Should().BeTrue();
        result.Value.Slug.Should().Be(expectedSlug);
        result.Value.Name.Should().Be(name.Trim());
    }

    [Fact]
    public void Study_Create_NormalizesAndDeduplicatesTags()
    {
        Result<Study> result = Study.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            appointmentId: null,
            studyDate: new DateOnly(2026, 11, 20),
            title: "  Perfil hormonal  ",
            notes: "  Ayuno 8hs  ",
            tags: ["  Cortisol ", "cortisol", " 17-OHP ", "", "  "],
            createdAt: FixedNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be("Perfil hormonal");
        result.Value.Notes.Should().Be("Ayuno 8hs");
        result.Value.Tags.Should().Equal("cortisol", "17-ohp");
    }
}
