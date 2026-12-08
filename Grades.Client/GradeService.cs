using System.Globalization;
using System.Text;

namespace Grades
{
    public record GradeResponse(string WeightedGrade, string RegularGrade, AverageCalculations Calculations);
    public record AverageCalculations(string WeightedAverageCalculation, string AvegrageCalculation);
    public enum GradeAssessmentStatus { Empty, Incomplete, Complete, Invalid }
    public record GradeAssessmentResult(GradeAssessmentStatus Status, GradeResponse? Grade, int CompletedItems, int TotalItems, int IncludedWeight);

    public class GradeInputModel
    {
        public string Label { get; }
        public int Percentage { get; }
        public Guid Id { get; set; }
        
        [CustomNumberValidation]
        public string Rating { get; set; } = "";

        /// <summary>Transient child inputs; a non-empty list makes this a split item.</summary>
        public List<GradeInputModel>? SubItems { get; set; }

        public GradeInputModel(string label, int percentage)
        {
            Label = label;
            Percentage = percentage;
        }
    }

    public record ValidateResult(bool IsSuccess, string? ErrorText);

    public interface IGradeService
    {
        public GradingIssue GetNew();
        public ValidateResult ValidateCollection(List<GradingIssue> gradingIssues);

        public GradeResponse GetGrade(List<GradeInputModel> grades);
        public decimal? GetCalculatedParentGrade(GradeInputModel item);
        public GradeAssessmentResult GetAssessmentResult(List<GradeInputModel> grades);
    }

    public class GradeService : IGradeService
    {
        private readonly IGuidService _guidService;
        private readonly IAverageCalculator _averageCalculator = new AverageCalculator();

        public GradeService(IGuidService guidService) 
        {
            _guidService = guidService;
        }

        public GradingIssue GetNew()
        {
            return new GradingIssue()
            {
                Id = _guidService.GetGuid(),
            };
        }

        public ValidateResult ValidateCollection(List<GradingIssue> gradingIssues)
        {
            // Has to be at least 3
            if (gradingIssues.Count < 3)
            {
                return new ValidateResult(false, "Lisää enemmän arvosanatyyppejä");
            }

            // Sum of percentages 100
            bool isValidPercentageSum = gradingIssues.Sum(x => x.Percentage) == 100;

            if (!isValidPercentageSum)
            {
                return new ValidateResult(false, "Painokertoimet tulee olla yhteensä 100");
            }
            return new ValidateResult(true, null);
            
        }

        private bool IsTotalPercetageAHundred(IEnumerable<int> percerages) => percerages.Sum() == 100;
        
        private (decimal, decimal, AverageCalculations) CalculateWeightedAverage(List<GradeInputModel> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("The list of items is null or empty.");
            }

            var calculatedItems = items.Select(item => new
            {
                item.Percentage,
                Value = GetItemGrade(item)
            }).ToList();

            var weightedResult = _averageCalculator.CalculateWeightedAverage(calculatedItems.Select(x => new AverageCalculationParameters()
            {
                Value = x.Value,
                Weight = x.Percentage,
            })
                .ToList());

            var regularResult = _averageCalculator.CalculateAverage(calculatedItems.Select(x => new AverageCalculationParameters()
            {
                Value = x.Value,
            })
               .ToList());

            var roundedAverage = RoundWeightedAverage(weightedResult.AverageResult, 0.25m);
            var roundedRegularAverage = RoundWeightedAverage(regularResult.AverageResult, 0.25m);
            return (roundedAverage, roundedRegularAverage, new AverageCalculations(weightedResult.CalculationProcess, regularResult.CalculationProcess));
        }

        private decimal GetItemGrade(GradeInputModel item)
        {
            if (item.SubItems is not { Count: > 0 }) return GradeParser.Parse(item.Rating);
            return GetCalculatedParentGrade(item) ?? throw new InvalidOperationException($"Split grading item '{item.Label}' has no completed sub-item grades.");
        }

