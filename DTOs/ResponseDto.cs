namespace SQMS.DTOs
{
    public class ResponseDto
    {
        public int Id { get; set; }

        public string Message { get; set; } = string.Empty;

        public string ResponderName { get; set; } = string.Empty;

        public string ResponderRole { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }

        public bool IsInternalNote { get; set; }
    }
}
