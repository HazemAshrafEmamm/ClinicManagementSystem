using System.Security.Claims;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Patient")]
public class PatientPortalController : Controller
{
    private readonly ApplicationDbContext _context;

    public PatientPortalController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: PatientPortal/Directory (Clinic Showcase & Doctor Directory)
    public async Task<IActionResult> Directory(string? search, int? specialtyId)
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        var doctorsQuery = _context.Doctors
            .AsNoTracking()
            .Include(d => d.Specialty)
            .Include(d => d.Schedules)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            doctorsQuery = doctorsQuery.Where(d => d.FullName.Contains(search));
        }

        if (specialtyId.HasValue && specialtyId.Value > 0)
        {
            doctorsQuery = doctorsQuery.Where(d => d.SpecialtyId == specialtyId.Value);
        }

        var model = new ClinicDirectoryViewModel
        {
            SearchQuery = search,
            SelectedSpecialtyId = specialtyId,
            Specialties = specialties,
            Doctors = await doctorsQuery.OrderBy(d => d.FullName).ToListAsync(),
            TotalSpecialtiesCount = specialties.Count,
            TotalDoctorsCount = await _context.Doctors.CountAsync()
        };

        return View(model);
    }

    // GET: PatientPortal/Index (My Appointments)
    public async Task<IActionResult> Index()
    {
        var patient = await GetCurrentPatientAsync();
        if (patient == null)
        {
            return NotFound("لم يتم العثور على بيانات المريض الخاصة بك.");
        }

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Doctor)
                .ThenInclude(d => d!.Specialty)
            .Where(a => a.PatientId == patient.Id)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        ViewBag.Receptionists = await _context.Receptionists.AsNoTracking().ToListAsync();

        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var patient = await GetCurrentPatientAsync();
        if (patient == null)
        {
            return Unauthorized();
        }

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patient.Id);

        if (appointment != null && appointment.Status == AppointmentStatus.Pending)
        {
            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            TempData["Success"] = "تم إلغاء الموعد بنجاح.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: PatientPortal/BookAppointment
    public async Task<IActionResult> BookAppointment(int? doctorId = null)
    {
        var patient = await GetCurrentPatientAsync();
        if (patient == null)
        {
            return NotFound("لم يتم العثور على بيانات المريض الخاصة بك.");
        }

        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        Doctor? preselectedDoctor = null;
        if (doctorId.HasValue)
        {
            preselectedDoctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == doctorId.Value);
        }

        var doctorsForSelect = preselectedDoctor != null
            ? await _context.Doctors
                .AsNoTracking()
                .Where(d => d.SpecialtyId == preselectedDoctor.SpecialtyId)
                .OrderBy(d => d.FullName)
                .ToListAsync()
            : [];

        ViewData["Specialties"] = new SelectList(specialties, "Id", "Name", preselectedDoctor?.SpecialtyId);
        ViewData["Doctors"] = new SelectList(doctorsForSelect, "Id", "FullName", preselectedDoctor?.Id);

        var model = new AppointmentFormViewModel
        {
            PatientId = patient.Id,
            DoctorId = preselectedDoctor?.Id ?? 0,
            AppointmentDate = DateTime.Now.AddDays(1)
        };

        return View(model);
    }

    // POST: PatientPortal/BookAppointment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookAppointment(AppointmentFormViewModel model)
    {
        var patient = await GetCurrentPatientAsync();
        if (patient == null || model.PatientId != patient.Id)
        {
            return Unauthorized();
        }

        if (ModelState.IsValid)
        {
            if (model.AppointmentDate.Date < DateTime.Now.Date)
            {
                ModelState.AddModelError("AppointmentDate", "لا يمكن حجز موعد في الماضي.");
            }
            else if (!await DoctorWorksOnDayAsync(model.DoctorId, model.AppointmentDate.DayOfWeek))
            {
                ModelState.AddModelError("AppointmentDate", "الطبيب لا يعمل في هذا اليوم. يرجى اختيار يوم آخر من أيام عمل الطبيب.");
            }
            else if (await _context.Appointments.AnyAsync(a =>
                a.PatientId == model.PatientId
                && a.DoctorId == model.DoctorId
                && a.AppointmentDate.Date == model.AppointmentDate.Date
                && a.Status != AppointmentStatus.Cancelled))
            {
                ModelState.AddModelError(string.Empty, "لديك حجز نشط بالفعل مع نفس الطبيب في هذا اليوم.");
            }
            else
            {
                // Save date-only pending booking; receptionist confirms the exact time slot
                var appointment = new Appointment
                {
                    PatientId = model.PatientId,
                    DoctorId = model.DoctorId,
                    AppointmentDate = model.AppointmentDate.Date,
                    Duration = 30,
                    Notes = model.Notes,
                    Status = AppointmentStatus.Pending
                };

                _context.Add(appointment);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(BookingSuccess));
            }
        }

        var doctor = await _context.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == model.DoctorId);
        var specialties = await _context.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        var doctorsInSpecialty = doctor != null
            ? await _context.Doctors.AsNoTracking().Where(d => d.SpecialtyId == doctor.SpecialtyId).ToListAsync()
            : [];

        ViewData["Specialties"] = new SelectList(specialties, "Id", "Name", doctor?.SpecialtyId);
        ViewData["Doctors"] = new SelectList(doctorsInSpecialty, "Id", "FullName", model.DoctorId);
        return View(model);
    }

    // GET: PatientPortal/BookingSuccess
    public async Task<IActionResult> BookingSuccess()
    {
        var receptionists = await _context.Receptionists.AsNoTracking().ToListAsync();
        return View(receptionists);
    }

    [HttpGet]
    public async Task<IActionResult> GetDoctorsBySpecialty(int specialtyId)
    {
        var doctors = await _context.Doctors
            .AsNoTracking()
            .Where(d => d.SpecialtyId == specialtyId)
            .Select(d => new { id = d.Id, fullName = d.FullName })
            .ToListAsync();

        return Json(doctors);
    }

    [HttpGet]
    public async Task<IActionResult> GetDoctorSchedules(int doctorId)
    {
        var schedulesList = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId)
            .ToListAsync();

        var schedules = schedulesList
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .Select(s => new
            {
                dayName = s.DayOfWeek switch
                {
                    DayOfWeek.Sunday => "الأحد",
                    DayOfWeek.Monday => "الإثنين",
                    DayOfWeek.Tuesday => "الثلاثاء",
                    DayOfWeek.Wednesday => "الأربعاء",
                    DayOfWeek.Thursday => "الخميس",
                    DayOfWeek.Friday => "الجمعة",
                    DayOfWeek.Saturday => "السبت",
                    _ => string.Empty
                },
                startTime = s.StartTime.ToString(@"hh\:mm"),
                endTime = s.EndTime.ToString(@"hh\:mm")
            })
            .ToList();

        return Json(schedules);
    }

    private Task<Patient?> GetCurrentPatientAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _context.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
    }

    private Task<bool> DoctorWorksOnDayAsync(int doctorId, DayOfWeek day) =>
        _context.DoctorSchedules.AnyAsync(s => s.DoctorId == doctorId && s.DayOfWeek == day);
}
