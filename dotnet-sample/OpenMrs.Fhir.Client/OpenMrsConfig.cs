using System;

namespace OpenMrs.Fhir.Client
{
    public sealed class OpenMrsConfig
    {
        public string FhirBaseUrl { get; }
        public string Username { get; }
        public string Password { get; }
        public string? IdentifierSystem { get; }
        public string? IdentifierValue { get; }
        public string? OpenMrsRootUrl { get; }
        public string? IdGenSourceUuid { get; }
        public string? LocationUuid { get; }

        public static OpenMrsConfig LoadFromEnv()
        {
            var cfg = new OpenMrsConfig(
                fhirBaseUrl: Environment.GetEnvironmentVariable("OPENMRS_FHIR_BASE_URL") ?? string.Empty,
                username: Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? string.Empty,
                password: Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? string.Empty,
                identifierSystem: Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SYSTEM"),
                identifierValue: Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_VALUE"),
                openMrsRootUrl: Environment.GetEnvironmentVariable("OPENMRS_ROOT_URL"),
                idGenSourceUuid: Environment.GetEnvironmentVariable("OPENMRS_IDGEN_SOURCE_UUID"),
                locationUuid: Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID")
            );

            if (string.IsNullOrWhiteSpace(cfg.FhirBaseUrl))
                throw new InvalidOperationException("Missing env var OPENMRS_FHIR_BASE_URL");
            if (string.IsNullOrWhiteSpace(cfg.Username))
                throw new InvalidOperationException("Missing env var OPENMRS_USERNAME");
            if (string.IsNullOrWhiteSpace(cfg.Password))
                throw new InvalidOperationException("Missing env var OPENMRS_PASSWORD");

            return cfg;
        }

        private OpenMrsConfig(
            string fhirBaseUrl,
            string username,
            string password,
            string? identifierSystem,
            string? identifierValue,
            string? openMrsRootUrl,
            string? idGenSourceUuid,
            string? locationUuid)
        {
            FhirBaseUrl = fhirBaseUrl;
            Username = username;
            Password = password;
            IdentifierSystem = identifierSystem;
            IdentifierValue = identifierValue;
            OpenMrsRootUrl = openMrsRootUrl;
            IdGenSourceUuid = idGenSourceUuid;
            LocationUuid = locationUuid;
        }
    }
}