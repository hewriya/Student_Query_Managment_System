namespace SQMS.DTOs
{
    public class QueryDetailDto : QueryListDto
    {
        public string Description { get; set; } = string.Empty;

        public string? AssignedStaffName { get; set; }

        public List<ResponseDto> Responses { get; set; } = new();
    }
}
