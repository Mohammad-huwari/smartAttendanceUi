using System.ComponentModel.DataAnnotations;

namespace smartAttendanceUi.Models
{
    public class RegisterUserVm
    {
        [Required, MinLength(3)]
        public string Username { get; set; } = string.Empty;

        public string? DisplayName { get; set; }

        [Required, MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(student|instructor|admin)$",
            ErrorMessage = "Role must be student, instructor, or admin.")]
        public string Role { get; set; } = "student";

        public string? FullName { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        public string? UniversityId { get; set; }

        // مهم: نُرسل مفاتيح مطابقة للـ RegisterDto في الـ Backend
        public object ToApiPayload() => new
        {
            Username,
            DisplayName,
            Password,
            Role,
            FullName,
            Email,
            UniversityId
        };
    }
}

