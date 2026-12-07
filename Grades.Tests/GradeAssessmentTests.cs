namespace Grades.Tests;

public class GradeAssessmentTests
{
    private readonly IGradeService _service = new GradeService(new SequentialGuidService());

    [Test]
    public void NoGradesHasEmptyState()
    {
        var result = _service.GetAssessmentResult([new("A", 50), new("B", 50)]);
        Assert.That(result.Status, Is.EqualTo(GradeAssessmentStatus.Empty));
        Assert.That(result.Grade, Is.Null);
        Assert.That(result.IncludedWeight, Is.Zero);
    }

    [Test]
    public void PartialSinglesNormalizeCompletedWeightsAndCanBecomeComplete()
    {
        var items = new List<GradeInputModel> { new("A", 40) { Rating = "8,5" }, new("B", 60) };
        var preliminary = _service.GetAssessmentResult(items);
        Assert.That(preliminary.Status, Is.EqualTo(GradeAssessmentStatus.Incomplete));
        Assert.That(preliminary.Grade!.WeightedGrade, Is.EqualTo("8 ½"));
        Assert.That(preliminary.CompletedItems, Is.EqualTo(1));
        Assert.That(preliminary.IncludedWeight, Is.EqualTo(40));
        items[1].Rating = "6.5";
        Assert.That(_service.GetAssessmentResult(items).Status, Is.EqualTo(GradeAssessmentStatus.Complete));
    }

    [Test]
    public void PartialHierarchyUsesAvailableSubitemsButCountsWeightOnce()
    {
        var items = new List<GradeInputModel> { new("Split", 60) { SubItems = [new("one", 0) { Rating = "8" }, new("two", 0)] }, new("Single", 40) { Rating = "6" } };
        var result = _service.GetAssessmentResult(items);
        Assert.That(result.Status, Is.EqualTo(GradeAssessmentStatus.Incomplete));
        Assert.That(result.IncludedWeight, Is.EqualTo(100));
        Assert.That(result.CompletedItems, Is.EqualTo(1));
        Assert.That(result.Grade!.Calculations.WeightedAverageCalculation, Does.Contain("8 * 60"));
        items[0].SubItems![1].Rating = "10";
        Assert.That(_service.GetAssessmentResult(items).Status, Is.EqualTo(GradeAssessmentStatus.Complete));
    }

    [Test]
    public void InvalidInputThrowsInsteadOfReturningMisleadingResultAndRemovalRecalculates()
    {
        var items = new List<GradeInputModel> { new("A", 40) { Rating = "8" }, new("B", 60) };
        items[1].Rating = "99";
        Assert.Throws<ArgumentException>(() => _service.GetAssessmentResult(items));
        items[1].Rating = "";
        Assert.That(_service.GetAssessmentResult(items).Grade!.WeightedGrade, Is.EqualTo("8"));
    }

    [Test]
    public void PartialWeightedResultUsesIndependentNormalizationAndExistingRounding()
    {
        var result = _service.GetAssessmentResult([new("A", 20) { Rating = "7" }, new("B", 30) { Rating = "8" }, new("C", 50)]);
        // (7 * 20 + 8 * 30) / (20 + 30) = 7.6, rounded upward to 7.75.
        Assert.That(result.Grade!.WeightedGrade, Is.EqualTo("8-"));
    }
}
