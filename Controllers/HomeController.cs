using System.Diagnostics;
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Route non-admin roles directly to their dedicated portals
        if (User.IsInRole("Patient"))
        {
            return RedirectToAction("Directory", "PatientPortal");
        }

        if (User.IsInRole("Doctor"))
        {
            return RedirectToAction("Index", "DoctorPortal");
        }

        if (User.IsInRole("Receptionist"))
        {
            return RedirectToAction("Index", "ReceptionistPortal");
        }

        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var today = DateTime.Now.Date;
        var tomorrow = today.AddDays(1);

        // Database-level aggregations for KPI cards
        ViewBag.TotalSpecialties = await _context.Specialties.CountAsync();
        ViewBag.TotalDoctors = await _context.Doctors.CountAsync();
        ViewBag.TotalPatients = await _context.Patients.CountAsync();
        ViewBag.TotalAppointments = await _context.Appointments.CountAsync();

        var todaysAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        ViewBag.TodayCount = todaysAppointments.Count;
        ViewBag.TodayPending = todaysAppointments.Count(a => a.Status == AppointmentStatus.Pending);
        ViewBag.TodayConfirmed = todaysAppointments.Count(a => a.Status == AppointmentStatus.Confirmed);
        ViewBag.TodayCompleted = todaysAppointments.Count(a => a.Status == AppointmentStatus.Completed);
        ViewBag.TodayCancelled = todaysAppointments.Count(a => a.Status == AppointmentStatus.Cancelled);

        return View(todaysAppointments);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
