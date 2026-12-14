using ClinicManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin, Receptionist")]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AppointmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Appointments (Doctor Schedules)
    public async Task<IActionResult> Index(int? filterDoctorId, DayOfWeek? filterDay)
    {
        var schedulesQuery = _context.DoctorSchedules
            .AsNoTracking()
            .Include(s => s.Doctor)
            .AsQueryable();

        if (filterDoctorId.HasValue && filterDoctorId.Value > 0)
        {
            schedulesQuery = schedulesQuery.Where(s => s.DoctorId == filterDoctorId.Value);
        }

        if (filterDay.HasValue)
        {
            schedulesQuery = schedulesQuery.Where(s => s.DayOfWeek == filterDay.Value);
        }

        var doctors = await _context.Doctors
            .AsNoTracking()
            .OrderBy(d => d.FullName)
            .ToListAsync();

        ViewData["Doctors"] = new SelectList(doctors, "Id", "FullName", filterDoctorId);
        ViewData["CurrentDayFilter"] = filterDay;

        // Order in memory because SQLite does not natively support TimeSpan ordering
        var schedulesList = await schedulesQuery.ToListAsync();
        var sortedSchedules = schedulesList
            .OrderBy(s => s.Doctor?.FullName)
            .ThenBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToList();

        return View(sortedSchedules);
    }
}
