using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class SpecialtiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SpecialtiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Specialties
    public async Task<IActionResult> Index()
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(specialties);
    }

    // GET: Specialties/Create
    public IActionResult Create() => View();

    // POST: Specialties/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name")] Specialty specialty)
    {
        if (!ModelState.IsValid)
        {
            return View(specialty);
        }

        _context.Add(specialty);
        await _context.SaveChangesAsync();
        TempData["Success"] = "تم إضافة التخصص بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Specialties/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var specialty = await _context.Specialties.FindAsync(id);
        return specialty == null ? NotFound() : View(specialty);
    }

    // POST: Specialties/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Specialty specialty)
    {
        if (id != specialty.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(specialty);
        }

        try
        {
            _context.Update(specialty);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم تعديل التخصص بنجاح.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Specialties.AnyAsync(e => e.Id == specialty.Id))
            {
                return NotFound();
            }
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Specialties/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var specialty = await _context.Specialties.FindAsync(id);
        if (specialty == null)
        {
            return NotFound();
        }

        // Prevent deletion when doctors are still assigned to this specialty
        if (await _context.Doctors.AnyAsync(d => d.SpecialtyId == id))
        {
            TempData["Error"] = "لا يمكن حذف هذا التخصص لوجود أطباء مرتبطين به.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Specialties.Remove(specialty);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم حذف التخصص بنجاح.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "حدث خطأ أثناء محاولة الحذف.";
        }

        return RedirectToAction(nameof(Index));
    }
}
