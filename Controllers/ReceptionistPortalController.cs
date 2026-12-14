using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin,Receptionist")]
public class ReceptionistPortalController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReceptionistPortalController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: ReceptionistPortal
    public async Task<IActionResult> Index()
    {
        var appointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    // GET: ReceptionistPortal/ConfirmAppointment/5
    public async Task<IActionResult> ConfirmAppointment(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        // Default to 5:00 PM when the patient only selected a date (midnight time component)
        if (appointment.AppointmentDate.TimeOfDay == TimeSpan.Zero)
        {
            appointment.AppointmentDate = appointment.AppointmentDate.Date.AddHours(17);
        }

        var dayOfWeek = appointment.AppointmentDate.DayOfWeek;
        ViewBag.DoctorSchedule = await _context.DoctorSchedules
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.DoctorId == appointment.DoctorId && s.DayOfWeek == dayOfWeek);

        ViewBag.ExistingAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == appointment.DoctorId
                && a.AppointmentDate.Date == appointment.AppointmentDate.Date
                && a.Id != appointment.Id
                && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointment);
    }

    // POST: ReceptionistPortal/ConfirmAppointment/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAppointment(int id, [Bind("Id,AppointmentDate,IsPaid,PaymentMethod")] Appointment editedAppointment)
    {
        if (id != editedAppointment.Id)
        {
            return NotFound();
        }

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null)
        {
            return NotFound();
        }

        // Prevent confirming an appointment that conflicts with another active slot for the same doctor
        var hasConflict = await _context.Appointments.AnyAsync(a =>
            a.DoctorId == appointment.DoctorId
            && a.Id != appointment.Id
            && a.Status != AppointmentStatus.Cancelled
            && a.AppointmentDate == editedAppointment.AppointmentDate);

        if (hasConflict)
        {
            ModelState.AddModelError(string.Empty, "يوجد موعد آخر لنفس الطبيب في هذا التوقيت تماماً. يرجى اختيار وقت آخر.");
            var reloadAppointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == id);
            return View(reloadAppointment);
        }

        try
        {
            appointment.AppointmentDate = editedAppointment.AppointmentDate;
            appointment.IsPaid = editedAppointment.IsPaid;
            appointment.PaymentMethod = editedAppointment.PaymentMethod;
            appointment.Status = AppointmentStatus.Confirmed;

            _context.Update(appointment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم تأكيد الموعد بنجاح وتحديد الوقت.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "حدث خطأ أثناء حفظ التعديلات.");
        }

        appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id);

        return View(appointment);
    }

    // POST: ReceptionistPortal/CompleteAppointment/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteAppointment(int id)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            TempData["Error"] = "لا يمكن إكمال موعد ملغى.";
            return RedirectToAction(nameof(Index));
        }

        appointment.Status = AppointmentStatus.Completed;
        await _context.SaveChangesAsync();
        TempData["Success"] = "تم تعيين الموعد كمنتهي.";

        return RedirectToAction(nameof(Index));
    }

    // POST: ReceptionistPortal/CancelAppointment/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            TempData["Error"] = "لا يمكن إلغاء موعد مكتمل بالفعل.";
            return RedirectToAction(nameof(Index));
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();
        TempData["Success"] = "تم إلغاء الموعد.";

        return RedirectToAction(nameof(Index));
    }

    // GET: ReceptionistPortal/DoctorSchedules
    public async Task<IActionResult> DoctorSchedules()
    {
        var doctors = await _context.Doctors
            .AsNoTracking()
            .Include(d => d.Specialty)
            .Include(d => d.Schedules)
            .ToListAsync();

        return View(doctors);
    }
}
