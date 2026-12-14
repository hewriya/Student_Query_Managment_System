using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.ViewModels;

namespace SQMS.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var studentId = GetStudentId();

            if (!studentId.HasValue)
            {
                return NotFound();
            }

            var queries = await _context.Queries
                .AsNoTracking()
                .Where(query => query.StudentId == studentId.Value)
                .OrderByDescending(query => query.CreatedOn)
                .Select(query => new StudentQueryListItemViewModel
                {
                    Id = query.Id,
                    Title = query.Title,
                    Status = query.Status,
                    CreatedOn = query.CreatedOn,
                    DepartmentName = query.Department == null
                        ? "Not assigned"
                        : query.Department.Name
                })
                .ToListAsync();

            return View(queries);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new StudentQueryFormViewModel();
            await LoadCategoriesAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudentQueryFormViewModel model)
        {
            var studentId = GetStudentId();

            if (!studentId.HasValue)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(model);
                return View(model);
            }

            var categoryExists = await _context.QueryCategories
                .AnyAsync(category => category.Id == model.CategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "The selected category does not exist.");

                await LoadCategoriesAsync(model);
                return View(model);
            }

            var newQuery = new Query
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId,
                Priority = model.Priority,
                Status = QueryStatus.Submitted,
                CreatedOn = DateTime.UtcNow,
                StudentId = studentId.Value,
                WasReopened = false
            };

            // --- BONUS: FILE UPLOAD LOGIC ---
            if (model.AttachmentFile != null && model.AttachmentFile.Length > 0)
            {
                // 1. Validate Size (2MB limit)
                if (model.AttachmentFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("AttachmentFile", "File size cannot exceed 2MB.");
                    await LoadCategoriesAsync(model);
                    return View(model);
                }

                // 2. Validate File Type
                var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
                var extension = Path.GetExtension(model.AttachmentFile.FileName).ToLower();
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("AttachmentFile", "Only PDF and Image files are allowed.");
                    await LoadCategoriesAsync(model);
                    return View(model);
                }

                // 3. Save the file to wwwroot/uploads
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.AttachmentFile.CopyToAsync(stream);
                }

                // 4. Save path to the Database object
                newQuery.AttachmentPath = "/uploads/" + uniqueFileName;
            }
            // ---------------------------------

            _context.Queries.Add(newQuery);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var query = await GetStudentQueryAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            return View(CreateDetailsViewModel(query));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FollowUp(
            int id,
            StudentFollowUpViewModel model)
        {
            var query = await GetStudentQueryAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            if (query.Status == QueryStatus.Closed)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var detailsModel = CreateDetailsViewModel(query);
                detailsModel.FollowUp = model;

                return View(nameof(Details), detailsModel);
            }

            var studentId = GetStudentId();

            if (!studentId.HasValue)
            {
                return NotFound();
            }

            _context.QueryResponses.Add(new QueryResponse
            {
                QueryId = query.Id,
                ResponderId = studentId.Value,
                Message = model.Message.Trim(),
                IsInternalNote = false,
                CreatedOn = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var query = await GetStudentQueryAsync(id);

            if (query is null || query.Status != QueryStatus.Submitted)
            {
                return NotFound();
            }

            var model = new StudentQueryFormViewModel
            {
                Id = query.Id,
                Title = query.Title,
                CategoryId = query.CategoryId,
                Description = query.Description,
                Priority = query.Priority
            };

            await LoadCategoriesAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            StudentQueryFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var query = await GetStudentQueryAsync(id);

            if (query is null || query.Status != QueryStatus.Submitted)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(model);
                return View(model);
            }

            query.Title = model.Title.Trim();
            query.CategoryId = model.CategoryId;
            query.Description = model.Description.Trim();
            query.Priority = model.Priority;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var query = await GetStudentQueryAsync(id);

            if (query is null || query.Status != QueryStatus.Submitted)
            {
                return NotFound();
            }

            return View(query);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var query = await GetStudentQueryAsync(id);

            if (query is null || query.Status != QueryStatus.Submitted)
            {
                return NotFound();
            }

            _context.QueryResponses.RemoveRange(query.Responses);
            _context.Queries.Remove(query);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reopen(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var query = await GetStudentQueryAsync(id);

            if (query is null ||
                query.Status != QueryStatus.Resolved ||
                query.WasReopened)
            {
                return NotFound();
            }

            query.WasReopened = true;
            query.Status = QueryStatus.InProgress;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var query = await GetStudentQueryAsync(id);

            if (query is null || query.Status != QueryStatus.Resolved)
            {
                return NotFound();
            }

            query.Status = QueryStatus.Closed;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<Query?> GetStudentQueryAsync(int id)
        {
            var studentId = GetStudentId();

            if (!studentId.HasValue)
            {
                return null;
            }

            return await _context.Queries
                .Include(query => query.Category)
                .Include(query => query.Department)
                .Include(query => query.Responses)
                    .ThenInclude(response => response.Responder)
                .SingleOrDefaultAsync(query =>
                    query.Id == id &&
                    query.StudentId == studentId.Value);
        }

        private StudentQueryDetailsViewModel CreateDetailsViewModel(
            Query query)
        {
            return new StudentQueryDetailsViewModel
            {
                Id = query.Id,
                Title = query.Title,
                Description = query.Description,
                Status = query.Status,
                Priority = query.Priority,
                CreatedOn = query.CreatedOn,
                WasReopened = query.WasReopened,
                CategoryName = query.Category.Name,
                DepartmentName = query.Department?.Name ?? "Not assigned",
                AttachmentPath = query.AttachmentPath, // <-- ADDED BONUS PROPERTY HERE
                Responses = query.Responses
                    .Where(response => !response.IsInternalNote)
                    .OrderBy(response => response.CreatedOn)
                    .Select(response => new StudentQueryResponseViewModel
                    {
                        Message = response.Message,
                        CreatedOn = response.CreatedOn,
                        ResponderName = response.Responder.FullName
                    })
                    .ToList()
            };
        }

        private async Task LoadCategoriesAsync(
            StudentQueryFormViewModel model)
        {
            model.Categories = await _context.QueryCategories
                .AsNoTracking()
                .OrderBy(category => category.Name)
                .Select(category => new SelectListItem
                {
                    Value = category.Id.ToString(),
                    Text = category.Name
                })
                .ToListAsync();
        }

        private int? GetStudentId()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var studentId)
                ? studentId
                : null;
        }
    }
}