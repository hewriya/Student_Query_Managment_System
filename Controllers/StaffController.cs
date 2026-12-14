using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.ViewModels;

namespace SQMS.Controllers
{
    [Authorize(Roles = "Staff")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StaffController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var departmentId = GetCurrentDepartmentId();

            if (!departmentId.HasValue)
            {
                return Forbid();
            }

            var openQueryCount = await _context.Queries
                .CountAsync(query =>
                    query.DepartmentId == departmentId.Value &&
                    query.Status != QueryStatus.Resolved &&
                    query.Status != QueryStatus.Closed);

            return View(new StaffDashboardViewModel
            {
                OpenQueryCount = openQueryCount
            });
        }

        [HttpGet]
        public async Task<IActionResult> Queries(
            QueryStatus? status,
            QueryPriority? priority)
        {
            var departmentId = GetCurrentDepartmentId();

            if (!departmentId.HasValue)
            {
                return Forbid();
            }

            var queries = _context.Queries
                .AsNoTracking()
                .Where(query => query.DepartmentId == departmentId.Value);

            if (status.HasValue)
            {
                queries = queries.Where(query =>
                    query.Status == status.Value);
            }

            if (priority.HasValue)
            {
                queries = queries.Where(query =>
                    query.Priority == priority.Value);
            }

            var model = new StaffQueriesViewModel
            {
                Status = status,
                Priority = priority,
                Queries = await queries
                    .OrderByDescending(query => query.CreatedOn)
                    .Select(query => new StaffQueryListItemViewModel
                    {
                        Id = query.Id,
                        Title = query.Title,
                        Status = query.Status,
                        Priority = query.Priority,
                        CreatedOn = query.CreatedOn,
                        StudentName = query.Student.FullName
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var query = await GetDepartmentQueryAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            return View(BuildDetailsViewModel(query));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(
            int id,
            StaffReplyViewModel model)
        {
            var query = await GetDepartmentQueryAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var detailsModel = BuildDetailsViewModel(query);
                detailsModel.Reply = model;

                return View(nameof(Details), detailsModel);
            }

            var staffId = GetCurrentStaffId();

            if (!staffId.HasValue)
            {
                return Forbid();
            }

            var response = new QueryResponse
            {
                QueryId = query.Id,
                ResponderId = staffId.Value,
                Message = model.Message.Trim(),
                IsInternalNote = model.IsInternalNote,
                CreatedOn = DateTime.UtcNow
            };

            _context.QueryResponses.Add(response);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            StaffStatusViewModel model)
        {
            var query = await GetDepartmentQueryAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid ||
                !Enum.IsDefined(typeof(QueryStatus), model.Status))
            {
                ModelState.AddModelError(
                    nameof(model.Status),
                    "Select a valid query status.");

                var detailsModel = BuildDetailsViewModel(query);
                return View(nameof(Details), detailsModel);
            }

            var staffId = GetCurrentStaffId();

            if (!staffId.HasValue)
            {
                return Forbid();
            }

            query.Status = model.Status;

            // Staff ownership is recorded when the staff member assigns or
            // starts working on the query.
            if (model.Status == QueryStatus.Assigned ||
                model.Status == QueryStatus.InProgress)
            {
                query.AssignedStaffId = staffId.Value;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<Query?> GetDepartmentQueryAsync(int id)
        {
            var departmentId = GetCurrentDepartmentId();

            if (!departmentId.HasValue)
            {
                return null;
            }

            // Filtering by department here prevents URL-based cross-department access.
            return await _context.Queries
                .Include(query => query.Student)
                .Include(query => query.Category)
                .Include(query => query.Department)
                .Include(query => query.Responses)
                    .ThenInclude(response => response.Responder)
                .SingleOrDefaultAsync(query =>
                    query.Id == id &&
                    query.DepartmentId == departmentId.Value);
        }

        private StaffQueryDetailsViewModel BuildDetailsViewModel(
            Query query)
        {
            return new StaffQueryDetailsViewModel
            {
                Id = query.Id,
                Title = query.Title,
                Description = query.Description,
                Status = query.Status,
                Priority = query.Priority,
                CreatedOn = query.CreatedOn,
                StudentName = query.Student.FullName,
                StudentEmail = query.Student.Email,
                CategoryName = query.Category.Name,
                Responses = query.Responses
                    .OrderBy(response => response.CreatedOn)
                    .Select(response => new StaffResponseViewModel
                    {
                        Message = response.Message,
                        IsInternalNote = response.IsInternalNote,
                        CreatedOn = response.CreatedOn,
                        ResponderName = response.Responder.FullName
                    })
                    .ToList()
            };
        }

        private int? GetCurrentStaffId()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(userIdValue, out var userId)
                ? userId
                : null;
        }

        private int? GetCurrentDepartmentId()
        {
            var departmentIdValue = User.FindFirstValue("DepartmentId");

            return int.TryParse(departmentIdValue, out var departmentId)
                ? departmentId
                : null;
        }
    }
}