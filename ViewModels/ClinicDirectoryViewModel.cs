using ClinicManagementSystem.Models;

namespace ClinicManagementSystem.ViewModels;

public class ClinicDirectoryViewModel
{
    public string? SearchQuery { get; set; }
    public int? SelectedSpecialtyId { get; set; }
    public List<Specialty> Specialties { get; set; } = [];
    public List<Doctor> Doctors { get; set; } = [];
    public int TotalSpecialtiesCount { get; set; }
    public int TotalDoctorsCount { get; set; }
}
