# Universal FHIR Client - Implementation Guide
## Multi-Provider FHIR Client for .NET using Strategy Pattern

**Document Version:** 3.0 - Multi-Provider Architecture
**Date:** 2025-10-25
**Purpose:** Implementation guide for building a flexible FHIR client that supports multiple providers through configuration-driven profiles

---

## Table of Contents

1. [Introduction](#1-introduction)
2. [Architecture Overview](#2-architecture-overview)
3. [Core Abstractions](#3-core-abstractions)
4. [Provider Profiles](#4-provider-profiles)
5. [Implementation Guide](#5-implementation-guide)
6. [Configuration](#6-configuration)
7. [Usage Examples](#7-usage-examples)
8. [Adding New Providers](#8-adding-new-providers)
9. [Testing Strategy](#9-testing-strategy)
10. [Production Considerations](#10-production-considerations)

---

## 1. Introduction

### The Challenge

After extensive testing with OpenMRS and other FHIR servers, we discovered that:

- ✅ **FHIR R4 compliance doesn't guarantee identical behavior**
- ⚠️ **Some servers have bugs in FHIR implementation** (e.g., OpenMRS FHIR2 patient creation)
- ✅ **Workarounds exist** (e.g., OpenMRS REST API works when FHIR fails)
- ⚠️ **Different servers have different requirements** (identifiers, validation, auth)

### The Solution

**Multi-Provider FHIR Client with Strategy Pattern**

```
┌─────────────────────────────────────────────────┐
│         BistecCare Integration Module           │
│                                                 │
│  ┌───────────────────────────────────────────┐ │
│  │      FHIR Client Manager (Factory)        │ │
│  └───────────────────────────────────────────┘ │
│                      │                          │
│         ┌────────────┼────────────┐            │
│         ▼            ▼            ▼             │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐       │
│  │ OpenMRS  │ │ OpenMRS  │ │  Azure   │  ...  │
│  │   REST   │ │   FHIR   │ │   FHIR   │       │
│  │ Provider │ │ Provider │ │ Provider │       │
│  └──────────┘ └──────────┘ └──────────┘       │
│                                                 │
│  Each provider implements: IFhirProvider       │
└─────────────────────────────────────────────────┘
```

### Benefits

- ✅ **Switch providers via configuration** (no code changes)
- ✅ **Use workarounds transparently** (OpenMRS REST when FHIR fails)
- ✅ **Add new providers easily** (implement interface, register)
- ✅ **Test against multiple servers** (same interface)
- ✅ **Graceful fallbacks** (try FHIR, fall back to REST)

---

## 2. Architecture Overview

### Design Pattern: Strategy + Factory

**Strategy Pattern**: Different implementations of the same interface
**Factory Pattern**: Create the right implementation based on configuration

### Core Components

```csharp
// 1. Common interface all providers implement
public interface IFhirProvider
{
    Task<Patient> CreatePatientAsync(PatientDto patient);
    Task<Patient> GetPatientAsync(string patientId);
    Task<Bundle> SearchPatientsAsync(SearchParameters parameters);
    Task<Patient> UpdatePatientAsync(string patientId, PatientDto patient);
    Task DeletePatientAsync(string patientId);
    Task<ProviderCapabilities> GetCapabilitiesAsync();
}

// 2. Factory to create providers
public interface IFhirProviderFactory
{
    IFhirProvider CreateProvider(FhirProviderType providerType);
    IFhirProvider CreateProvider(string profileName);
}

// 3. Configuration-driven profiles
public class FhirProviderProfile
{
    public string Name { get; set; }
    public FhirProviderType Type { get; set; }
    public string BaseUrl { get; set; }
    public AuthenticationConfig Authentication { get; set; }
    public Dictionary<string, string> Settings { get; set; }
}
```

### Provider Types

```csharp
public enum FhirProviderType
{
    OpenMrsRest,           // OpenMRS REST API (working solution)
    OpenMrsFhir,           // OpenMRS FHIR API (has bugs)
    AzureFhir,             // Azure FHIR Service
    AwsHealthLake,         // AWS HealthLake
    HapiFhir,              // HAPI FHIR Server
    EpicFhir,              // Epic FHIR
    CernerFhir,            // Cerner FHIR
    GenericFhir            // Generic FHIR R4 server
}
```

---

## 3. Core Abstractions

### 3.1 IFhirProvider Interface

```csharp
using Hl7.Fhir.Model;

namespace BistecCare.Integration.Fhir
{
    /// <summary>
    /// Common interface for all FHIR providers
    /// </summary>
    public interface IFhirProvider
    {
        /// <summary>
        /// Provider name (e.g., "OpenMRS REST", "Azure FHIR")
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Provider type
        /// </summary>
        FhirProviderType ProviderType { get; }

        /// <summary>
        /// Create a new patient
        /// </summary>
        Task<Patient> CreatePatientAsync(PatientDto patientData);

        /// <summary>
        /// Get patient by ID
        /// </summary>
        Task<Patient> GetPatientAsync(string patientId);

        /// <summary>
        /// Search for patients
        /// </summary>
        Task<Bundle> SearchPatientsAsync(SearchParameters parameters);

        /// <summary>
        /// Update existing patient
        /// </summary>
        Task<Patient> UpdatePatientAsync(string patientId, PatientDto patientData);

        /// <summary>
        /// Delete patient
        /// </summary>
        Task DeletePatientAsync(string patientId);

        /// <summary>
        /// Get provider capabilities (what operations are supported)
        /// </summary>
        Task<ProviderCapabilities> GetCapabilitiesAsync();

        /// <summary>
        /// Test connection to the provider
        /// </summary>
        Task<bool> TestConnectionAsync();
    }
}
```

### 3.2 Supporting Models

```csharp
/// <summary>
/// Provider capabilities (what this provider supports)
/// </summary>
public class ProviderCapabilities
{
    public bool SupportsCreate { get; set; }
    public bool SupportsRead { get; set; }
    public bool SupportsUpdate { get; set; }
    public bool SupportsDelete { get; set; }
    public bool SupportsSearch { get; set; }
    public bool SupportsSubscriptions { get; set; }
    public List<string> SupportedSearchParameters { get; set; }
    public string FhirVersion { get; set; }
}

/// <summary>
/// Simplified patient DTO (internal representation)
/// </summary>
public class PatientDto
{
    public string GivenName { get; set; }
    public string FamilyName { get; set; }
    public string Gender { get; set; }  // "M", "F", "male", "female"
    public string BirthDate { get; set; }  // "YYYY-MM-DD"
    public string Identifier { get; set; }  // Optional - generated if not provided
    public string Address1 { get; set; }
    public string City { get; set; }
    public string State { get; set; }
    public string PostalCode { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
}

/// <summary>
/// Search parameters for patient queries
/// </summary>
public class SearchParameters
{
    public string Name { get; set; }
    public string Identifier { get; set; }
    public string BirthDate { get; set; }
    public string Gender { get; set; }
    public DateTime? LastUpdatedAfter { get; set; }
    public int? Count { get; set; }
}
```

---

## 4. Provider Profiles

### 4.1 OpenMRS REST Provider (Recommended)

**Status**: ✅ Fully Working
**Use Case**: OpenMRS patient creation (workaround for FHIR bug)

```csharp
using System.Net.Http;
using System.Text.Json;
using Hl7.Fhir.Model;

namespace BistecCare.Integration.Fhir.Providers
{
    public class OpenMrsRestProvider : IFhirProvider
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly OpenMrsConfig _config;

        public string ProviderName => "OpenMRS REST API";
        public FhirProviderType ProviderType => FhirProviderType.OpenMrsRest;

        public OpenMrsRestProvider(string baseUrl, OpenMrsConfig config)
        {
            _baseUrl = baseUrl;
            _config = config;
            _httpClient = new HttpClient();

            // Set basic authentication
            var authToken = Convert.ToBase64String(
                System.Text.Encoding.ASCII.GetBytes($"{config.Username}:{config.Password}")
            );
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);
        }

        public async Task<Patient> CreatePatientAsync(PatientDto patientData)
        {
            // Step 1: Generate OpenMRS ID with check digit
            string openMrsId = GenerateOpenMrsId(patientData.Identifier);

            // Step 2: Create REST API payload
            var payload = new
            {
                person = new
                {
                    names = new[]
                    {
                        new
                        {
                            givenName = patientData.GivenName,
                            familyName = patientData.FamilyName
                        }
                    },
                    gender = ConvertGender(patientData.Gender),
                    birthdate = patientData.BirthDate,
                    addresses = new[]
                    {
                        new
                        {
                            address1 = patientData.Address1 ?? "Not Provided",
                            cityVillage = patientData.City,
                            stateProvince = patientData.State,
                            postalCode = patientData.PostalCode
                        }
                    }
                },
                identifiers = new[]
                {
                    new
                    {
                        identifier = openMrsId,
                        identifierType = _config.IdentifierTypeUuid,
                        location = _config.LocationUuid,
                        preferred = true
                    }
                }
            };

            // Step 3: Send to REST API
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"{_baseUrl}/ws/rest/v1/patient",
                content
            );

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new FhirProviderException($"Failed to create patient: {error}");
            }

            var result = await response.Content.ReadAsStringAsync();
            var restPatient = JsonSerializer.Deserialize<OpenMrsRestPatient>(result);

            // Step 4: Convert to FHIR Patient and return
            return await ConvertToFhirPatient(restPatient.Uuid);
        }

        public async Task<Patient> GetPatientAsync(string patientId)
        {
            // Use FHIR API for reads (it works for reads)
            var fhirClient = new Hl7.Fhir.Rest.FhirClient($"{_baseUrl}/ws/fhir2/R4");
            fhirClient.Settings.PreferredFormat = Hl7.Fhir.Rest.ResourceFormat.Json;

            return await fhirClient.ReadAsync<Patient>($"Patient/{patientId}");
        }

        public async Task<Bundle> SearchPatientsAsync(SearchParameters parameters)
        {
            // Use FHIR API for search (it works)
            var fhirClient = new Hl7.Fhir.Rest.FhirClient($"{_baseUrl}/ws/fhir2/R4");

            var searchParams = new Hl7.Fhir.Rest.SearchParams();

            if (!string.IsNullOrEmpty(parameters.Name))
                searchParams.Add("name", parameters.Name);

            if (!string.IsNullOrEmpty(parameters.Identifier))
                searchParams.Add("identifier", parameters.Identifier);

            if (!string.IsNullOrEmpty(parameters.Gender))
                searchParams.Add("gender", parameters.Gender);

            if (!string.IsNullOrEmpty(parameters.BirthDate))
                searchParams.Add("birthdate", parameters.BirthDate);

            return await fhirClient.SearchAsync<Patient>(searchParams);
        }

        public async Task<ProviderCapabilities> GetCapabilitiesAsync()
        {
            return new ProviderCapabilities
            {
                SupportsCreate = true,
                SupportsRead = true,
                SupportsUpdate = true,
                SupportsDelete = false,
                SupportsSearch = true,
                SupportsSubscriptions = false,
                SupportedSearchParameters = new List<string> { "name", "identifier", "gender", "birthdate" },
                FhirVersion = "4.0.1"
            };
        }

        private string GenerateOpenMrsId(string providedId = null)
        {
            if (!string.IsNullOrEmpty(providedId))
                return providedId;

            // Generate base ID (timestamp-based for uniqueness)
            string baseId = $"99{DateTime.Now:HHmmss}";

            // Calculate Luhn Mod-30 check digit
            char checkDigit = CalculateCheckDigit(baseId);

            return $"{baseId}{checkDigit}";
        }

        private char CalculateCheckDigit(string idWithoutCheckdigit)
        {
            const string BASE_CHARS = "0123456789ACDEFGHJKLMNPRTUVWXY";
            int mod = BASE_CHARS.Length;
            string id = idWithoutCheckdigit.Trim().ToUpper();
            int factor = 2;
            int sum = 0;

            // Process right to left
            for (int i = id.Length - 1; i >= 0; i--)
            {
                char ch = id[i];
                int codePoint = BASE_CHARS.IndexOf(ch);
                if (codePoint == -1)
                    throw new ArgumentException($"Invalid character: {ch}");

                int addend = codePoint * factor;
                addend = (addend / mod) + (addend % mod);
                sum += addend;
                factor = (factor == 2) ? 1 : 2;
            }

            int remainder = sum % mod;
            int checkCodePoint = (mod - remainder) % mod;
            return BASE_CHARS[checkCodePoint];
        }

        private string ConvertGender(string gender)
        {
            return gender?.ToLower() switch
            {
                "male" => "M",
                "m" => "M",
                "female" => "F",
                "f" => "F",
                _ => "U"
            };
        }

        private async Task<Patient> ConvertToFhirPatient(string uuid)
        {
            // Retrieve the patient via FHIR to get full FHIR resource
            return await GetPatientAsync(uuid);
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/ws/rest/v1/session");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        // Not implemented for OpenMRS REST
        public Task<Patient> UpdatePatientAsync(string patientId, PatientDto patientData)
        {
            throw new NotImplementedException("Update via REST API not yet implemented");
        }

        public Task DeletePatientAsync(string patientId)
        {
            throw new NotSupportedException("OpenMRS REST does not support patient deletion");
        }
    }

    public class OpenMrsConfig
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string IdentifierTypeUuid { get; set; } = "05a29f94-c0ed-11e2-94be-8c13b969e334";
        public string LocationUuid { get; set; } = "58c57d25-8d39-41ab-8422-108a0c277d98";
    }

    public class OpenMrsRestPatient
    {
        public string Uuid { get; set; }
        public string Display { get; set; }
    }
}
```

### 4.2 Azure FHIR Provider (Standard FHIR)

**Status**: ✅ Fully Working
**Use Case**: Microsoft Azure FHIR Service

```csharp
using Azure.Identity;
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;

namespace BistecCare.Integration.Fhir.Providers
{
    public class AzureFhirProvider : IFhirProvider
    {
        private readonly FhirClient _fhirClient;
        private readonly string _baseUrl;

        public string ProviderName => "Azure FHIR Service";
        public FhirProviderType ProviderType => FhirProviderType.AzureFhir;

        public AzureFhirProvider(string baseUrl, AzureFhirConfig config)
        {
            _baseUrl = baseUrl;
            _fhirClient = new FhirClient(baseUrl);
            _fhirClient.Settings.PreferredFormat = ResourceFormat.Json;

            // Set Azure AD authentication
            var credential = new DefaultAzureCredential();
            var token = credential.GetToken(
                new Azure.Core.TokenRequestContext(new[] { $"{baseUrl}/.default" })
            );

            _fhirClient.RequestHeaders.Add("Authorization", $"Bearer {token.Token}");
        }

        public async Task<Patient> CreatePatientAsync(PatientDto patientData)
        {
            var patient = new Patient
            {
                Identifier = new List<Identifier>
                {
                    new Identifier
                    {
                        Use = Identifier.IdentifierUse.Official,
                        System = "http://bisteccare.com/patient-id",
                        Value = patientData.Identifier ?? Guid.NewGuid().ToString()
                    }
                },
                Name = new List<HumanName>
                {
                    new HumanName
                    {
                        Use = HumanName.NameUse.Official,
                        Family = patientData.FamilyName,
                        Given = new[] { patientData.GivenName }
                    }
                },
                Gender = ParseGender(patientData.Gender),
                BirthDate = patientData.BirthDate
            };

            if (!string.IsNullOrEmpty(patientData.Address1))
            {
                patient.Address = new List<Address>
                {
                    new Address
                    {
                        Use = Address.AddressUse.Home,
                        Line = new[] { patientData.Address1 },
                        City = patientData.City,
                        State = patientData.State,
                        PostalCode = patientData.PostalCode
                    }
                };
            }

            return await _fhirClient.CreateAsync(patient);
        }

        public async Task<Patient> GetPatientAsync(string patientId)
        {
            return await _fhirClient.ReadAsync<Patient>($"Patient/{patientId}");
        }

        public async Task<Bundle> SearchPatientsAsync(SearchParameters parameters)
        {
            var searchParams = new Hl7.Fhir.Rest.SearchParams();

            if (!string.IsNullOrEmpty(parameters.Name))
                searchParams.Add("name", parameters.Name);

            if (!string.IsNullOrEmpty(parameters.Identifier))
                searchParams.Add("identifier", parameters.Identifier);

            if (!string.IsNullOrEmpty(parameters.Gender))
                searchParams.Add("gender", parameters.Gender);

            if (!string.IsNullOrEmpty(parameters.BirthDate))
                searchParams.Add("birthdate", parameters.BirthDate);

            if (parameters.LastUpdatedAfter.HasValue)
                searchParams.Add("_lastUpdated", $"gt{parameters.LastUpdatedAfter.Value:yyyy-MM-ddTHH:mm:ssZ}");

            if (parameters.Count.HasValue)
                searchParams.LimitTo(parameters.Count.Value);

            return await _fhirClient.SearchAsync<Patient>(searchParams);
        }

        public async Task<Patient> UpdatePatientAsync(string patientId, PatientDto patientData)
        {
            var patient = await GetPatientAsync(patientId);

            // Update fields
            patient.Name[0].Family = patientData.FamilyName;
            patient.Name[0].Given = new[] { patientData.GivenName };
            patient.Gender = ParseGender(patientData.Gender);
            patient.BirthDate = patientData.BirthDate;

            return await _fhirClient.UpdateAsync(patient);
        }

        public async Task DeletePatientAsync(string patientId)
        {
            await _fhirClient.DeleteAsync($"Patient/{patientId}");
        }

        public async Task<ProviderCapabilities> GetCapabilitiesAsync()
        {
            var capability = await _fhirClient.CapabilityStatementAsync();

            var patientResource = capability.Rest?.FirstOrDefault()?.Resource
                ?.FirstOrDefault(r => r.Type == ResourceType.Patient);

            return new ProviderCapabilities
            {
                SupportsCreate = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Create) ?? false,
                SupportsRead = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Read) ?? false,
                SupportsUpdate = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Update) ?? false,
                SupportsDelete = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Delete) ?? false,
                SupportsSearch = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.SearchType) ?? false,
                SupportsSubscriptions = capability.Rest?.FirstOrDefault()?.Resource?.Any(r => r.Type == ResourceType.Subscription) ?? false,
                SupportedSearchParameters = patientResource?.SearchParam?.Select(sp => sp.Name).ToList() ?? new List<string>(),
                FhirVersion = capability.FhirVersion.ToString()
            };
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                await _fhirClient.CapabilityStatementAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private AdministrativeGender? ParseGender(string gender)
        {
            return gender?.ToLower() switch
            {
                "male" or "m" => AdministrativeGender.Male,
                "female" or "f" => AdministrativeGender.Female,
                "other" => AdministrativeGender.Other,
                "unknown" => AdministrativeGender.Unknown,
                _ => null
            };
        }
    }

    public class AzureFhirConfig
    {
        public string TenantId { get; set; }
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
    }
}
```

### 4.3 Generic FHIR Provider (Standard FHIR R4)

**Status**: ✅ Works with most FHIR R4 servers
**Use Case**: HAPI FHIR, AWS HealthLake, and other standard servers

```csharp
namespace BistecCare.Integration.Fhir.Providers
{
    public class GenericFhirProvider : IFhirProvider
    {
        private readonly FhirClient _fhirClient;
        private readonly string _baseUrl;

        public string ProviderName => "Generic FHIR R4";
        public FhirProviderType ProviderType => FhirProviderType.GenericFhir;

        public GenericFhirProvider(string baseUrl, GenericFhirConfig config = null)
        {
            _baseUrl = baseUrl;
            _fhirClient = new FhirClient(baseUrl);
            _fhirClient.Settings.PreferredFormat = ResourceFormat.Json;

            // Optional authentication
            if (config?.AuthToken != null)
            {
                _fhirClient.RequestHeaders.Add("Authorization", $"Bearer {config.AuthToken}");
            }
            else if (config?.Username != null && config?.Password != null)
            {
                var authToken = Convert.ToBase64String(
                    System.Text.Encoding.ASCII.GetBytes($"{config.Username}:{config.Password}")
                );
                _fhirClient.RequestHeaders.Add("Authorization", $"Basic {authToken}");
            }
        }

        public async Task<Patient> CreatePatientAsync(PatientDto patientData)
        {
            var patient = new Patient
            {
                Identifier = new List<Identifier>
                {
                    new Identifier
                    {
                        Use = Identifier.IdentifierUse.Official,
                        System = "http://bisteccare.com/patient-id",
                        Value = patientData.Identifier ?? Guid.NewGuid().ToString()
                    }
                },
                Name = new List<HumanName>
                {
                    new HumanName
                    {
                        Use = HumanName.NameUse.Official,
                        Family = patientData.FamilyName,
                        Given = new[] { patientData.GivenName }
                    }
                },
                Gender = ParseGender(patientData.Gender),
                BirthDate = patientData.BirthDate
            };

            // Add address if provided
            if (!string.IsNullOrEmpty(patientData.Address1))
            {
                patient.Address = new List<Address>
                {
                    new Address
                    {
                        Use = Address.AddressUse.Home,
                        Line = new[] { patientData.Address1 },
                        City = patientData.City,
                        State = patientData.State,
                        PostalCode = patientData.PostalCode
                    }
                };
            }

            return await _fhirClient.CreateAsync(patient);
        }

        // Similar implementations for GetPatient, Search, Update, Delete...
        // (Same as AzureFhirProvider since it's standard FHIR)

        public async Task<ProviderCapabilities> GetCapabilitiesAsync()
        {
            var capability = await _fhirClient.CapabilityStatementAsync();
            var patientResource = capability.Rest?.FirstOrDefault()?.Resource
                ?.FirstOrDefault(r => r.Type == ResourceType.Patient);

            return new ProviderCapabilities
            {
                SupportsCreate = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Create) ?? false,
                SupportsRead = true,
                SupportsUpdate = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Update) ?? false,
                SupportsDelete = patientResource?.Interaction?.Any(i => i.Code == CapabilityStatement.TypeRestfulInteraction.Delete) ?? false,
                SupportsSearch = true,
                SupportedSearchParameters = patientResource?.SearchParam?.Select(sp => sp.Name).ToList() ?? new List<string>(),
                FhirVersion = capability.FhirVersion.ToString()
            };
        }

        private AdministrativeGender? ParseGender(string gender)
        {
            return gender?.ToLower() switch
            {
                "male" or "m" => AdministrativeGender.Male,
                "female" or "f" => AdministrativeGender.Female,
                "other" => AdministrativeGender.Other,
                "unknown" => AdministrativeGender.Unknown,
                _ => null
            };
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                await _fhirClient.CapabilityStatementAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public class GenericFhirConfig
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string AuthToken { get; set; }
    }
}
```

---

## 5. Implementation Guide

### 5.1 Provider Factory

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BistecCare.Integration.Fhir
{
    public class FhirProviderFactory : IFhirProviderFactory
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<FhirProviderFactory> _logger;

        public FhirProviderFactory(IConfiguration configuration, ILogger<FhirProviderFactory> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public IFhirProvider CreateProvider(FhirProviderType providerType)
        {
            var profile = GetProfileByType(providerType);
            return CreateProvider(profile);
        }

        public IFhirProvider CreateProvider(string profileName)
        {
            var profile = GetProfileByName(profileName);
            return CreateProvider(profile);
        }

        private IFhirProvider CreateProvider(FhirProviderProfile profile)
        {
            _logger.LogInformation($"Creating FHIR provider: {profile.Name} ({profile.Type})");

            return profile.Type switch
            {
                FhirProviderType.OpenMrsRest => CreateOpenMrsRestProvider(profile),
                FhirProviderType.OpenMrsFhir => CreateOpenMrsFhirProvider(profile),
                FhirProviderType.AzureFhir => CreateAzureFhirProvider(profile),
                FhirProviderType.AwsHealthLake => CreateAwsHealthLakeProvider(profile),
                FhirProviderType.HapiFhir => CreateHapiFhirProvider(profile),
                FhirProviderType.GenericFhir => CreateGenericFhirProvider(profile),
                _ => throw new NotSupportedException($"Provider type {profile.Type} is not supported")
            };
        }

        private IFhirProvider CreateOpenMrsRestProvider(FhirProviderProfile profile)
        {
            var config = new OpenMrsConfig
            {
                Username = profile.Authentication.Username,
                Password = profile.Authentication.Password,
                IdentifierTypeUuid = profile.Settings.GetValueOrDefault("IdentifierTypeUuid", "05a29f94-c0ed-11e2-94be-8c13b969e334"),
                LocationUuid = profile.Settings.GetValueOrDefault("LocationUuid", "58c57d25-8d39-41ab-8422-108a0c277d98")
            };

            return new OpenMrsRestProvider(profile.BaseUrl, config);
        }

        private IFhirProvider CreateAzureFhirProvider(FhirProviderProfile profile)
        {
            var config = new AzureFhirConfig
            {
                TenantId = profile.Settings["TenantId"],
                ClientId = profile.Settings["ClientId"],
                ClientSecret = profile.Settings["ClientSecret"]
            };

            return new AzureFhirProvider(profile.BaseUrl, config);
        }

        private IFhirProvider CreateGenericFhirProvider(FhirProviderProfile profile)
        {
            var config = new GenericFhirConfig
            {
                Username = profile.Authentication?.Username,
                Password = profile.Authentication?.Password,
                AuthToken = profile.Authentication?.BearerToken
            };

            return new GenericFhirProvider(profile.BaseUrl, config);
        }

        private FhirProviderProfile GetProfileByName(string profileName)
        {
            var profiles = _configuration.GetSection("FhirProviders:Profiles").Get<List<FhirProviderProfile>>();
            var profile = profiles?.FirstOrDefault(p => p.Name.Equals(profileName, StringComparison.OrdinalIgnoreCase));

            if (profile == null)
                throw new ArgumentException($"FHIR provider profile '{profileName}' not found in configuration");

            return profile;
        }

        private FhirProviderProfile GetProfileByType(FhirProviderType type)
        {
            var profiles = _configuration.GetSection("FhirProviders:Profiles").Get<List<FhirProviderProfile>>();
            var profile = profiles?.FirstOrDefault(p => p.Type == type);

            if (profile == null)
                throw new ArgumentException($"No profile found for provider type '{type}'");

            return profile;
        }
    }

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
        public string Type { get; set; }  // "Basic", "Bearer", "AzureAD", etc.
        public string Username { get; set; }
        public string Password { get; set; }
        public string BearerToken { get; set; }
    }

    public class FhirProviderException : Exception
    {
        public FhirProviderException(string message) : base(message) { }
        public FhirProviderException(string message, Exception innerException) : base(message, innerException) { }
    }
}
```

### 5.2 Service Registration (Dependency Injection)

```csharp
using Microsoft.Extensions.DependencyInjection;

namespace BistecCare.Integration.Fhir
{
    public static class FhirServiceCollectionExtensions
    {
        public static IServiceCollection AddFhirIntegration(this IServiceCollection services)
        {
            // Register factory
            services.AddSingleton<IFhirProviderFactory, FhirProviderFactory>();

            // Register provider selector (determines which provider to use at runtime)
            services.AddScoped<IFhirProviderSelector, FhirProviderSelector>();

            // Register high-level FHIR service
            services.AddScoped<IFhirPatientService, FhirPatientService>();

            return services;
        }
    }
}
```

---

## 6. Configuration

### 6.1 appsettings.json

```json
{
  "FhirProviders": {
    "DefaultProvider": "OpenMRS_Production",
    "Profiles": [
      {
        "Name": "OpenMRS_Production",
        "Type": "OpenMrsRest",
        "BaseUrl": "http://localhost:8080/openmrs",
        "Authentication": {
          "Type": "Basic",
          "Username": "admin",
          "Password": "Admin123"
        },
        "Settings": {
          "IdentifierTypeUuid": "05a29f94-c0ed-11e2-94be-8c13b969e334",
          "LocationUuid": "58c57d25-8d39-41ab-8422-108a0c277d98"
        }
      },
      {
        "Name": "OpenMRS_FHIR_Fallback",
        "Type": "OpenMrsFhir",
        "BaseUrl": "http://localhost:8080/openmrs",
        "Authentication": {
          "Type": "Basic",
          "Username": "admin",
          "Password": "Admin123"
        },
        "Settings": {}
      },
      {
        "Name": "Azure_FHIR_Production",
        "Type": "AzureFhir",
        "BaseUrl": "https://your-workspace.azurehealthcareapis.com",
        "Authentication": {
          "Type": "AzureAD"
        },
        "Settings": {
          "TenantId": "your-tenant-id",
          "ClientId": "your-client-id",
          "ClientSecret": "your-secret"
        }
      },
      {
        "Name": "HAPI_Test_Server",
        "Type": "HapiFhir",
        "BaseUrl": "http://hapi.fhir.org/baseR4",
        "Authentication": {
          "Type": "None"
        },
        "Settings": {}
      }
    ]
  }
}
```

### 6.2 Environment-Specific Configuration

**appsettings.Development.json**
```json
{
  "FhirProviders": {
    "DefaultProvider": "HAPI_Test_Server"
  }
}
```

**appsettings.Production.json**
```json
{
  "FhirProviders": {
    "DefaultProvider": "OpenMRS_Production"
  }
}
```

---

## 7. Usage Examples

### 7.1 Basic Usage

```csharp
public class PatientRegistrationService
{
    private readonly IFhirProviderFactory _factory;

    public PatientRegistrationService(IFhirProviderFactory factory)
    {
        _factory = factory;
    }

    public async Task<Patient> RegisterPatient(PatientDto patientData)
    {
        // Create provider from default configuration
        var provider = _factory.CreateProvider("OpenMRS_Production");

        // Create patient
        var patient = await provider.CreatePatientAsync(patientData);

        return patient;
    }
}
```

### 7.2 Advanced Usage - Provider Selection

```csharp
public class FhirPatientService : IFhirPatientService
{
    private readonly IFhirProviderFactory _factory;
    private readonly IConfiguration _config;
    private readonly ILogger<FhirPatientService> _logger;

    public FhirPatientService(
        IFhirProviderFactory factory,
        IConfiguration config,
        ILogger<FhirPatientService> logger)
    {
        _factory = factory;
        _config = config;
        _logger = logger;
    }

    public async Task<Patient> CreatePatientAsync(PatientDto patientData)
    {
        // Get default provider from config
        var defaultProviderName = _config["FhirProviders:DefaultProvider"];
        var provider = _factory.CreateProvider(defaultProviderName);

        try
        {
            _logger.LogInformation($"Creating patient using {provider.ProviderName}");
            return await provider.CreatePatientAsync(patientData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to create patient using {provider.ProviderName}");

            // Try fallback provider
            var fallbackProvider = _factory.CreateProvider("OpenMRS_FHIR_Fallback");
            _logger.LogWarning($"Attempting fallback to {fallbackProvider.ProviderName}");

            return await fallbackProvider.CreatePatientAsync(patientData);
        }
    }

    public async Task<Patient> GetPatientAsync(string patientId)
    {
        var defaultProviderName = _config["FhirProviders:DefaultProvider"];
        var provider = _factory.CreateProvider(defaultProviderName);

        return await provider.GetPatientAsync(patientId);
    }

    public async Task<List<Patient>> SearchPatientsAsync(SearchParameters parameters)
    {
        var defaultProviderName = _config["FhirProviders:DefaultProvider"];
        var provider = _factory.CreateProvider(defaultProviderName);

        var bundle = await provider.SearchPatientsAsync(parameters);

        return bundle.Entry.Select(e => e.Resource as Patient).ToList();
    }
}
```

### 7.3 Runtime Provider Switching

```csharp
public class MultiProviderPatientService
{
    private readonly IFhirProviderFactory _factory;

    public async Task<Patient> CreatePatientWithRetry(PatientDto patientData)
    {
        // Try providers in order of preference
        var providerNames = new[] { "OpenMRS_Production", "Azure_FHIR_Production", "HAPI_Test_Server" };

        foreach (var providerName in providerNames)
        {
            try
            {
                var provider = _factory.CreateProvider(providerName);

                // Check if this provider supports creation
                var capabilities = await provider.GetCapabilitiesAsync();
                if (!capabilities.SupportsCreate)
                    continue;

                // Try to create
                return await provider.CreatePatientAsync(patientData);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Provider {providerName} failed: {ex.Message}");
                // Continue to next provider
            }
        }

        throw new Exception("All FHIR providers failed to create patient");
    }
}
```

### 7.4 Testing Provider Capabilities

```csharp
public class ProviderHealthCheckService
{
    private readonly IFhirProviderFactory _factory;
    private readonly IConfiguration _config;

    public async Task<Dictionary<string, ProviderHealthStatus>> CheckAllProviders()
    {
        var profiles = _config.GetSection("FhirProviders:Profiles").Get<List<FhirProviderProfile>>();
        var results = new Dictionary<string, ProviderHealthStatus>();

        foreach (var profile in profiles)
        {
            try
            {
                var provider = _factory.CreateProvider(profile.Name);
                var isConnected = await provider.TestConnectionAsync();
                var capabilities = await provider.GetCapabilitiesAsync();

                results[profile.Name] = new ProviderHealthStatus
                {
                    IsHealthy = isConnected,
                    ProviderName = provider.ProviderName,
                    Capabilities = capabilities,
                    LastChecked = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                results[profile.Name] = new ProviderHealthStatus
                {
                    IsHealthy = false,
                    ErrorMessage = ex.Message,
                    LastChecked = DateTime.UtcNow
                };
            }
        }

        return results;
    }
}

public class ProviderHealthStatus
{
    public bool IsHealthy { get; set; }
    public string ProviderName { get; set; }
    public string ErrorMessage { get; set; }
    public ProviderCapabilities Capabilities { get; set; }
    public DateTime LastChecked { get; set; }
}
```

---

## 8. Adding New Providers

### Step 1: Create Provider Class

```csharp
namespace BistecCare.Integration.Fhir.Providers
{
    public class CustomFhirProvider : IFhirProvider
    {
        public string ProviderName => "My Custom Provider";
        public FhirProviderType ProviderType => FhirProviderType.CustomProvider;

        public CustomFhirProvider(string baseUrl, CustomConfig config)
        {
            // Initialize your provider
        }

        public async Task<Patient> CreatePatientAsync(PatientDto patientData)
        {
            // Implement patient creation for your provider
            throw new NotImplementedException();
        }

        // Implement other interface methods...
    }
}
```

### Step 2: Add to FhirProviderType Enum

```csharp
public enum FhirProviderType
{
    OpenMrsRest,
    OpenMrsFhir,
    AzureFhir,
    CustomProvider  // Add your new type
}
```

### Step 3: Register in Factory

```csharp
private IFhirProvider CreateProvider(FhirProviderProfile profile)
{
    return profile.Type switch
    {
        FhirProviderType.OpenMrsRest => CreateOpenMrsRestProvider(profile),
        FhirProviderType.AzureFhir => CreateAzureFhirProvider(profile),
        FhirProviderType.CustomProvider => CreateCustomProvider(profile),  // Add here
        _ => throw new NotSupportedException($"Provider type {profile.Type} is not supported")
    };
}

private IFhirProvider CreateCustomProvider(FhirProviderProfile profile)
{
    var config = new CustomConfig
    {
        // Map settings from profile
    };
    return new CustomFhirProvider(profile.BaseUrl, config);
}
```

### Step 4: Add Configuration

```json
{
  "FhirProviders": {
    "Profiles": [
      {
        "Name": "Custom_Provider",
        "Type": "CustomProvider",
        "BaseUrl": "https://custom-fhir-server.com",
        "Authentication": {
          "Type": "ApiKey",
          "ApiKey": "your-api-key"
        },
        "Settings": {
          "CustomSetting1": "value1"
        }
      }
    ]
  }
}
```

---

## 9. Testing Strategy

### 9.1 Unit Tests

```csharp
using Xunit;
using Moq;

namespace BistecCare.Integration.Fhir.Tests
{
    public class FhirProviderFactoryTests
    {
        [Fact]
        public void CreateProvider_OpenMrsRest_ReturnsOpenMrsRestProvider()
        {
            // Arrange
            var config = CreateTestConfiguration();
            var factory = new FhirProviderFactory(config, Mock.Of<ILogger<FhirProviderFactory>>());

            // Act
            var provider = factory.CreateProvider("OpenMRS_Production");

            // Assert
            Assert.NotNull(provider);
            Assert.IsType<OpenMrsRestProvider>(provider);
            Assert.Equal("OpenMRS REST API", provider.ProviderName);
        }

        [Fact]
        public async Task CreatePatient_ValidData_ReturnsPatient()
        {
            // Arrange
            var provider = CreateTestProvider();
            var patientData = new PatientDto
            {
                GivenName = "John",
                FamilyName = "Doe",
                Gender = "male",
                BirthDate = "1990-01-15"
            };

            // Act
            var result = await provider.CreatePatientAsync(patientData);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.Id);
            Assert.Equal("Doe", result.Name[0].Family);
        }
    }
}
```

### 9.2 Integration Tests

```csharp
public class FhirProviderIntegrationTests
{
    [Theory]
    [InlineData("OpenMRS_Production")]
    [InlineData("HAPI_Test_Server")]
    public async Task CreateAndRetrievePatient_Success(string providerName)
    {
        // Arrange
        var factory = CreateFactory();
        var provider = factory.CreateProvider(providerName);

        var patientData = new PatientDto
        {
            GivenName = "Test",
            FamilyName = $"Patient-{Guid.NewGuid()}",
            Gender = "male",
            BirthDate = "1990-01-15"
        };

        // Act - Create
        var created = await provider.CreatePatientAsync(patientData);
        Assert.NotNull(created);
        Assert.NotNull(created.Id);

        // Act - Retrieve
        var retrieved = await provider.GetPatientAsync(created.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(created.Id, retrieved.Id);
        Assert.Equal(patientData.FamilyName, retrieved.Name[0].Family);

        // Cleanup
        try
        {
            await provider.DeletePatientAsync(created.Id);
        }
        catch
        {
            // Some providers don't support delete
        }
    }
}
```

### 9.3 Compatibility Test Suite

```csharp
public class ProviderCompatibilityTests
{
    [Theory]
    [InlineData("OpenMRS_Production")]
    [InlineData("Azure_FHIR_Production")]
    [InlineData("HAPI_Test_Server")]
    public async Task TestProviderCapabilities(string providerName)
    {
        var factory = CreateFactory();
        var provider = factory.CreateProvider(providerName);

        // Test connection
        var isConnected = await provider.TestConnectionAsync();
        Assert.True(isConnected, $"Failed to connect to {providerName}");

        // Get capabilities
        var capabilities = await provider.GetCapabilitiesAsync();
        Assert.NotNull(capabilities);

        _output.WriteLine($"\n{providerName} Capabilities:");
        _output.WriteLine($"  Create: {capabilities.SupportsCreate}");
        _output.WriteLine($"  Read: {capabilities.SupportsRead}");
        _output.WriteLine($"  Update: {capabilities.SupportsUpdate}");
        _output.WriteLine($"  Delete: {capabilities.SupportsDelete}");
        _output.WriteLine($"  Search: {capabilities.SupportsSearch}");
        _output.WriteLine($"  FHIR Version: {capabilities.FhirVersion}");
    }
}
```

---

## 10. Production Considerations

### 10.1 Error Handling

```csharp
public class RobustFhirPatientService
{
    public async Task<Patient> CreatePatientWithRetry(PatientDto patientData, int maxRetries = 3)
    {
        Exception lastException = null;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                var provider = _factory.CreateProvider(_config["FhirProviders:DefaultProvider"]);
                return await provider.CreatePatientAsync(patientData);
            }
            catch (FhirProviderException ex) when (IsRetriable(ex))
            {
                lastException = ex;
                _logger.LogWarning($"Attempt {attempt} failed: {ex.Message}. Retrying...");

                if (attempt < maxRetries)
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Non-retriable error creating patient");
                throw;
            }
        }

        throw new FhirProviderException($"Failed to create patient after {maxRetries} attempts", lastException);
    }

    private bool IsRetriable(Exception ex)
    {
        return ex is HttpRequestException ||
               ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("503");
    }
}
```

### 10.2 Logging

```csharp
public class LoggedFhirProvider : IFhirProvider
{
    private readonly IFhirProvider _innerProvider;
    private readonly ILogger _logger;

    public LoggedFhirProvider(IFhirProvider innerProvider, ILogger logger)
    {
        _innerProvider = innerProvider;
        _logger = logger;
    }

    public async Task<Patient> CreatePatientAsync(PatientDto patientData)
    {
        _logger.LogInformation($"Creating patient: {patientData.GivenName} {patientData.FamilyName}");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var result = await _innerProvider.CreatePatientAsync(patientData);
            stopwatch.Stop();

            _logger.LogInformation($"Patient created successfully in {stopwatch.ElapsedMilliseconds}ms. ID: {result.Id}");

            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, $"Failed to create patient after {stopwatch.ElapsedMilliseconds}ms");
            throw;
        }
    }

    // Delegate other methods similarly with logging...
}
```

### 10.3 Caching

```csharp
public class CachedFhirProvider : IFhirProvider
{
    private readonly IFhirProvider _innerProvider;
    private readonly IMemoryCache _cache;

    public async Task<Patient> GetPatientAsync(string patientId)
    {
        var cacheKey = $"patient_{patientId}";

        if (_cache.TryGetValue(cacheKey, out Patient cachedPatient))
        {
            return cachedPatient;
        }

        var patient = await _innerProvider.GetPatientAsync(patientId);

        _cache.Set(cacheKey, patient, TimeSpan.FromMinutes(5));

        return patient;
    }
}
```

### 10.4 Health Checks

```csharp
public class FhirProviderHealthCheck : IHealthCheck
{
    private readonly IFhirProviderFactory _factory;
    private readonly IConfiguration _config;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var providerName = _config["FhirProviders:DefaultProvider"];
            var provider = _factory.CreateProvider(providerName);

            var isHealthy = await provider.TestConnectionAsync();

            if (isHealthy)
            {
                return HealthCheckResult.Healthy($"FHIR provider '{providerName}' is healthy");
            }

            return HealthCheckResult.Degraded($"FHIR provider '{providerName}' is not responding");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("FHIR provider health check failed", ex);
        }
    }
}

// Register in Startup.cs
services.AddHealthChecks()
    .AddCheck<FhirProviderHealthCheck>("fhir_provider");
```

---

## Summary

### Key Benefits of This Architecture

1. ✅ **Configuration-Driven**: Switch providers via appsettings.json
2. ✅ **Transparent Workarounds**: OpenMRS REST when FHIR fails
3. ✅ **Easy Extension**: Implement `IFhirProvider` for new servers
4. ✅ **Testable**: Mock providers for unit tests
5. ✅ **Production-Ready**: Error handling, retry logic, logging
6. ✅ **Multi-Environment**: Different providers for dev/test/prod

### Implementation Checklist

- [ ] Create `IFhirProvider` interface
- [ ] Implement OpenMRS REST provider (working solution)
- [ ] Implement Azure FHIR provider (standard FHIR)
- [ ] Implement Generic FHIR provider (for other servers)
- [ ] Create `FhirProviderFactory`
- [ ] Add configuration profiles to appsettings.json
- [ ] Register services in DI container
- [ ] Write unit tests
- [ ] Write integration tests
- [ ] Add logging and error handling
- [ ] Add health checks
- [ ] Deploy and test in production

### Next Steps

1. **Start with OpenMRS REST provider** (proven working solution)
2. **Add Azure FHIR provider** (if using Azure)
3. **Test both providers** with same test suite
4. **Add more providers** as needed
5. **Monitor in production** with health checks

---

**Document Status**: ✅ Ready for Implementation
**Last Updated**: 2025-10-25
**Version**: 3.0