        public decimal? GetCalculatedParentGrade(GradeInputModel item)
        {
            if (item.SubItems is not { Count: > 0 }) return null;
            var completedGrades = item.SubItems
                .Where(subItem => !string.IsNullOrWhiteSpace(subItem.Rating))
                .Select(subItem => ParseAndValidate(subItem.Rating))
                .ToList();
            if (completedGrades.Count == 0) return null;
            return _averageCalculator.CalculateAverage(completedGrades.Select(value => new AverageCalculationParameters { Value = value }).ToList()).AverageResult;
        }

        private static decimal ParseAndValidate(string rating) => GradeParser.Parse(rating);

        private static decimal RoundWeightedAverage(decimal weightedAverage, decimal precision)
        {
            return Math.Ceiling(weightedAverage / precision) * precision;
        }

        public GradeResponse GetGrade(List<GradeInputModel> grades)
        {
            var average = CalculateWeightedAverage(grades);
            string weightedGrade = ConvertToLetterFormat(average.Item1);
            string regularGrade = ConvertToLetterFormat(average.Item2);
            return new GradeResponse(weightedGrade, regularGrade, average.Item3);
        }

        public GradeAssessmentResult GetAssessmentResult(List<GradeInputModel> grades)
        {
            var completed = 0;
            var included = new List<(int Weight, decimal Value)>();
            foreach (var item in grades)
            {
                if (item.SubItems is { Count: > 0 })
                {
                    var nonEmpty = item.SubItems.Where(child => !string.IsNullOrWhiteSpace(child.Rating)).ToList();
                    var childGrades = nonEmpty.Select(child => GradeParser.Parse(child.Rating)).ToList();
                    if (childGrades.Count > 0)
                    {
                        var parent = _averageCalculator.CalculateAverage(childGrades.Select(value => new AverageCalculationParameters { Value = value }).ToList()).AverageResult;
                        included.Add((item.Percentage, parent));
                    }
                    if (childGrades.Count == item.SubItems.Count) completed++;
                }
                else if (!string.IsNullOrWhiteSpace(item.Rating))
                {
                    included.Add((item.Percentage, GradeParser.Parse(item.Rating)));
                    completed++;
                }
            }

            if (included.Count == 0)
                return new GradeAssessmentResult(GradeAssessmentStatus.Empty, null, 0, grades.Count, 0);

            var weighted = _averageCalculator.CalculateWeightedAverage(included.Select(x => new AverageCalculationParameters { Value = x.Value, Weight = x.Weight }).ToList());
            var regular = _averageCalculator.CalculateAverage(included.Select(x => new AverageCalculationParameters { Value = x.Value }).ToList());
            var response = new GradeResponse(ConvertToLetterFormat(RoundWeightedAverage(weighted.AverageResult, 0.25m)), ConvertToLetterFormat(RoundWeightedAverage(regular.AverageResult, 0.25m)), new AverageCalculations(weighted.CalculationProcess, regular.CalculationProcess));
            var isComplete = completed == grades.Count;
            return new GradeAssessmentResult(isComplete ? GradeAssessmentStatus.Complete : GradeAssessmentStatus.Incomplete, response, completed, grades.Count, included.Sum(x => x.Weight));
        }

        static string ConvertToLetterFormat(decimal roundedWeightedAverage)
        {
            // Extract the decimal part
            var firstPart = (int)roundedWeightedAverage;
            decimal decimalPart = roundedWeightedAverage % 1;

            // Check the decimal part and convert to letters
            string letterPart = "";
            if (decimalPart == 0.25m)
            {
                letterPart = "+";
            }
            else if (decimalPart == 0.50m)
            {
                letterPart = " ½";
            }
            else if (decimalPart == 0.75m)
            {
                firstPart = (int)roundedWeightedAverage + 1;
                letterPart = "-";
            }

            // Convert to string and concatenate with the integer part
            string result = (firstPart).ToString() + letterPart;
            return result;
        }
    }
}
