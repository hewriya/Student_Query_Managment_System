using SQMS.Models;

namespace SQMS.DTOs
{
    public static class StatusMapper
    {
        public static string ToApiString(QueryStatus status)
        {
            return status switch
            {
                QueryStatus.Submitted => "Submitted",
                QueryStatus.Assigned => "Assigned",
                QueryStatus.InProgress => "In Progress",
                QueryStatus.Resolved => "Resolved",
                QueryStatus.Closed => "Closed",
                _ => throw new ArgumentOutOfRangeException(nameof(status))
            };
        }

        public static bool TryParseStatus(
            string? value,
            out QueryStatus status)
        {
            status = default;

            if (value is null)
            {
                return false;
            }

            status = value.Trim() switch
            {
                "Submitted" => QueryStatus.Submitted,
                "Assigned" => QueryStatus.Assigned,
                "In Progress" => QueryStatus.InProgress,
                "Resolved" => QueryStatus.Resolved,
                "Closed" => QueryStatus.Closed,
                _ => default
            };

            return IsValidStatus(value);
        }

        public static bool IsValidStatus(string? value)
        {
            return value?.Trim() is
                "Submitted" or
                "Assigned" or
                "In Progress" or
                "Resolved" or
                "Closed";
        }
    }
}
