using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.ViewModels;

namespace SQMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<User>();
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel
            {
                StatusCounts = await _context.Queries
                    .GroupBy(query => query.Status)
                    .Select(group => new StatusCountViewModel
                    {
                        Status = group.Key,
                        Count = group.Count()
                    })
                    .OrderBy(item => item.Status)
                    .ToListAsync(),

                DepartmentCounts = await _context.Queries
                    .GroupBy(query => query.Department!.Name)
                    .Select(group => new DepartmentCountViewModel
                    {
                        DepartmentName = group.Key,
                        Count = group.Count()
                    })
                    .OrderBy(item => item.DepartmentName)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Include(user => user.Department)
                .OrderBy(user => user.FullName)
                .Select(user => new AdminUserListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    DepartmentName = user.Department == null
                        ? null
                        : user.Department.Name,
                    IsActive = user.IsActive
                })
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            var model = new AdminUserFormViewModel();
            await PopulateDepartmentsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(AdminUserFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDepartmentsAsync(model);
                return View(model);
            }

            var email = model.Email.Trim();

            if (await _context.Users.AnyAsync(user => user.Email == email))
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");

                await PopulateDepartmentsAsync(model);
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(
                    nameof(model.Password),
                    "A password is required.");

                await PopulateDepartmentsAsync(model);
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName.Trim(),
                Email = email,
                Role = model.Role,
                RegistrationNo = model.RegistrationNo?.Trim(),
                DepartmentId = model.Role == UserRole.Staff
                    ? model.DepartmentId
                    : null,
                IsActive = model.IsActive
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                model.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound();
            }

            var model = new AdminUserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                RegistrationNo = user.RegistrationNo,
                DepartmentId = user.DepartmentId,
                IsActive = user.IsActive
            };

            await PopulateDepartmentsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(
            int id,
            AdminUserFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await PopulateDepartmentsAsync(model);
                return View(model);
            }

            var email = model.Email.Trim();

            if (await _context.Users.AnyAsync(existingUser =>
                existingUser.Id != id &&
                existingUser.Email == email))
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");

                await PopulateDepartmentsAsync(model);
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Email = email;
            user.Role = model.Role;
            user.RegistrationNo = model.RegistrationNo?.Trim();
            user.DepartmentId = model.Role == UserRole.Staff
                ? model.DepartmentId
                : null;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                user.PasswordHash = _passwordHasher.HashPassword(
                    user,
                    model.Password);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound();
            }

            user.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "The user was deactivated.";

            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> Departments()
        {
            return View(await _context.Departments
                .AsNoTracking()
                .OrderBy(department => department.Name)
                .ToListAsync());
        }

        [HttpGet]
        public IActionResult CreateDepartment()
        {
            return View(new AdminDepartmentFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(
            AdminDepartmentFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _context.Departments.AnyAsync(department =>
                department.Name == model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A department with this name already exists.");

                return View(model);
            }

            _context.Departments.Add(new Department
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim()
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Departments));
        }

        [HttpGet]
        public async Task<IActionResult> EditDepartment(int id)
        {
            var department = await _context.Departments.FindAsync(id);

            if (department is null)
            {
                return NotFound();
            }

            return View(new AdminDepartmentFormViewModel
            {
                Id = department.Id,
                Name = department.Name,
                Description = department.Description
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDepartment(
            int id,
            AdminDepartmentFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var department = await _context.Departments.FindAsync(id);

            if (department is null)
            {
                return NotFound();
            }

            if (await _context.Departments.AnyAsync(existingDepartment =>
                existingDepartment.Id != id &&
                existingDepartment.Name == model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A department with this name already exists.");

                return View(model);
            }

            department.Name = model.Name.Trim();
            department.Description = model.Description?.Trim();

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Departments));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var department = await _context.Departments
                .Include(item => item.StaffMembers)
                .Include(item => item.Queries)
                .SingleOrDefaultAsync(item => item.Id == id);

            if (department is null)
            {
                return NotFound();
            }

            if (department.StaffMembers.Any() ||
                department.Queries.Any())
            {
                TempData["ErrorMessage"] =
                    "This department cannot be deleted because it is used by existing users or queries.";

                return RedirectToAction(nameof(Departments));
            }

            _context.Departments.Remove(department);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "The department was deleted.";

            return RedirectToAction(nameof(Departments));
        }

        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            return View(await _context.QueryCategories
                .AsNoTracking()
                .OrderBy(category => category.Name)
                .ToListAsync());
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            return View(new AdminCategoryFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(
            AdminCategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _context.QueryCategories.AnyAsync(category =>
                category.Name == model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");

                return View(model);
            }

            _context.QueryCategories.Add(new QueryCategory
            {
                Name = model.Name.Trim()
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.QueryCategories.FindAsync(id);

            if (category is null)
            {
                return NotFound();
            }

            return View(new AdminCategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(
            int id,
            AdminCategoryFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = await _context.QueryCategories.FindAsync(id);

            if (category is null)
            {
                return NotFound();
            }

            if (await _context.QueryCategories.AnyAsync(existingCategory =>
                existingCategory.Id != id &&
                existingCategory.Name == model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");

                return View(model);
            }

            category.Name = model.Name.Trim();

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var category = await _context.QueryCategories
                .Include(item => item.Queries)
                .SingleOrDefaultAsync(item => item.Id == id);

            if (category is null)
            {
                return NotFound();
            }

            if (category.Queries.Any())
            {
                TempData["ErrorMessage"] =
                    "This category cannot be deleted because it is used by existing queries.";

                return RedirectToAction(nameof(Categories));
            }

            _context.QueryCategories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "The category was deleted.";

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> Queries()
        {
            var queries = await _context.Queries
                .AsNoTracking()
                .Include(query => query.Student)
                .Include(query => query.Department)
                .Include(query => query.AssignedStaff)
                .OrderByDescending(query => query.CreatedOn)
                .Select(query => new AdminQueryListItemViewModel
                {
                    Id = query.Id,
                    Title = query.Title,
                    StudentName = query.Student.FullName,
                    DepartmentName = query.Department == null
                        ? null
                        : query.Department.Name,
                    AssignedStaffName = query.AssignedStaff == null
                        ? null
                        : query.AssignedStaff.FullName,
                    Status = query.Status,
                    Priority = query.Priority,
                    CreatedOn = query.CreatedOn
                })
                .ToListAsync();

            return View(queries);
        }

        [HttpGet]
        public async Task<IActionResult> QueryDetails(int id)
        {
            var query = await GetQueryWithDetailsAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            return View(BuildQueryDetailsModel(query));
        }

        [HttpGet]
        public async Task<IActionResult> AssignQuery(int id)
        {
            var query = await _context.Queries.FindAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            var model = new AdminQueryAssignmentViewModel
            {
                Id = query.Id,
                DepartmentId = query.DepartmentId ?? 0,
                AssignedStaffId = query.AssignedStaffId
            };

            await PopulateAssignmentListsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignQuery(
            int id,
            AdminQueryAssignmentViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await PopulateAssignmentListsAsync(model);
                return View(model);
            }

            var query = await _context.Queries.FindAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            var departmentExists = await _context.Departments
                .AnyAsync(department => department.Id == model.DepartmentId);

            if (!departmentExists)
            {
                ModelState.AddModelError(
                    nameof(model.DepartmentId),
                    "The selected department does not exist.");

                await PopulateAssignmentListsAsync(model);
                return View(model);
            }

            if (model.AssignedStaffId.HasValue)
            {
                var validStaff = await _context.Users.AnyAsync(user =>
                    user.Id == model.AssignedStaffId.Value &&
                    user.Role == UserRole.Staff &&
                    user.IsActive &&
                    user.DepartmentId == model.DepartmentId);

                if (!validStaff)
                {
                    ModelState.AddModelError(
                        nameof(model.AssignedStaffId),
                        "The selected staff member is not in this department.");

                    await PopulateAssignmentListsAsync(model);
                    return View(model);
                }
            }

            query.DepartmentId = model.DepartmentId;
            query.AssignedStaffId = model.AssignedStaffId;

            if (query.Status == QueryStatus.Submitted)
            {
                query.Status = QueryStatus.Assigned;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(QueryDetails), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseQuery(int id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var query = await _context.Queries.FindAsync(id);

            if (query is null)
            {
                return NotFound();
            }

            query.Status = QueryStatus.Closed;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "The query was closed.";

            return RedirectToAction(nameof(QueryDetails), new { id });
        }

        private async Task PopulateDepartmentsAsync(
            AdminUserFormViewModel model)
        {
            model.Departments = await _context.Departments
                .AsNoTracking()
                .OrderBy(department => department.Name)
                .Select(department => new SelectListItem
                {
                    Value = department.Id.ToString(),
                    Text = department.Name
                })
                .ToListAsync();
        }

        private async Task PopulateAssignmentListsAsync(
            AdminQueryAssignmentViewModel model)
        {
            model.Departments = await _context.Departments
                .AsNoTracking()
                .OrderBy(department => department.Name)
                .Select(department => new SelectListItem
                {
                    Value = department.Id.ToString(),
                    Text = department.Name
                })
                .ToListAsync();

            model.StaffMembers = await _context.Users
                .AsNoTracking()
                .Where(user =>
                    user.Role == UserRole.Staff &&
                    user.IsActive &&
                    user.DepartmentId == model.DepartmentId)
                .OrderBy(user => user.FullName)
                .Select(user => new SelectListItem
                {
                    Value = user.Id.ToString(),
                    Text = user.FullName
                })
                .ToListAsync();
        }

        private async Task<Query?> GetQueryWithDetailsAsync(int id)
        {
            return await _context.Queries
                .AsNoTracking()
                .Include(query => query.Student)
                .Include(query => query.Category)
                .Include(query => query.Department)
                .Include(query => query.AssignedStaff)
                .Include(query => query.Responses)
                    .ThenInclude(response => response.Responder)
                .SingleOrDefaultAsync(query => query.Id == id);
        }

        private static AdminQueryDetailsViewModel BuildQueryDetailsModel(
            Query query)
        {
            return new AdminQueryDetailsViewModel
            {
                Id = query.Id,
                Title = query.Title,
                Description = query.Description,
                Status = query.Status,
                Priority = query.Priority,
                CreatedOn = query.CreatedOn,
                StudentName = query.Student.FullName,
                CategoryName = query.Category.Name,
                DepartmentName = query.Department?.Name,
                AssignedStaffName = query.AssignedStaff?.FullName,
                Responses = query.Responses
                    .OrderBy(response => response.CreatedOn)
                    .Select(response => new AdminResponseViewModel
                    {
                        Message = response.Message,
                        ResponderName = response.Responder.FullName,
                        IsInternalNote = response.IsInternalNote,
                        CreatedOn = response.CreatedOn
                    })
                    .ToList()
            };
        }
    }
}