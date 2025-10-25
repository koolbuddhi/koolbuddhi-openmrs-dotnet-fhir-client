using System.Collections.Generic;

namespace BistecCare.Integration.Fhir
{
    public class ProviderCapabilities
    {
        public bool SupportsCreate { get; set; }
        public bool SupportsRead { get; set; }
        public bool SupportsUpdate { get; set; }
        public bool SupportsDelete { get; set; }
        public bool SupportsSearch { get; set; }
        public bool SupportsSubscriptions { get; set; }
        public List<string> SupportedSearchParameters { get; set; } = new();
        public string FhirVersion { get; set; } = "4.0.1";
    }
}