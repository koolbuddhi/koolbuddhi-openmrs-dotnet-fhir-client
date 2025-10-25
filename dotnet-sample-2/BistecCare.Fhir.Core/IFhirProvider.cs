using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Integration.Fhir
{
    public interface IFhirProvider
    {
        string ProviderName { get; }
        FhirProviderType ProviderType { get; }

        Task<Patient> CreatePatientAsync(PatientDto patientData);
        Task<Patient> GetPatientAsync(string patientId);
        Task<Bundle> SearchPatientsAsync(SearchParameters parameters);
        Task<Patient> UpdatePatientAsync(string patientId, PatientDto patientData);
        Task DeletePatientAsync(string patientId);
        Task<ProviderCapabilities> GetCapabilitiesAsync();
        Task<bool> TestConnectionAsync();
    }
}