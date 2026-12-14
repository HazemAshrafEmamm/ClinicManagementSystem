using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ReceptionistsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserService _userService;

    public ReceptionistsController(ApplicationDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    // GET: Receptionists
    public async Task<IActionResult> Index(string? searchString)
    {
        var receptionistsQuery = _context.Receptionists.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            receptionistsQuery = receptionistsQuery.Where(r =>
                r.FullName.Contains(searchString) || r.Email.Contains(searchString));
        }

        ViewData["CurrentSearch"] = searchString;
        return View(await receptionistsQuery.ToListAsync());
    }

    // GET: Receptionists/Create
    public IActionResult Create() => View();

    // POST: Receptionists/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,Phone,Email")] Receptionist receptionist)
    {
        if (!ModelState.IsValid)
        {
            return View(receptionist);
        }

        // Provision the receptionist's Identity account before persisting the domain record
        var (succeeded, userId, tempPassword, errors) = await _userService.CreateUserWithRoleAsync(receptionist.Email, "Receptionist", "Rec");
        if (!succeeded)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(receptionist);
        }

        receptionist.UserId = userId;
        _context.Add(receptionist);
        await _context.SaveChangesAsync();

        TempData["Success"] = tempPassword != null
            ? $"تم إضافة موظف الاستقبال بنجاح. كلمة المرور المؤقتة للحساب هي: {tempPassword}"
            : "تم إضافة موظف الاستقبال بنجاح (وتم ربطه بحساب موجود مسبقاً).";

        return RedirectToAction(nameof(Index));
    }

    // GET: Receptionists/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var receptionist = await _context.Receptionists.FindAsync(id);
        return receptionist == null ? NotFound() : View(receptionist);
    }

    // POST: Receptionists/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Phone,Email,UserId")] Receptionist receptionist)
    {
        if (id != receptionist.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(receptionist);
        }

        try
        {
            var oldReceptionist = await _context.Receptionists.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

            // Keep Identity account email synchronized when the receptionist's email changes
            if (oldReceptionist != null && oldReceptionist.Email != receptionist.Email && !string.IsNullOrEmpty(receptionist.UserId))
            {
                var (updateSucceeded, errorMsg) = await _userService.UpdateEmailAsync(oldReceptionist.Email, receptionist.Email);
                if (!updateSucceeded)
                {
                    ModelState.AddModelError("Email", errorMsg!);
                    return View(receptionist);
                }
            }

            _context.Update(receptionist);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم تعديل بيانات موظف الاستقبال بنجاح.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Receptionists.AnyAsync(e => e.Id == receptionist.Id))
            {
                return NotFound();
            }
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Receptionists/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var receptionist = await _context.Receptionists.FindAsync(id);
        if (receptionist == null)
        {
            return NotFound();
        }

        try
        {
            // Delete the domain record first to avoid FK constraint violations before removing the IdentityUser
            var userId = receptionist.UserId;

            _context.Receptionists.Remove(receptionist);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(userId))
            {
                await _userService.DeleteUserByIdAsync(userId);
            }

            TempData["Success"] = "تم حذف موظف الاستقبال وحساب الدخول الخاص به بنجاح.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "تم حذف بيانات الموظف، ولكن حدث خطأ أثناء حذف الحساب الخاص به: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
