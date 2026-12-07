using Blazored.LocalStorage;
using Moq;
using System.Text.Json;

namespace Grades.Tests
{

    [TestFixture]
    internal class StorageServiceTests
    {
        private IStorageService _storageService;
        private Mock<ILocalStorageService> _storageServiceMock;
        private IGuidService _guidService;

        [SetUp]
        public void Setup()
        {
            _storageServiceMock = new Mock<ILocalStorageService>();
            _storageService = new StorageService(_storageServiceMock.Object);
            _guidService = new SequentialGuidService();
        }

        [Test]
        public void SerializeGradingIssue()
        {
            var issue = new GradingIssue()
            {
                Id = _guidService.GetGuid(),
                Name = "Maths",
                Percentage = 80,
                Locked = true,
            };

            string expected = "{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":80,\"Locked\":true}";

            var json = JsonSerializer.Serialize(issue);
            
            Assert.That(json, Is.EqualTo(expected));
        }

        [Test]
        public void DeserializeGradingIssue()
        {

            string json = "{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":80,\"Locked\":true}";

            GradingIssue? deserialized = JsonSerializer.Deserialize<GradingIssue>(json);

            var issue = new GradingIssue()
            {
                Id = _guidService.GetGuid(),
                Name = "Maths",
                Percentage = 80,
                Locked = true,
            };

            Assert.That(issue, Is.EqualTo(deserialized));
        }

        [Test]
        public void SerializeListOfGradingIssues()
        {
            List<GradingIssue> issues = new List<GradingIssue>
            {
                new GradingIssue()
                {
                    Id = _guidService.GetGuid(),
                    Name = "Maths",
                    Percentage = 30,
                    Locked = true,
                },
                new GradingIssue()
                {
                    Id = _guidService.GetGuid(),
                    Name = "Physics",
                    Percentage = 70,
                    Locked = true,
                }
            };

            string json = JsonSerializer.Serialize(issues);

            var expected = @"[{""Id"":""00000000-0000-0000-0000-000000000001"",""Name"":""Maths"",""Percentage"":30,""Locked"":true},{""Id"":""00000000-0000-0000-0000-000000000002"",""Name"":""Physics"",""Percentage"":70,""Locked"":true}]";

            Assert.That(expected, Is.EqualTo(json));
        }

        [Test]
        public async Task Load()
        {
            _storageServiceMock
                .Setup(x => x.GetItemAsStringAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(@"[{""Id"":""00000000-0000-0000-0000-000000000001"",""Name"":""Maths"",""Percentage"":30,""Locked"":true},{""Id"":""00000000-0000-0000-0000-000000000002"",""Name"":""Physics"",""Percentage"":70,""Locked"":true}]");

            var issues = await _storageService.GetGradingIssues();

            Assert.That(issues.Count == 2);
        }

        [Test]
        public async Task SaveAndReloadPreservesHierarchicalConfigurationAndEdits()
        {
            string? storedJson = null;
            _storageServiceMock
                .Setup(x => x.SetItemAsStringAsync("grades.app.storage", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, CancellationToken>((_, json, _) => storedJson = json)
                .Returns(ValueTask.CompletedTask);
            _storageServiceMock
                .Setup(x => x.GetItemAsStringAsync("grades.app.storage", It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask<string?>(storedJson));

            var parentId = Guid.NewGuid();
            var firstChildId = Guid.NewGuid();
            var secondChildId = Guid.NewGuid();
            var thirdChildId = Guid.NewGuid();
            var issues = new List<GradingIssue>
            {
                new()
                {
                    Id = parentId, Name = "Essay", Percentage = 65, Locked = true,
                    SubItems =
                    [
                        new() { Id = firstChildId, Description = "Draft" },
                        new() { Id = secondChildId, Description = "Review" }
                    ]
                },
                new() { Id = Guid.NewGuid(), Name = "Quiz", Percentage = 35 }
            };

            await _storageService.SaveGradingIssues(issues);
            var restored = await _storageService.GetGradingIssues();
            Assert.That(restored, Is.EqualTo(issues));
            Assert.That(restored[0].Percentage, Is.EqualTo(65));
            Assert.That(restored[0].Locked, Is.True);
            Assert.That(restored[0].SubItems!.Select(x => x.Id), Is.EqualTo(new[] { firstChildId, secondChildId }));

            // Edit a description, add and remove children, then persist and reload again.
            restored[0].SubItems![0].Description = "Revised draft";
            restored[0].SubItems!.RemoveAt(1);
            restored[0].SubItems!.Add(new GradingSubItem { Id = thirdChildId, Description = "Final" });
            await _storageService.SaveGradingIssues(restored);
            var edited = await _storageService.GetGradingIssues();
            Assert.That(edited[0].SubItems!.Select(x => (x.Id, x.Description)), Is.EqualTo(new[]
            {
                (firstChildId, "Revised draft"), (thirdChildId, "Final")
            }));

            // Converting split back to single by clearing children persists as single mode.
            edited[0].SubItems = null;
            await _storageService.SaveGradingIssues(edited);
            var single = await _storageService.GetGradingIssues();
            Assert.That(single[0].SubItems, Is.Null);
            Assert.That(single[0].Mode, Is.EqualTo(GradingIssueMode.Single));
            Assert.That(single[1], Is.EqualTo(issues[1]));
        }

        [Test]
        public async Task LegacyDataLoadsWithoutRewriteAndCanBeExplicitlySavedAgain()
        {
            const string legacyJson = "[{\"Id\":\"00000000-0000-0000-0000-000000000001\",\"Name\":\"Maths\",\"Percentage\":40,\"Locked\":false},{\"Id\":\"00000000-0000-0000-0000-000000000002\",\"Name\":\"History\",\"Percentage\":60,\"Locked\":true}]";
            string? storedJson = legacyJson;
            var saveCount = 0;
            _storageServiceMock
                .Setup(x => x.GetItemAsStringAsync("grades.app.storage", It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask<string?>(storedJson));
            _storageServiceMock
                .Setup(x => x.SetItemAsStringAsync("grades.app.storage", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, CancellationToken>((_, json, _) => { storedJson = json; saveCount++; })
                .Returns(ValueTask.CompletedTask);

            var legacy = await _storageService.GetGradingIssues();
            Assert.That(saveCount, Is.Zero);
            Assert.That(legacy.Select(x => x.Name), Is.EqualTo(new[] { "Maths", "History" }));

            await _storageService.SaveGradingIssues(legacy);
            var reloaded = await _storageService.GetGradingIssues();
            Assert.That(saveCount, Is.EqualTo(1));
            Assert.That(reloaded, Is.EqualTo(legacy));
            Assert.That(storedJson, Does.Contain("\"Id\""));
            Assert.That(storedJson, Does.Not.Contain("\"SubItems\""));
        }
    }
}
