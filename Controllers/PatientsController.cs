using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin, Receptionist")]
public class PatientsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserService _userService;

    public PatientsController(ApplicationDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    // GET: Patients
    public async Task<IActionResult> Index(string? searchString)
    {
        var patientsQuery = _context.Patients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            patientsQuery = patientsQuery.Where(p =>
                p.FullName.Contains(searchString) || p.Phone.Contains(searchString));
        }

        ViewData["CurrentSearch"] = searchString;
        return View(await patientsQuery.ToListAsync());
    }

    // GET: Patients/Create
    public IActionResult Create() => View();

    // POST: Patients/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,Phone,Age,Gender")] Patient patient)
    {
        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        _context.Add(patient);
        await _context.SaveChangesAsync();
        TempData["Success"] = "تم إضافة المريض بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Patients/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _context.Patients.FindAsync(id);
        return patient == null ? NotFound() : View(patient);
    }

    // POST: Patients/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Phone,Age,Gender")] Patient patient)
    {
        if (id != patient.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        try
        {
            _context.Update(patient);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم تعديل بيانات المريض بنجاح.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Patients.AnyAsync(e => e.Id == patient.Id))
            {
                return NotFound();
            }
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Patients/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var patient = await _context.Patients
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient == null)
        {
            return NotFound();
        }

        try
        {
            var userId = patient.UserId;

            // Remove dependent appointments before deleting the patient record
            if (patient.Appointments.Count > 0)
            {
                _context.Appointments.RemoveRange(patient.Appointments);
            }

            _context.Patients.Remove(patient);
            await _context.SaveChangesAsync();

            // Also delete the linked IdentityUser account so the deleted patient cannot log in again
            if (!string.IsNullOrEmpty(userId))
            {
                await _userService.DeleteUserByIdAsync(userId);
            }

            TempData["Success"] = "تم حذف المريض وجميع مواعيده وحساب الدخول الخاص به بنجاح.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "حدث خطأ أثناء محاولة الحذف.";
        }

        return RedirectToAction(nameof(Index));
    }
}
