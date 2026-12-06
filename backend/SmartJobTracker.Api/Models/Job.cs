using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace SmartJobTracker.Api.Models
{
    public enum JobStatus
    {
        Todo = 0,
        InProgress = 1,
        Completed = 2,
        Cancelled = 3,
        OnHold = 4
    }

    public enum JobPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }

    public enum JobCategory
    {
        Work = 0,
        Personal = 1,
        Home = 2,
        Health = 3,
        Finance = 4,
        Education = 5,
        Shopping = 6,
        Travel = 7,
        Maintenance = 8,
        Project = 9,
        Other = 10
    }

    public enum RecurrencePattern
    {
        None = 0,
        Daily = 1,
        Weekly = 2,
        Monthly = 3,
        Quarterly = 4,
        Yearly = 5,
        Weekdays = 6,
        Custom = 7
    }
    public class Job
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        public JobStatus Status { get; set; } = JobStatus.Todo;

        public JobPriority Priority { get; set; } = JobPriority.Medium;

        public JobCategory? Category { get; set; }

        public int? AssignedToUserId { get; set; }

        public DateTime? DueDate { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? CompletedDate { get; set; }

        [Range(0, 100)]
        public int ProgressPercentage { get; set; } = 0;

        [Column(TypeName = "decimal(10,2)")]
        public decimal? EstimatedHours { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? ActualHours { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        [StringLength(500)]
        public string? Tags { get; set; } // Comma-separated tags

        public bool IsRecurring { get; set; } = false;

        public RecurrencePattern RecurrencePattern { get; set; } = RecurrencePattern.None;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties for task management
        [JsonIgnore]
        [ForeignKey("AssignedToUserId")]
        public virtual User? AssignedToUser { get; set; }
        [JsonIgnore]
        public virtual ICollection<JobSubtask>? Subtasks { get; set; }
        [JsonIgnore]
        public virtual ICollection<JobComment>? Comments { get; set; }
        [JsonIgnore]
        public virtual ICollection<JobAttachment>? Attachments { get; set; }
    }

    // Related entities for task management
    public class JobSubtask
    {
        [Key]
        public int Id { get; set; }

        public int JobId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime? CompletedDate { get; set; }

        public int SortOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        [ForeignKey("JobId")]
        public virtual Job Job { get; set; } = null!;
    }

    public class JobComment
    {
        [Key]
        public int Id { get; set; }

        public int JobId { get; set; }

        [Required]
        [StringLength(1000)]
        public string Content { get; set; } = string.Empty;

        public int? AuthorUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        [ForeignKey("JobId")]
        public virtual Job Job { get; set; } = null!;

        [JsonIgnore]
        [ForeignKey("AuthorUserId")]
        public virtual User? Author { get; set; }
    }

    public class JobAttachment
    {
        [Key]
        public int Id { get; set; }

        public int JobId { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? FilePath { get; set; }

        [StringLength(100)]
        public string? ContentType { get; set; }

        public long? FileSize { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        [ForeignKey("JobId")]
        public virtual Job Job { get; set; } = null!;
    }
}