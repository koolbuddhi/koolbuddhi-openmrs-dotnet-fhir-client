using System.Collections.Generic;

namespace BistecCare.Integration.Fhir
{
    public class FhirProviderProfile
    {
        public string Name { get; set; }
        public FhirProviderType Type { get; set; }
        public string BaseUrl { get; set; }
        public AuthenticationConfig Authentication { get; set; }
        public Dictionary<string, string> Settings { get; set; } = new();
    }

    public class AuthenticationConfig
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string Token { get; set; }
    }
}