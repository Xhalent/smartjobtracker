using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace SmartJobTracker.Api.Models
{
    public enum UserRole
    {
        User = 0,
        Admin = 1,
        Manager = 2
    }

    public enum UserStatus
    {
        Active = 0,
        Inactive = 1,
        Suspended = 2,
        PendingActivation = 3
    }

    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(100)]
        public string? Department { get; set; }

        [StringLength(100)]
        public string? JobTitle { get; set; }

        public UserRole Role { get; set; } = UserRole.User;

        public UserStatus Status { get; set; } = UserStatus.PendingActivation;

        [StringLength(500)]
        public string? ProfileImageUrl { get; set; }

        [StringLength(1000)]
        public string? Bio { get; set; }

        [StringLength(100)]
        public string? TimeZone { get; set; }

        [StringLength(10)]
        public string? PreferredLanguage { get; set; } = "en";

        public bool EmailNotifications { get; set; } = true;

        public bool PushNotifications { get; set; } = true;

        public DateTime? LastLoginAt { get; set; }

        public DateTime? EmailVerifiedAt { get; set; }

        public DateTime? PasswordChangedAt { get; set; }

        public int FailedLoginAttempts { get; set; } = 0;

        public DateTime? LockedOutUntil { get; set; }

        [StringLength(255)]
        public string? RefreshToken { get; set; }

        public DateTime? RefreshTokenExpiresAt { get; set; }

        [StringLength(255)]
        public string? EmailVerificationToken { get; set; }

        [StringLength(255)]
        public string? PasswordResetToken { get; set; }

        public DateTime? PasswordResetTokenExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        // Navigation properties
        public virtual ICollection<Job>? AssignedJobs { get; set; }
         [JsonIgnore]
        public virtual ICollection<JobComment>? Comments { get; set; }
         [JsonIgnore]
        public virtual ICollection<UserPreference>? Preferences { get; set; }

        // Computed properties
        [NotMapped]
        public string FullName => $"{FirstName} {LastName}";

        [NotMapped]
        public bool IsLocked => LockedOutUntil.HasValue && LockedOutUntil > DateTime.UtcNow;

        [NotMapped]
        public bool IsEmailVerified => EmailVerifiedAt.HasValue;
    }

    public class UserPreference
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string Key { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Value { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
    }
}