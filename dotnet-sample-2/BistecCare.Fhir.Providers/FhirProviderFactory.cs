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
                    {
                        var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
                        var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                        var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                        var config = new OpenMrsConfig
                        {
                            Username = username,
                            Password = password,
                            IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                            LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                            IdentifierSourceUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SOURCE_UUID"),
                            UseIdGenApi = (Environment.GetEnvironmentVariable("OPENMRS_USE_IDGEN_API") ?? "false").Equals("true", StringComparison.OrdinalIgnoreCase)
                        };
                        return new OpenMrsRestProvider(baseUrl, config);
                    }
                case FhirProviderType.OpenMrsFhir:
                    {
                        var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
                        var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                        var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                        var config = new OpenMrsConfig
                        {
                            Username = username,
                            Password = password,
                            IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                            LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                            IdentifierSourceUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SOURCE_UUID"),
                            UseIdGenApi = (Environment.GetEnvironmentVariable("OPENMRS_USE_IDGEN_API") ?? "false").Equals("true", StringComparison.OrdinalIgnoreCase)
                        };
                        return new OpenMrsFhirProvider(baseUrl, config);
                    }
                default:
                    throw new ArgumentOutOfRangeException(nameof(providerType), providerType, null);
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
                    {
                        var username = profile.Authentication?.Username ?? Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                        var password = profile.Authentication?.Password ?? Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                        var config = new OpenMrsConfig
                        {
                            Username = username,
                            Password = password,
                            IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                            LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                            IdentifierSourceUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SOURCE_UUID"),
                            UseIdGenApi = (Environment.GetEnvironmentVariable("OPENMRS_USE_IDGEN_API") ?? "false").Equals("true", StringComparison.OrdinalIgnoreCase)
                        };
                        return new OpenMrsRestProvider(profile.BaseUrl ?? "http://localhost:8080/openmrs", config);
                    }
                case FhirProviderType.OpenMrsFhir:
                    {
                        var username = profile.Authentication?.Username ?? Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
                        var password = profile.Authentication?.Password ?? Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
                        var config = new OpenMrsConfig
                        {
                            Username = username,
                            Password = password,
                            IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                            LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                            IdentifierSourceUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SOURCE_UUID"),
                            UseIdGenApi = (Environment.GetEnvironmentVariable("OPENMRS_USE_IDGEN_API") ?? "false").Equals("true", StringComparison.OrdinalIgnoreCase)
                        };
                        return new OpenMrsFhirProvider(profile.BaseUrl ?? "http://localhost:8080/openmrs", config);
                    }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}