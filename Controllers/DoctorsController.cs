using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class DoctorsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserService _userService;

    public DoctorsController(ApplicationDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    // GET: Doctors
    public async Task<IActionResult> Index(string? searchString, int? specialtyId)
    {
        var doctorsQuery = _context.Doctors
            .AsNoTracking()
            .Include(d => d.Specialty)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            doctorsQuery = doctorsQuery.Where(d => d.FullName.Contains(searchString));
        }

        if (specialtyId.HasValue && specialtyId.Value > 0)
        {
            doctorsQuery = doctorsQuery.Where(d => d.SpecialtyId == specialtyId.Value);
        }

        await PopulateSpecialtiesAsync(specialtyId);
        ViewData["CurrentSearch"] = searchString;

        return View(await doctorsQuery.ToListAsync());
    }

    // GET: Doctors/Create
    public async Task<IActionResult> Create()
    {
        await PopulateSpecialtiesAsync();
        return View();
    }

    // POST: Doctors/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,Phone,Email,SpecialtyId")] Doctor doctor)
    {
        if (!ModelState.IsValid)
        {
            await PopulateSpecialtiesAsync(doctor.SpecialtyId);
            return View(doctor);
        }

        // Provision the doctor's Identity account before persisting the domain record
        var (succeeded, _, tempPassword, errors) = await _userService.CreateUserWithRoleAsync(doctor.Email!, "Doctor", "Doc");
        if (!succeeded)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            await PopulateSpecialtiesAsync(doctor.SpecialtyId);
            return View(doctor);
        }

        _context.Add(doctor);
        await _context.SaveChangesAsync();

        TempData["Success"] = !string.IsNullOrEmpty(tempPassword)
            ? $"تم إضافة الطبيب بنجاح. كلمة المرور المؤقتة للحساب هي: {tempPassword} (يرجى إعطاؤها للطبيب لتسجيل الدخول)."
            : "تم إضافة بيانات الطبيب. (البريد الإلكتروني لديه حساب بالفعل في النظام)";

        return RedirectToAction(nameof(Index));
    }

    // GET: Doctors/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var doctor = await _context.Doctors.FindAsync(id);
        if (doctor == null)
        {
            return NotFound();
        }

        await PopulateSpecialtiesAsync(doctor.SpecialtyId);
        return View(doctor);
    }

    // POST: Doctors/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Phone,Email,SpecialtyId")] Doctor doctor)
    {
        if (id != doctor.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateSpecialtiesAsync(doctor.SpecialtyId);
            return View(doctor);
        }

        try
        {
            var oldDoctor = await _context.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

            // Keep Identity account email synchronized when the doctor's email changes
            if (oldDoctor != null && oldDoctor.Email != doctor.Email
                && !string.IsNullOrEmpty(oldDoctor.Email) && !string.IsNullOrEmpty(doctor.Email))
            {
                var (updateSucceeded, errorMsg) = await _userService.UpdateEmailAsync(oldDoctor.Email, doctor.Email);
                if (!updateSucceeded)
                {
                    ModelState.AddModelError("Email", errorMsg!);
                    await PopulateSpecialtiesAsync(doctor.SpecialtyId);
                    return View(doctor);
                }
            }

            _context.Update(doctor);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم تعديل بيانات الطبيب بنجاح.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Doctors.AnyAsync(e => e.Id == doctor.Id))
            {
                return NotFound();
            }
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Doctors/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var doctor = await _context.Doctors.FindAsync(id);
        if (doctor == null)
        {
            return NotFound();
        }

        // Prevent deletion when appointments exist for this doctor
        if (await _context.Appointments.AnyAsync(a => a.DoctorId == id))
        {
            TempData["Error"] = "لا يمكن حذف هذا الطبيب لوجود مواعيد مرتبطة به.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var doctorEmail = doctor.Email;

            // Remove doctor's working schedules before deleting the doctor record
            var schedules = await _context.DoctorSchedules
                .Where(s => s.DoctorId == id)
                .ToListAsync();
            if (schedules.Count > 0)
            {
                _context.DoctorSchedules.RemoveRange(schedules);
            }

            _context.Doctors.Remove(doctor);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(doctorEmail))
            {
                await _userService.DeleteUserByEmailAsync(doctorEmail);
            }

            TempData["Success"] = "تم حذف الطبيب وحساب الدخول الخاص به بنجاح.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "تم حذف بيانات الطبيب، ولكن حدث خطأ أثناء حذف الحساب الخاص به: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateSpecialtiesAsync(int? selectedSpecialtyId = null)
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        ViewData["Specialties"] = new SelectList(specialties, "Id", "Name", selectedSpecialtyId);
    }
}
