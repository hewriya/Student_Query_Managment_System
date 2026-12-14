using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.DTOs;
using SQMS.Models;
using SQMS.Services;

namespace SQMS.Api
{
    [ApiController]
    [Route("api/queries")]
    [Authorize]
    public class QueriesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public QueriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<List<QueryListDto>>> GetQueries(
            [FromQuery] string? status,
            [FromQuery] string? priority)
        {
            var claims = AuthenticationClaimsHelper.GetCurrentUserClaims(User);

            if (claims.Role == UserRole.Staff &&
                !claims.DepartmentId.HasValue)
            {
                return Forbid();
            }

            if (claims.Role != UserRole.Staff &&
                claims.Role != UserRole.Admin)
            {
                return Forbid();
            }

            QueryStatus? selectedStatus = null;

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!StatusMapper.TryParseStatus(
                    status,
                    out var parsedStatus))
                {
                    return BadRequest(new
                    {
                        message = "Invalid status filter."
                    });
                }

                selectedStatus = parsedStatus;
            }

            QueryPriority? selectedPriority = null;

            if (!string.IsNullOrWhiteSpace(priority))
            {
                if (!Enum.TryParse<QueryPriority>(
                    priority,
                    true,
                    out var parsedPriority) ||
                    !Enum.IsDefined(
                        typeof(QueryPriority),
                        parsedPriority))
                {
                    return BadRequest(new
                    {
                        message = "Priority must be Low, Medium, or High."
                    });
                }

                selectedPriority = parsedPriority;
            }

            var queries = _context.Queries
                .AsNoTracking()
                .Include(query => query.Category)
                .Include(query => query.Department)
                .Include(query => query.Student)
                .Include(query => query.AssignedStaff)
                .AsQueryable();

            if (claims.Role == UserRole.Staff)
            {
                queries = queries.Where(query =>
                    query.DepartmentId == claims.DepartmentId!.Value);
            }

            if (selectedStatus.HasValue)
            {
                queries = queries.Where(query =>
                    query.Status == selectedStatus.Value);
            }

            if (selectedPriority.HasValue)
            {
                queries = queries.Where(query =>
                    query.Priority == selectedPriority.Value);
            }

            var result = await queries
                .OrderByDescending(query => query.CreatedOn)
                .Select(query => new QueryListDto
                {
                    Id = query.Id,
                    Title = query.Title,
                    Status = query.Status == QueryStatus.Submitted
                        ? "Submitted"
                        : query.Status == QueryStatus.Assigned
                            ? "Assigned"
                            : query.Status == QueryStatus.InProgress
                                ? "In Progress"
                                : query.Status == QueryStatus.Resolved
                                    ? "Resolved"
                                    : "Closed",
                    Priority = query.Priority == QueryPriority.Low
                        ? "Low"
                        : query.Priority == QueryPriority.High
                            ? "High"
                            : "Medium",
                    CreatedOn = query.CreatedOn,
                    CategoryName = query.Category.Name,
                    DepartmentName = query.Department == null
                        ? null
                        : query.Department.Name,
                    StudentName = query.Student.FullName
                })
                .ToListAsync();

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Student,Staff,Admin")]
        public async Task<ActionResult<QueryDetailDto>> GetQuery(int id)
        {
            var claims = AuthenticationClaimsHelper.GetCurrentUserClaims(User);

            if (!claims.UserId.HasValue ||
                !claims.Role.HasValue)
            {
                return NotFound();
            }

            var queries = _context.Queries
                .AsNoTracking()
                .Include(query => query.Category)
                .Include(query => query.Department)
                .Include(query => query.Student)
                .Include(query => query.AssignedStaff)
                .Include(query => query.Responses)
                    .ThenInclude(response => response.Responder)
                .AsQueryable();

            if (claims.Role == UserRole.Student)
            {
                queries = queries.Where(query =>
                    query.Id == id &&
                    query.StudentId == claims.UserId.Value);
            }
            else if (claims.Role == UserRole.Staff)
            {
                if (!claims.DepartmentId.HasValue)
                {
                    return NotFound();
                }

                queries = queries.Where(query =>
                    query.Id == id &&
                    query.DepartmentId == claims.DepartmentId.Value);
            }
            else if (claims.Role == UserRole.Admin)
            {
                queries = queries.Where(query => query.Id == id);
            }
            else
            {
                return NotFound();
            }

            var isStudent = claims.Role == UserRole.Student;

            var result = await queries
                .Select(query => new QueryDetailDto
                {
                    Id = query.Id,
                    Title = query.Title,
                    Status = query.Status == QueryStatus.Submitted
                        ? "Submitted"
                        : query.Status == QueryStatus.Assigned
                            ? "Assigned"
                            : query.Status == QueryStatus.InProgress
                                ? "In Progress"
                                : query.Status == QueryStatus.Resolved
                                    ? "Resolved"
                                    : "Closed",
                    Priority = query.Priority == QueryPriority.Low
                        ? "Low"
                        : query.Priority == QueryPriority.High
                            ? "High"
                            : "Medium",
                    CreatedOn = query.CreatedOn,
                    CategoryName = query.Category.Name,
                    DepartmentName = query.Department == null
                        ? null
                        : query.Department.Name,
                    StudentName = query.Student.FullName,
                    Description = query.Description,
                    AssignedStaffName = query.AssignedStaff == null
                        ? null
                        : query.AssignedStaff.FullName,
                    Responses = query.Responses
                        .Where(response =>
                            !isStudent ||
                            !response.IsInternalNote)
                        .OrderBy(response => response.CreatedOn)
                        .Select(response => new ResponseDto
                        {
                            Id = response.Id,
                            Message = response.Message,
                            ResponderName = response.Responder.FullName,
                            ResponderRole =
                                response.Responder.Role == UserRole.Student
                                    ? "Student"
                                    : response.Responder.Role == UserRole.Staff
                                        ? "Staff"
                                        : "Admin",
                            CreatedOn = response.CreatedOn,
                            IsInternalNote = response.IsInternalNote
                        })
                        .ToList()
                })
                .SingleOrDefaultAsync();

            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }

        
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<QueryDetailDto>> CreateQuery(
            CreateQueryDto model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var claims = AuthenticationClaimsHelper.GetCurrentUserClaims(User);

            if (!claims.UserId.HasValue)
            {
                return Unauthorized(new
                {
                    message = "The authenticated user ID is missing."
                });
            }

            if (!Enum.TryParse<QueryPriority>(
                    model.Priority,
                    ignoreCase: true,
                    out var priority) ||
                !Enum.IsDefined(typeof(QueryPriority), priority))
            {
                return BadRequest(new
                {
                    message = "Priority must be Low, Medium, or High."
                });
            }

            var categoryExists = await _context.QueryCategories
                .AsNoTracking()
                .AnyAsync(category => category.Id == model.CategoryId);

            if (!categoryExists)
            {
                return BadRequest(new
                {
                    message = "The selected category does not exist."
                });
            }

            var query = new Query
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId,
                Priority = priority,
                Status = QueryStatus.Submitted,
                CreatedOn = DateTime.UtcNow,
                StudentId = claims.UserId.Value,
                DepartmentId = null,
                AssignedStaffId = null,
                WasReopened = false
            };

            _context.Queries.Add(query);
            await _context.SaveChangesAsync();

            var createdQuery = await _context.Queries
                .AsNoTracking()
                .Include(item => item.Category)
                .Include(item => item.Department)
                .Include(item => item.Student)
                .Include(item => item.AssignedStaff)
                .Include(item => item.Responses)
                    .ThenInclude(response => response.Responder)
                .SingleAsync(item => item.Id == query.Id);

            var detail = new QueryDetailDto
            {
                Id = createdQuery.Id,
                Title = createdQuery.Title,
                Status = StatusMapper.ToApiString(createdQuery.Status),
                Priority = createdQuery.Priority.ToString(),
                CreatedOn = createdQuery.CreatedOn,
                CategoryName = createdQuery.Category.Name,
                DepartmentName = createdQuery.Department?.Name,
                StudentName = createdQuery.Student.FullName,
                Description = createdQuery.Description,
                AssignedStaffName = createdQuery.AssignedStaff?.FullName,
                Responses = createdQuery.Responses
                    .Where(response => !response.IsInternalNote)
                    .OrderBy(response => response.CreatedOn)
                    .Select(response => new ResponseDto
                    {
                        Id = response.Id,
                        Message = response.Message,
                        ResponderName = response.Responder.FullName,
                        ResponderRole = response.Responder.Role.ToString(),
                        CreatedOn = response.CreatedOn,
                        IsInternalNote = false
                    })
                    .ToList()
            };

            return CreatedAtAction(
                nameof(GetQuery),
                new { id = createdQuery.Id },
                detail);
        }

        [HttpPut("{id:int}/status")]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            UpdateStatusDto model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!StatusMapper.TryParseStatus(
                model.Status,
                out var status))
            {
                return BadRequest(new
                {
                    message = "Status must be Submitted, Assigned, In Progress, Resolved, or Closed."
                });
            }

            var claims = AuthenticationClaimsHelper.GetCurrentUserClaims(User);

            var query = await _context.Queries
                .SingleOrDefaultAsync(item => item.Id == id);

            if (query is null)
            {
                return NotFound();
            }

            if (claims.Role == UserRole.Staff)
            {
                if (!claims.DepartmentId.HasValue ||
                    query.DepartmentId != claims.DepartmentId.Value)
                {
                    return NotFound();
                }

                if (!claims.UserId.HasValue)
                {
                    return Unauthorized();
                }

                // Assign the first staff member who updates the query.
                if (!query.AssignedStaffId.HasValue)
                {
                    query.AssignedStaffId = claims.UserId.Value;
                }
            }

            query.Status = status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpPost("{id:int}/responses")]
        [Authorize(Roles = "Student,Staff")]
        public async Task<ActionResult<ResponseDto>> CreateResponse(
            int id,
            CreateResponseDto model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (string.IsNullOrWhiteSpace(model.Message))
            {
                return BadRequest(new
                {
                    message = "Message is required."
                });
            }

            var claims = AuthenticationClaimsHelper.GetCurrentUserClaims(User);

            if (!claims.UserId.HasValue ||
                !claims.Role.HasValue)
            {
                return Unauthorized();
            }

            var query = await _context.Queries
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == id);

            if (query is null)
            {
                return NotFound();
            }

            if (claims.Role == UserRole.Student)
            {
                if (query.StudentId != claims.UserId.Value)
                {
                    return NotFound();
                }

                if (query.Status == QueryStatus.Closed)
                {
                    return BadRequest(new
                    {
                        message = "A student cannot reply to a closed query."
                    });
                }
            }
            else if (claims.Role == UserRole.Staff)
            {
                if (!claims.DepartmentId.HasValue ||
                    query.DepartmentId != claims.DepartmentId.Value)
                {
                    return NotFound();
                }
            }
            else
            {
                // Admin users are intentionally not allowed to post responses.
                return Forbid();
            }

            var response = new QueryResponse
            {
                QueryId = query.Id,
                ResponderId = claims.UserId.Value,
                Message = model.Message.Trim(),

                // Students cannot create internal notes, even if the request says true.
                IsInternalNote = claims.Role == UserRole.Staff &&
                                 model.IsInternalNote,

                CreatedOn = DateTime.UtcNow
            };

            _context.QueryResponses.Add(response);
            await _context.SaveChangesAsync();

            var responseDto = new ResponseDto
            {
                Id = response.Id,
                Message = response.Message,
                ResponderName = User.FindFirstValue(ClaimTypes.Name)
                    ?? string.Empty,
                ResponderRole = claims.Role.Value.ToString(),
                CreatedOn = response.CreatedOn,
                IsInternalNote = response.IsInternalNote
            };

            return CreatedAtAction(
                nameof(GetQuery),
                new { id = query.Id },
                responseDto);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteQuery(int id)
        {
            var query = await _context.Queries
                .Include(item => item.Responses)
                .SingleOrDefaultAsync(item => item.Id == id);

            if (query is null)
            {
                return NotFound();
            }

            // Mark both the restricted child rows and parent row for deletion
            // before committing the single database operation.
            _context.QueryResponses.RemoveRange(query.Responses);
            _context.Queries.Remove(query);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
