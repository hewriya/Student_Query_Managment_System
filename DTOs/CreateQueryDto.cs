using System.ComponentModel.DataAnnotations;

namespace SQMS.DTOs
{
    public class CreateQueryDto
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be valid.")]
        public int CategoryId { get; set; }

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [RegularExpression(
            "^(Low|Medium|High)$",
            ErrorMessage = "Priority must be Low, Medium, or High.")]
        public string Priority { get; set; } = "Medium";
    }
}
