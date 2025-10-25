using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Integration.Fhir.Providers
{
    public class OpenMrsRestProvider : BistecCare.Integration.Fhir.IFhirProvider
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly OpenMrsConfig _config;

        public string ProviderName => "OpenMRS REST API";
        public BistecCare.Integration.Fhir.FhirProviderType ProviderType => BistecCare.Integration.Fhir.FhirProviderType.OpenMrsRest;

        public OpenMrsRestProvider(string baseUrl, OpenMrsConfig config)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _config = config;
            _httpClient = new HttpClient();

            var authToken = Convert.ToBase64String(
                System.Text.Encoding.ASCII.GetBytes($"{config.Username}:{config.Password}")
            );
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", authToken);
        }

        private class AuthHeaderHandler : HttpClientHandler
        {
            private readonly string _authToken;
            public AuthHeaderHandler(string authToken)
            {
                _authToken = authToken;
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _authToken);
                return base.SendAsync(request, cancellationToken);
            }
        }

        private FhirClient CreateAuthenticatedFhirClient()
        {
            var authToken = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            var settings = new FhirClientSettings { PreferredFormat = ResourceFormat.Json };
            var handler = new AuthHeaderHandler(authToken);
            return new FhirClient(new Uri($"{_baseUrl}/ws/fhir2/R4"), settings, handler);
        }

        public async Task<Patient> GetPatientAsync(string patientId)
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/ws/rest/v1/patient/{patientId}?v=full");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to read patient via REST: {error}");
            }
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return MapRestPatientToFhir(doc.RootElement);
        }

        public async Task<Bundle> SearchPatientsAsync(BistecCare.Integration.Fhir.SearchParameters parameters)
        {
            var queryParts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(parameters.Name))
                queryParts.Add($"q={Uri.EscapeDataString(parameters.Name)}");
            if (!string.IsNullOrWhiteSpace(parameters.Identifier))
                queryParts.Add($"identifier={Uri.EscapeDataString(parameters.Identifier)}");
            var url = $"{_baseUrl}/ws/rest/v1/patient" + (queryParts.Count > 0 ? "?" + string.Join("&", queryParts) : string.Empty);
        
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to search patients via REST: {error}");
            }
        
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
        
            var entries = new System.Collections.Generic.List<Bundle.EntryComponent>();
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                int limit = parameters.Count ?? results.GetArrayLength();
                for (int i = 0; i < results.GetArrayLength() && entries.Count < limit; i++)
                {
                    var item = results[i];
                    if (item.TryGetProperty("uuid", out var uuidProp))
                    {
                        var uuid = uuidProp.GetString();
                        if (!string.IsNullOrEmpty(uuid))
                        {
                            var patient = await GetPatientAsync(uuid);
                            entries.Add(new Bundle.EntryComponent { Resource = patient });
                        }
                    }
                }
            }
        
            return new Bundle
            {
                Type = Bundle.BundleType.Searchset,
                Entry = entries
            };
        }

        public async Task<Patient> CreatePatientAsync(BistecCare.Integration.Fhir.PatientDto patientData)
        {
            string openMrsId;
            if (!string.IsNullOrEmpty(patientData.Identifier))
            {
                openMrsId = GenerateOpenMrsId(patientData.Identifier);
            }
            else if (_config.UseIdGenApi && !string.IsNullOrEmpty(_config.IdentifierSourceUuid))
            {
                openMrsId = await GenerateOpenMrsIdViaApiAsync(_config.IdentifierSourceUuid);
            }
            else
            {
                openMrsId = GenerateOpenMrsId();
            }

            var payload = new
            {
                person = new
                {
                    names = new[]
                    {
                        new { givenName = patientData.GivenName, familyName = patientData.FamilyName }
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

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_baseUrl}/ws/rest/v1/patient", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to create patient: {error}");
            }

            var result = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(result);
            var root = doc.RootElement;
            var uuid = root.TryGetProperty("uuid", out var uuidProp) ? uuidProp.GetString() : null;
            if (string.IsNullOrEmpty(uuid))
                 throw new BistecCare.Integration.Fhir.FhirProviderException("Invalid REST response when creating patient");

            return await GetPatientAsync(uuid);
        }

        public Task<Patient> UpdatePatientAsync(string patientId, BistecCare.Integration.Fhir.PatientDto patientData)
        {
            throw new NotImplementedException("Update via REST API not yet implemented");
        }

        public Task DeletePatientAsync(string patientId)
        {
            throw new NotSupportedException("OpenMRS REST does not support patient deletion");
        }

        public async Task<BistecCare.Integration.Fhir.ProviderCapabilities> GetCapabilitiesAsync()
        {
            return await Task.FromResult(new BistecCare.Integration.Fhir.ProviderCapabilities
            {
                SupportsCreate = true,
                SupportsRead = true,
                SupportsUpdate = true,
                SupportsDelete = false,
                SupportsSearch = true,
                SupportsSubscriptions = false,
                SupportedSearchParameters = new System.Collections.Generic.List<string> { "name", "identifier", "gender", "birthdate" },
                FhirVersion = "4.0.1"
            });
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

        public async Task<System.Collections.Generic.List<PatientIdentifierType>> GetPatientIdentifierTypesAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/ws/rest/v1/patientidentifiertype?v=full");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to get patient identifier types: {error}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var identifierTypes = new System.Collections.Generic.List<PatientIdentifierType>();
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in results.EnumerateArray())
                {
                    var identifierType = new PatientIdentifierType
                    {
                        Uuid = item.TryGetProperty("uuid", out var uuid) ? uuid.GetString() : null,
                        Name = item.TryGetProperty("name", out var name) ? name.GetString() : null,
                        Description = item.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                        Required = item.TryGetProperty("required", out var req) && req.GetBoolean(),
                        CheckDigit = item.TryGetProperty("checkDigit", out var check) && check.GetBoolean()
                    };
                    identifierTypes.Add(identifierType);
                }
            }

            return identifierTypes;
        }

        public async Task<System.Collections.Generic.List<Location>> GetLocationsAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/ws/rest/v1/location?v=full");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to get locations: {error}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var locations = new System.Collections.Generic.List<Location>();
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in results.EnumerateArray())
                {
                    var location = new Location
                    {
                        Uuid = item.TryGetProperty("uuid", out var uuid) ? uuid.GetString() : null,
                        Name = item.TryGetProperty("name", out var name) ? name.GetString() : null,
                        Description = item.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                        Address1 = item.TryGetProperty("address1", out var addr1) ? addr1.GetString() : null,
                        CityVillage = item.TryGetProperty("cityVillage", out var city) ? city.GetString() : null,
                        StateProvince = item.TryGetProperty("stateProvince", out var state) ? state.GetString() : null,
                        Country = item.TryGetProperty("country", out var country) ? country.GetString() : null,
                        PostalCode = item.TryGetProperty("postalCode", out var postal) ? postal.GetString() : null
                    };
                    locations.Add(location);
                }
            }

            return locations;
        }

        public async Task<System.Collections.Generic.List<IdentifierSource>> GetIdentifierSourcesAsync()
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/ws/rest/v1/idgen/identifiersource?v=full");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to get identifier sources: {error}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var identifierSources = new System.Collections.Generic.List<IdentifierSource>();
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in results.EnumerateArray())
                {
                    var identifierSource = new IdentifierSource
                    {
                        Uuid = item.TryGetProperty("uuid", out var uuid) ? uuid.GetString() : null,
                        Name = item.TryGetProperty("name", out var name) ? name.GetString() : null,
                        Description = item.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                        IdentifierType = item.TryGetProperty("identifierType", out var idType) && idType.TryGetProperty("uuid", out var idTypeUuid) ? idTypeUuid.GetString() : null,
                        BaseCharacterSet = item.TryGetProperty("baseCharacterSet", out var baseChar) ? baseChar.GetString() : null,
                        Prefix = item.TryGetProperty("prefix", out var prefix) ? prefix.GetString() : null,
                        Suffix = item.TryGetProperty("suffix", out var suffix) ? suffix.GetString() : null,
                        FirstIdentifierBase = item.TryGetProperty("firstIdentifierBase", out var firstId) ? firstId.GetString() : null,
                        MinLength = item.TryGetProperty("minLength", out var minLen) && minLen.ValueKind == JsonValueKind.Number ? minLen.GetInt32() : (int?)null,
                        MaxLength = item.TryGetProperty("maxLength", out var maxLen) && maxLen.ValueKind == JsonValueKind.Number ? maxLen.GetInt32() : (int?)null
                    };
                    identifierSources.Add(identifierSource);
                }
            }

            return identifierSources;
        }

        private string GenerateOpenMrsId(string providedId = null)
        {
            if (!string.IsNullOrEmpty(providedId))
                return providedId;

            string baseId = $"99{DateTime.Now:HHmmss}"; // simple uniqueness
            char checkDigit = CalculateCheckDigit(baseId);
            return $"{baseId}{checkDigit}";
        }

        private async Task<string> GenerateOpenMrsIdViaApiAsync(string identifierSourceUuid)
        {
            var url = $"{_baseUrl}/ws/rest/v1/idgen/identifiersource/{identifierSourceUuid}/identifier";
            using var emptyJson = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, emptyJson);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new BistecCare.Integration.Fhir.FhirProviderException($"Failed to generate identifier via IdGen API: {error}");
            }

            var payload = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(payload))
                throw new BistecCare.Integration.Fhir.FhirProviderException("IdGen API returned empty response");

            try
            {
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;
                if (root.TryGetProperty("identifier", out var identifierProp))
                {
                    var id = identifierProp.GetString();
                    if (!string.IsNullOrWhiteSpace(id)) return id;
                }
                if (root.TryGetProperty("identifiers", out var identifiersProp) && identifiersProp.ValueKind == JsonValueKind.Array && identifiersProp.GetArrayLength() > 0)
                {
                    var first = identifiersProp[0].GetString();
                    if (!string.IsNullOrWhiteSpace(first)) return first;
                }
            }
            catch
            {
                // If not JSON, may be plain text identifier
                var text = payload.Trim();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }

            throw new BistecCare.Integration.Fhir.FhirProviderException("Unable to parse identifier from IdGen API response");
        }

        private char CalculateCheckDigit(string idWithoutCheckdigit)
        {
            const string BASE_CHARS = "0123456789ACDEFGHJKLMNPRTUVWXY";
            int mod = BASE_CHARS.Length;
            string id = idWithoutCheckdigit.Trim().ToUpper();
            int factor = 2;
            int sum = 0;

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

        private Patient MapRestPatientToFhir(JsonElement root)
        {
            var uuid = root.TryGetProperty("uuid", out var uuidProp) ? uuidProp.GetString() : null;
            JsonElement person = root.TryGetProperty("person", out var personProp) ? personProp : default;

            string given = null;
            string family = null;
            if (person.ValueKind != JsonValueKind.Undefined && person.TryGetProperty("names", out var names) && names.ValueKind == JsonValueKind.Array && names.GetArrayLength() > 0)
            {
                var name0 = names[0];
                if (name0.TryGetProperty("givenName", out var gn)) given = gn.GetString();
                if (name0.TryGetProperty("familyName", out var fn)) family = fn.GetString();
            }

            string gender = null;
            if (person.ValueKind != JsonValueKind.Undefined && person.TryGetProperty("gender", out var g))
                gender = g.GetString();

            string birthdate = null;
            if (person.ValueKind != JsonValueKind.Undefined && person.TryGetProperty("birthdate", out var bd))
                birthdate = bd.GetString();

            string identifierValue = null;
            if (root.TryGetProperty("identifiers", out var ids) && ids.ValueKind == JsonValueKind.Array && ids.GetArrayLength() > 0)
            {
                var id0 = ids[0];
                if (id0.TryGetProperty("identifier", out var idVal)) identifierValue = idVal.GetString();
            }

            var patient = new Patient { Id = uuid };
            if (!string.IsNullOrEmpty(family) || !string.IsNullOrEmpty(given))
            {
                var humanName = new HumanName { Family = family };
                if (!string.IsNullOrEmpty(given)) humanName.Given = new[] { given };
                patient.Name = new System.Collections.Generic.List<HumanName> { humanName };
            }
            if (!string.IsNullOrEmpty(identifierValue))
            {
                patient.Identifier = new System.Collections.Generic.List<Identifier> { new Identifier("http://openmrs.org/id", identifierValue) };
            }
            patient.Gender = gender?.ToUpper() == "M" ? AdministrativeGender.Male :
                             gender?.ToUpper() == "F" ? AdministrativeGender.Female : AdministrativeGender.Unknown;
            if (!string.IsNullOrEmpty(birthdate)) patient.BirthDate = birthdate;

            return patient;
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
    }

    public class OpenMrsConfig
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string IdentifierTypeUuid { get; set; } = "05a29f94-c0ed-11e2-94be-8c13b969e334";
        public string LocationUuid { get; set; } = "58c57d25-8d39-41ab-8422-108a0c277d98";
        public bool UseIdGenApi { get; set; } = false;
        public string IdentifierSourceUuid { get; set; }
    }

    public class OpenMrsRestPatient
    {
        public string Uuid { get; set; }
        public string Display { get; set; }
    }

    public class PatientIdentifierType
    {
        public string Uuid { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool Required { get; set; }
        public bool CheckDigit { get; set; }
    }

    public class Location
    {
        public string Uuid { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Address1 { get; set; }
        public string CityVillage { get; set; }
        public string StateProvince { get; set; }
        public string Country { get; set; }
        public string PostalCode { get; set; }
    }

    public class IdentifierSource
    {
        public string Uuid { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string IdentifierType { get; set; }
        public string BaseCharacterSet { get; set; }
        public string Prefix { get; set; }
        public string Suffix { get; set; }
        public string FirstIdentifierBase { get; set; }
        public int? MinLength { get; set; }
        public int? MaxLength { get; set; }
    }
}