using System;
using System.Collections.Generic;
using BistecCare.Integration.Fhir;

namespace BistecCare.Integration.Fhir.Providers
{
    public class FhirProviderFactory : IFhirProviderFactory
    {
        private readonly Dictionary<string, FhirProviderProfile> _profiles;

        public FhirProviderFactory(Dictionary<string, FhirProviderProfile> profiles)
        {
            _profiles = profiles ?? new Dictionary<string, FhirProviderProfile>(StringComparer.OrdinalIgnoreCase);
        }

        public IFhirProvider CreateProvider(FhirProviderType providerType)
        {
            // For type-based creation, require minimal settings via environment or defaults
            switch (providerType)
            {
                case FhirProviderType.OpenMrsRest:
                    var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
                    var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                    var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                    var config = new OpenMrsConfig { Username = username, Password = password };
                    return new OpenMrsRestProvider(baseUrl, config);
                default:
                    throw new NotSupportedException($"Provider type {providerType} not supported in factory.");
            }
        }

        public IFhirProvider CreateProvider(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName))
                throw new ArgumentException("Profile name cannot be null or empty", nameof(profileName));

            if (!_profiles.TryGetValue(profileName, out var profile))
                throw new KeyNotFoundException($"Profile '{profileName}' not found.");

            switch (profile.Type)
            {
                case FhirProviderType.OpenMrsRest:
                    var username = profile.Authentication?.Username ?? Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                    var password = profile.Authentication?.Password ?? Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                    var config = new OpenMrsConfig { Username = username, Password = password };
                    return new OpenMrsRestProvider(profile.BaseUrl, config);
                default:
                    throw new NotSupportedException($"Profile type {profile.Type} not supported in factory.");
            }
        }
    }
}