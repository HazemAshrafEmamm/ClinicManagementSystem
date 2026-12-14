using System.ComponentModel.DataAnnotations;
using ClinicManagementSystem.Models;

namespace ClinicManagementSystem.ViewModels;

public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "تاريخ ووقت الموعد مطلوب")]
    [Display(Name = "تاريخ الموعد")]
    public DateTime AppointmentDate { get; set; }

    [Display(Name = "المدة (بالدقائق)")]
    public int Duration { get; set; } = 30;

    [Display(Name = "حالة الموعد")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500, ErrorMessage = "الملاحظات لا يمكن أن تتجاوز 500 حرف")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "يرجى اختيار المريض")]
    [Display(Name = "المريض")]
    public int PatientId { get; set; }

    [Required(ErrorMessage = "يرجى اختيار الطبيب")]
    [Display(Name = "الطبيب")]
    public int DoctorId { get; set; }
}
