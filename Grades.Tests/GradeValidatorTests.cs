namespace Grades.Tests
{
    public class GradeServiceTests
    {
        private IGradeService _gradeService;

        [SetUp]
        public void Setup()
        {
            _gradeService = new GradeService(new SequentialGuidService());
        }

        [Test]
        public void Test2()
        {
            List<GradeInputModel> model = new List<GradeInputModel>()
            {
                new GradeInputModel("Eka", 40)
                {
                    Rating = "8,25",
                },
                new GradeInputModel("Toka", 60)
                {
                    Rating = "7",
                }
            };
            var xx = _gradeService.GetGrade(model);
        }

        [Test]
        public void GetGrade_UsesWeightedAndRegularAveragesBeforeQuarterRounding()
        {
            var result = _gradeService.GetGrade(new List<GradeInputModel>
            {
                new("Math", 40) { Rating = "8.25" },
                new("Science", 60) { Rating = "7" }
            });

            Assert.That(result.WeightedGrade, Is.EqualTo("7 ½"));
            Assert.That(result.RegularGrade, Is.EqualTo("8-"));
        }

        private static GradeInputModel Split(int percentage, params string[] ratings) => new("Split", percentage)
        {
            Rating = "10", // Must never contribute alongside child grades.
            SubItems = ratings.Select((rating, index) => new GradeInputModel($"Child {index + 1}", 0) { Rating = rating }).ToList()
        };

        [Test]
        public void SplitGrades_AreAveragedWithMissingValuesExcluded()
        {
            var service = new GradeService(new SequentialGuidService());
            var two = service.GetGrade([Split(100, "8", "9")]);
            var threeWithMissing = service.GetGrade([Split(100, "8", "9", "")]);
            var threeComplete = service.GetGrade([Split(100, "8", "9", "10")]);

            Assert.That(two.WeightedGrade, Is.EqualTo("8 ½"));
            Assert.That(threeWithMissing.WeightedGrade, Is.EqualTo("8 ½"));
            Assert.That(threeComplete.WeightedGrade, Is.EqualTo("9"));
        }

        [Test]
        public void CalculatedParentGrade_IsUnroundedAndUnavailableWhenAllChildrenAreBlank()
        {
            var service = new GradeService(new SequentialGuidService());
            var split = Split(60, "8", "9", "");

            Assert.That(service.GetCalculatedParentGrade(split), Is.EqualTo(8.5m));
            split.SubItems![0].Rating = "";
            split.SubItems[1].Rating = "";
            Assert.That(service.GetCalculatedParentGrade(split), Is.Null);
        }

        [Test]
        public void SplitGrades_OnlyOneCompletedChildUsesThatGrade()
        {
            var result = new GradeService(new SequentialGuidService()).GetGrade([Split(100, "", "7,5", "")]);
            Assert.That(result.WeightedGrade, Is.EqualTo("7 ½"));
        }

        [Test]
        public void SplitGrades_AllMissingOrInvalidChildFailsCalculation()
        {
            var service = new GradeService(new SequentialGuidService());
            Assert.Throws<InvalidOperationException>(() => service.GetGrade([Split(100, "", "")]));
            Assert.Throws<ArgumentException>(() => service.GetGrade([Split(100, "8", "11")]));
        }

        [Test]
        public void SplitGrades_PreserveParentWeightAndMixWithUnsplitItems()
        {
            var result = new GradeService(new SequentialGuidService()).GetGrade([
                Split(60, "8", "9"), new("Single", 40) { Rating = "7" }
            ]);

            // (8.5 * 60 + 7 * 40) / 100 = 7.9; upward quarter rounding gives 8.
            Assert.That(result.WeightedGrade, Is.EqualTo("8"));
            // Parent-level regular mean: (8.5 + 7) / 2 = 7.75, rounded upward to 8.
            Assert.That(result.RegularGrade, Is.EqualTo("8-"));
        }

        [Test]
        public void SplitGrades_DoNotRoundParentAverageBeforeFinalCalculation()
        {
            var result = new GradeService(new SequentialGuidService()).GetGrade([
                Split(100, "8", "8,25")
            ]);

            // Parent mean is 8.125; final quarter rounding is upward to 8.25.
            Assert.That(result.WeightedGrade, Is.EqualTo("8+"));
            Assert.That(result.Calculations.WeightedAverageCalculation, Does.Contain("8.125 * 100"));
        }

        [Test]
        public void LegacyUnsplitItemsKeepExistingBehavior()
        {
            var result = new GradeService(new SequentialGuidService()).GetGrade([
                new("A", 40) { Rating = "8,25" }, new("B", 60) { Rating = "7" }
            ]);

            Assert.That(result.WeightedGrade, Is.EqualTo("7 ½"));
            Assert.That(result.RegularGrade, Is.EqualTo("8-"));
        }

        [TestCase("6-")]
        [TestCase("6−")]
        [TestCase("6+")]
        [TestCase("6½")]
        [TestCase("6,5")]
        [TestCase("6.50")]
        [TestCase("6,25")]
        [TestCase("6.75")]
        [TestCase("7-")]
        public void SingleItemCalculations_AcceptSupportedNotation(string rating)
        {
            var result = new GradeService(new SequentialGuidService()).GetGrade([new("Only", 100) { Rating = rating }]);
            Assert.That(result.Calculations.WeightedAverageCalculation, Does.Contain(" * 100"));
        }

        [TestCase("6-")]
        [TestCase("6−")]
        [TestCase("6+")]
        [TestCase("6½")]
        [TestCase("6,5")]
        [TestCase("6.50")]
        [TestCase("6,25")]
        [TestCase("6.75")]
        [TestCase("7-")]
        public void HierarchicalSubItems_AcceptSupportedNotation(string rating)
        {
            var split = new GradeInputModel("Split", 100) { SubItems = [new("Child", 0) { Rating = rating }] };
            Assert.That(new GradeService(new SequentialGuidService()).GetCalculatedParentGrade(split),
                Is.EqualTo(GradeParser.Parse(rating)));
        }

        [Test]
        public void CalculatedParentAverageRetainsNonQuarterPrecision()
        {
            var split = new GradeInputModel("Split", 100)
            {
                SubItems = [new("A", 0) { Rating = "6" }, new("B", 0) { Rating = "6" }, new("C", 0) { Rating = "7" }]
            };
            var service = new GradeService(new SequentialGuidService());
            Assert.That(service.GetCalculatedParentGrade(split), Is.EqualTo(19m / 3m));
            var result = service.GetGrade([split]);
            Assert.That(result.Calculations.WeightedAverageCalculation, Does.Contain("6.3333333333333333333333333333 * 100"));
        }
    }
}
