using System.ComponentModel.DataAnnotations;

namespace SQMS.DTOs
{
    public class CreateResponseDto
    {
        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        public bool IsInternalNote { get; set; } = false;
    }
}
