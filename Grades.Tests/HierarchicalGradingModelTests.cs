using System.Text.Json;

namespace Grades.Tests;

[TestFixture]
public class HierarchicalGradingModelTests
{
    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":40,\"Locked\":false}")]
    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":40,\"Locked\":false,\"SubItems\":null}")]
    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":40,\"Locked\":false,\"SubItems\":[]}")]
    public void MissingNullOrEmptyChildrenDefaultToSingleMode(string json)
    {
        var item = JsonSerializer.Deserialize<GradingIssue>(json);

        Assert.That(item, Is.Not.Null);
        Assert.That(item!.Mode, Is.EqualTo(GradingIssueMode.Single));
        Assert.That(item.HasValidSplit, Is.False);
    }

    [Test]
    public void TwoOrMoreConfiguredChildrenRepresentSplitModeAndKeepParentWeight()
    {
        var item = new GradingIssue
        {
            Percentage = 35,
            SubItems =
            [
                new GradingSubItem { Id = Guid.NewGuid(), Description = "Written" },
                new GradingSubItem { Id = Guid.NewGuid(), Description = "Oral" }
            ]
        };

        Assert.That(item.Mode, Is.EqualTo(GradingIssueMode.Split));
        Assert.That(item.HasValidSplit, Is.True);
        Assert.That(item.Percentage, Is.EqualTo(35));
        Assert.That(item.EqualSubItemWeight, Is.EqualTo(50m));
        Assert.That(item.SubItems!.Select(x => x.Id).Distinct().Count(), Is.EqualTo(2));
        Assert.That(item.SubItems.All(x => x.Description.Length > 0), Is.True);
    }

    [Test]
    public void OneChildIsAnInvalidSplitRatherThanSingleMode()
    {
        var item = new GradingIssue { SubItems = [new GradingSubItem { Description = "Only child" }] };

        Assert.That(item.Mode, Is.EqualTo(GradingIssueMode.Split));
        Assert.That(item.HasValidSplit, Is.False);
        Assert.That(item.EqualSubItemWeight, Is.EqualTo(100m));
    }

    [Test]
    public void ChildGradesRemainTransientGradeInputValues()
    {
        var persisted = JsonSerializer.Serialize(new GradingIssue
        {
            Name = "Maths",
            Percentage = 40,
            SubItems = [new GradingSubItem { Id = Guid.NewGuid(), Description = "Written" }]
        });
        var input = new GradeInputModel("Written", 0) { Rating = "8,25" };

        Assert.That(persisted, Does.Not.Contain("Rating"));
        Assert.That(input.Rating, Is.EqualTo("8,25"));
    }

    [Test]
    public void ChildConfigurationParticipatesInGradingIssueEquality()
    {
        var id = Guid.NewGuid();
        var original = new GradingIssue { SubItems = [new GradingSubItem { Id = id, Description = "Written" }] };
        var clone = new GradingIssue { SubItems = [new GradingSubItem { Id = id, Description = "Written" }] };

        Assert.That(original, Is.EqualTo(clone));
        clone.SubItems![0].Description = "Oral";
        Assert.That(original, Is.Not.EqualTo(clone));
    }
}
