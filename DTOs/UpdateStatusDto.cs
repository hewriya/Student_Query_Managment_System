using System.ComponentModel.DataAnnotations;

namespace SQMS.DTOs
{
    public class UpdateStatusDto
    {
        [Required]
        [RegularExpression(
            "^(Submitted|Assigned|In Progress|Resolved|Closed)$",
            ErrorMessage = "Status must be Submitted, Assigned, In Progress, Resolved, or Closed.")]
        public string Status { get; set; } = string.Empty;
    }
}
