using Blazored.LocalStorage;
using Moq;

namespace Grades.Tests;

[TestFixture]
public class LegacyStorageCompatibilityTests
{
    private const string StorageKey = "grades.app.storage";

    [Test]
    public async Task LoadsPreHierarchyPayloadWithoutChangingLegacyValuesOrStorage()
    {
        var fixturePath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "legacy-grading-configurations.json");
        var legacyJson = await File.ReadAllTextAsync(fixturePath);
        var localStorage = new Mock<ILocalStorageService>(MockBehavior.Strict);
        localStorage
            .Setup(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(legacyJson);

        var issues = await new StorageService(localStorage.Object).GetGradingIssues();

        Assert.That(issues, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(issues[0], Is.EqualTo(new GradingIssue { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Name = "Matematiikka", Percentage = 50, Locked = true }));
            Assert.That(issues[1], Is.EqualTo(new GradingIssue { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), Name = "Fysiikka", Percentage = 30, Locked = false }));
            Assert.That(issues[2], Is.EqualTo(new GradingIssue { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), Name = "Kemian koe", Percentage = 20, Locked = true }));
            Assert.That(issues.All(issue => issue.SubItems is null && issue.Mode == GradingIssueMode.Single), Is.True);
        });

        localStorage.Verify(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>()), Times.Once);
        localStorage.VerifyNoOtherCalls();
    }

    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Matematiikka\",\"Percentage\":50,\"Locked\":true}")]
    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Matematiikka\",\"Percentage\":50,\"Locked\":true,\"SubItems\":null}")]
    [TestCase("{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Matematiikka\",\"Percentage\":50,\"Locked\":true,\"SubItems\":[]}")]
    public async Task LoadingMissingNullOrEmptyChildrenIsSafe(string json)
    {
        var localStorage = new Mock<ILocalStorageService>(MockBehavior.Strict);
        localStorage.Setup(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>())).ReturnsAsync($"[{json}]");

        var issues = await new StorageService(localStorage.Object).GetGradingIssues();

        Assert.That(issues, Has.Count.EqualTo(1));
        Assert.That(issues[0].Mode, Is.EqualTo(GradingIssueMode.Single));
        Assert.That(issues[0].HasValidSplit, Is.False);
        localStorage.Verify(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>()), Times.Once);
        localStorage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task ExistingEmptyConfigurationLoadsAndDoesNotMutateStorage()
    {
        var fixturePath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "legacy-empty-grading-configurations.json");
        var localStorage = new Mock<ILocalStorageService>(MockBehavior.Strict);
        localStorage.Setup(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(await File.ReadAllTextAsync(fixturePath));

        var issues = await new StorageService(localStorage.Object).GetGradingIssues();

        Assert.That(issues, Is.Empty);
        localStorage.Verify(storage => storage.GetItemAsStringAsync(StorageKey, It.IsAny<CancellationToken>()), Times.Once);
        localStorage.VerifyNoOtherCalls();
    }
}
