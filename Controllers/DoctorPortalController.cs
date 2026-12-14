using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorPortalController : Controller
{
    private readonly ApplicationDbContext _context;

    public DoctorPortalController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor == null)
        {
            return NotFound("لم يتم العثور على بيانات الطبيب الخاصة بك في النظام.");
        }

        var scheduledDays = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctor.Id)
            .Select(s => s.DayOfWeek)
            .Distinct()
            .ToListAsync();

        // Sort scheduled days from Sunday (0) to Saturday (6)
        scheduledDays = scheduledDays.OrderBy(d => (int)d).ToList();

        var confirmedCount = await _context.Appointments
            .CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Confirmed);

        var completedCount = await _context.Appointments
            .CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Completed);

        var model = new DoctorDashboardViewModel
        {
            ConfirmedAppointmentsCount = confirmedCount,
            CompletedAppointmentsCount = completedCount,
            ScheduledDays = scheduledDays
        };

        // Fetch only non-cancelled appointments from today onwards to keep memory usage bounded
        var upcomingAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == doctor.Id
                && a.Status != AppointmentStatus.Cancelled
                && a.AppointmentDate >= DateTime.Today)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        foreach (var day in scheduledDays)
        {
            model.AppointmentsByDay[day] = upcomingAppointments
                .Where(a => a.AppointmentDate.DayOfWeek == day)
                .ToList();
        }

        ViewBag.DoctorName = doctor.FullName;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? notes)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor == null)
        {
            return Unauthorized();
        }

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null || appointment.DoctorId != doctor.Id)
        {
            return NotFound();
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            TempData["Error"] = "لا يمكن تعديل حالة موعد ملغى.";
            return RedirectToAction(nameof(Index));
        }

        appointment.Status = status;
        if (!string.IsNullOrEmpty(notes))
        {
            appointment.Notes = notes;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "تم تحديث حالة الموعد بنجاح.";

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Schedule()
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor == null)
        {
            return NotFound("لم يتم العثور على بيانات الطبيب الخاصة بك.");
        }

        var schedulesList = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctor.Id)
            .ToListAsync();

        var schedules = schedulesList
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToList();

        ViewBag.DoctorName = doctor.FullName;
        return View(schedules);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSchedule(DayOfWeek dayOfWeek, TimeSpan startTime, TimeSpan endTime)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor == null)
        {
            return Unauthorized();
        }

        if (startTime >= endTime)
        {
            TempData["Error"] = "وقت البدء يجب أن يكون قبل وقت الانتهاء.";
            return RedirectToAction(nameof(Schedule));
        }

        // Prevent overlapping working-hour intervals on the same day
        var existingSchedules = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctor.Id && s.DayOfWeek == dayOfWeek)
            .ToListAsync();

        if (existingSchedules.Any(s => s.StartTime < endTime && s.EndTime > startTime))
        {
            TempData["Error"] = "يوجد تعارض مع موعد عمل مسجل مسبقاً في هذا اليوم.";
            return RedirectToAction(nameof(Schedule));
        }

        _context.DoctorSchedules.Add(new DoctorSchedule
        {
            DoctorId = doctor.Id,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = "تم إضافة موعد العمل بنجاح.";
        return RedirectToAction(nameof(Schedule));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(int id)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor == null)
        {
            return Unauthorized();
        }

        var schedule = await _context.DoctorSchedules.FindAsync(id);
        if (schedule != null && schedule.DoctorId == doctor.Id)
        {
            _context.DoctorSchedules.Remove(schedule);
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم حذف موعد العمل بنجاح.";
        }

        return RedirectToAction(nameof(Schedule));
    }

    private Task<Doctor?> GetCurrentDoctorAsync()
    {
        var doctorEmail = User.Identity?.Name;
        return _context.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Email == doctorEmail);
    }
}
