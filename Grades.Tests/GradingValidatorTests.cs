using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Grades.Tests
{
    [TestFixture]
    internal class GradingValidatorTests
    {
        private CustomNumberValidationAttribute _validator;
        [SetUp]
        public void Setup()
        {
            _validator = new();
        }
        [TestCase("4")]
        [TestCase("4,25")]
        [TestCase("6")]
        [TestCase("6-")]
        [TestCase("6−")]
        [TestCase("6+")]
        [TestCase("6½")]
        [TestCase("6,5")]
        [TestCase("6,50")]
        [TestCase("6.5")]
        [TestCase("6.50")]
        [TestCase("6,25")]
        [TestCase("6.25")]
        [TestCase("6,75")]
        [TestCase("6.75")]
        [TestCase("7-")]
        [TestCase("10")]
        [TestCase("5,50")]
        [TestCase("5")]
        [TestCase("5,0")]
        [TestCase("9,75")]
        public void Validate_Success(string input)
        {
            var result = _validator.GetValidationResult(input, new ValidationContext(input));
            Assert.That(result, Is.EqualTo(ValidationResult.Success));
        }

        [TestCase("6", 6)]
        [TestCase("6-", 5.75)]
        [TestCase("6−", 5.75)]
        [TestCase("6+", 6.25)]
        [TestCase("6½", 6.5)]
        [TestCase("6,5", 6.5)]
        [TestCase("6,50", 6.5)]
        [TestCase("6.5", 6.5)]
        [TestCase("6.50", 6.5)]
        [TestCase("6,25", 6.25)]
        [TestCase("6.25", 6.25)]
        [TestCase("6,75", 6.75)]
        [TestCase("6.75", 6.75)]
        [TestCase("7-", 6.75)]
        public void GradeParser_ParsesEquivalentRepresentations(string input, decimal expected)
        {
            Assert.That(GradeParser.Parse(input), Is.EqualTo(expected));
            var model = new GradeInputModel("Single", 100) { Rating = input };
            var results = new List<ValidationResult>();
            Assert.That(Validator.TryValidateObject(model, new ValidationContext(model), results, true), Is.True);
        }

        [TestCase("4,26")]
        [TestCase("6,3")]
        [TestCase("6,55")]
        [TestCase("6,125")]
        [TestCase("4-")]
        [TestCase("10+")]
        [TestCase("abc")]
        [TestCase("6,,5")]
        [TestCase("6,5.0")]
        [TestCase("6.")]
        [TestCase(".5")]
        [TestCase("3")]
        [TestCase("10,25")]
        [TestCase("3,25")]
        [TestCase("3.50")]
        [TestCase("11,75")]
        [TestCase("4e0")]
        [TestCase(null)]
        [TestCase("")]
        public void Validate_Failure(object? input)
        {
            var result = _validator.IsValid(input);
            Assert.That(result, Is.EqualTo(false));
        }
    }
}
