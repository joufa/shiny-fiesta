
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Grades
{
    public class GradingIssue
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Kuvaus tarvitaan")]
        public string Name { get; set; } = "";

        [Range(1, 100, ErrorMessage = "Prosentin tulee olla 1-100")]
        public int Percentage { get; set; }
        public bool Locked { get; set; }

        /// <summary>
        /// Optional persisted child configuration. Null or empty means this is a single grading item.
        /// Child grades are transient and belong in grade input models, not here.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<GradingSubItem>? SubItems { get; set; }

        [JsonIgnore]
        public GradingIssueMode Mode => SubItems is { Count: > 0 }
            ? GradingIssueMode.Split
            : GradingIssueMode.Single;

        /// <summary>Whether the child configuration satisfies the minimum split size.</summary>
        [JsonIgnore]
        public bool HasValidSplit => SubItems is { Count: >= 2 };

        /// <summary>Derived relative percentage for each child; no child weights are persisted.</summary>
        [JsonIgnore]
        public decimal? EqualSubItemWeight => SubItems is { Count: > 0 }
            ? 100m / SubItems.Count
            : null;

        [JsonConstructor]
        public GradingIssue()
        {
            Name = "";
        }

        public override bool Equals(object? obj)
        {
            return obj is GradingIssue issue &&
                   Id.Equals(issue.Id) &&
                   Name == issue.Name &&
                   Percentage == issue.Percentage &&
                   Locked == issue.Locked &&
                   (SubItems ?? []).SequenceEqual(issue.SubItems ?? []);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Id);
            hash.Add(Name);
            hash.Add(Percentage);
            hash.Add(Locked);
            if (SubItems is not null)
            {
                foreach (var subItem in SubItems)
                    hash.Add(subItem);
            }
            return hash.ToHashCode();
        }

        public static bool operator ==(GradingIssue? left, GradingIssue? right)
        {
            return EqualityComparer<GradingIssue>.Default.Equals(left, right);
        }

        public static bool operator !=(GradingIssue? left, GradingIssue? right)
        {
            return !(left == right);
        }
    }

    public enum GradingIssueMode
    {
        Single,
        Split
    }

    /// <summary>Persisted configuration for one child of a split grading item.</summary>
    public class GradingSubItem
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Kuvaus tarvitaan")]
        public string Description { get; set; } = "";

        public override bool Equals(object? obj) => obj is GradingSubItem item && Id == item.Id && Description == item.Description;

        public override int GetHashCode() => HashCode.Combine(Id, Description);
    }
}
