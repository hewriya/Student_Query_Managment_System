namespace SQMS.DTOs
{
    public class QueryListDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public string Priority { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string? DepartmentName { get; set; }

        public string StudentName { get; set; } = string.Empty;
    }
}
