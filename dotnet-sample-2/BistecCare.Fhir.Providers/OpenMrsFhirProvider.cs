using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;
using BistecCare.Integration.Fhir;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Integration.Fhir.Providers
{
    public class OpenMrsFhirProvider : IFhirProvider
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl; // OpenMRS root, e.g., http://localhost:8080/openmrs
        private readonly OpenMrsConfig _config;
        private readonly FhirClient _fhirClient;

        public string ProviderName => "OpenMRS FHIR API";
        public FhirProviderType ProviderType => FhirProviderType.OpenMrsFhir;

        private class AuthHeaderHandler : HttpClientHandler
        {
            private readonly string _authToken;
            public AuthHeaderHandler(string authToken)
            {
                _authToken = authToken;
            }
            protected override System.Threading.Tasks.Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, System.Threading.CancellationToken cancellationToken)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _authToken);
                return base.SendAsync(request, cancellationToken);
            }
        }

        public OpenMrsFhirProvider(string baseUrl, OpenMrsConfig config)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _config = config;
            _httpClient = new HttpClient();

            var authToken = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{config.Username}:{config.Password}"));
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);

            var settings = new FhirClientSettings { PreferredFormat = ResourceFormat.Json, VerifyFhirVersion = false };
            var handler = new AuthHeaderHandler(authToken);
            _fhirClient = new FhirClient(new Uri($"{_baseUrl}/ws/fhir2/R4"), settings, handler);
        }

        public async Task<Patient> CreatePatientAsync(PatientDto patientData)
        {
            // Choose identifier: explicit -> IdGen API -> local generation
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

            var patient = new Patient
            {
                Name = new System.Collections.Generic.List<HumanName> { new HumanName { Given = new[] { patientData.GivenName }, Family = patientData.FamilyName, Use = HumanName.NameUse.Official } },
                Gender = MapGender(patientData.Gender),
                BirthDate = patientData.BirthDate,
                Active = true
            };

            // Use IdentifierTypeUuid as system (urn:uuid:<uuid>) for OpenMRS mapping
            var system = !string.IsNullOrWhiteSpace(_config.IdentifierTypeUuid) ? $"urn:uuid:{_config.IdentifierTypeUuid}" : "http://openmrs.org/id";
            patient.Identifier = new System.Collections.Generic.List<Identifier>
            {
                new Identifier(system, openMrsId)
            };

            try
            {
                var created = await _fhirClient.CreateAsync(patient);
                return created;
            }
            catch (FhirOperationException ex) when (ex.Status == System.Net.HttpStatusCode.UnprocessableEntity)
            {
                // Fallback via REST when FHIR rejects due to identifier/location rules
                var msg = ex.Message?.ToLowerInvariant() ?? string.Empty;
                if (msg.Contains("identifier location") || msg.Contains("location cannot be null") || msg.Contains("preferred identifier") || msg.Contains("identifier"))
                {
                    var uuid = await CreatePatientViaRestAsync(patientData, openMrsId);
                    // Read back via FHIR for consistency
                    return await _fhirClient.ReadAsync<Patient>($"Patient/{uuid}");
                }
                throw;
            }
        }

        public async Task<Patient> GetPatientAsync(string patientId)
        {
            return await _fhirClient.ReadAsync<Patient>($"Patient/{patientId}");
        }

        public async Task<Bundle> SearchPatientsAsync(SearchParameters parameters)
        {
            var sp = new SearchParams();
            if (!string.IsNullOrWhiteSpace(parameters.Name)) sp.Add("name", parameters.Name);
            if (!string.IsNullOrWhiteSpace(parameters.Identifier)) sp.Add("identifier", parameters.Identifier);
            if (!string.IsNullOrWhiteSpace(parameters.Gender)) sp.Add("gender", parameters.Gender);
            if (!string.IsNullOrWhiteSpace(parameters.BirthDate)) sp.Add("birthdate", parameters.BirthDate);
            if (parameters.Count.HasValue) sp.Count = parameters.Count.Value;
            return await _fhirClient.SearchAsync<Patient>(sp);
        }

        public async Task<Patient> UpdatePatientAsync(string patientId, PatientDto patientData)
        {
            var existing = await _fhirClient.ReadAsync<Patient>($"Patient/{patientId}");
            if (existing == null) throw new FhirProviderException($"Patient '{patientId}' not found");

            if (!string.IsNullOrWhiteSpace(patientData.GivenName) || !string.IsNullOrWhiteSpace(patientData.FamilyName))
            {
                var name = existing.Name?.FirstOrDefault() ?? new HumanName();
                if (!string.IsNullOrWhiteSpace(patientData.GivenName)) name.Given = new[] { patientData.GivenName };
                if (!string.IsNullOrWhiteSpace(patientData.FamilyName)) name.Family = patientData.FamilyName;
                existing.Name = new System.Collections.Generic.List<HumanName> { name };
            }
            if (!string.IsNullOrWhiteSpace(patientData.Gender)) existing.Gender = MapGender(patientData.Gender);
            if (!string.IsNullOrWhiteSpace(patientData.BirthDate)) existing.BirthDate = patientData.BirthDate;

            return await _fhirClient.UpdateAsync(existing);
        }

        public async Task DeletePatientAsync(string patientId)
        {
            await _fhirClient.DeleteAsync($"Patient/{patientId}");
        }

        public async Task<ProviderCapabilities> GetCapabilitiesAsync()
        {
            return await Task.FromResult(new ProviderCapabilities
            {
                SupportsCreate = true,
                SupportsRead = true,
                SupportsUpdate = true,
                SupportsDelete = true,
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
                var response = await _httpClient.GetAsync($"{_baseUrl}/ws/fhir2/R4/metadata");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private AdministrativeGender MapGender(string gender)
        {
            return gender?.ToLower() switch
            {
                "male" => AdministrativeGender.Male,
                "m" => AdministrativeGender.Male,
                "female" => AdministrativeGender.Female,
                "f" => AdministrativeGender.Female,
                _ => AdministrativeGender.Unknown
            };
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
                throw new FhirProviderException($"Failed to generate identifier via IdGen API: {error}");
            }

            var payload = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(payload))
                throw new FhirProviderException("IdGen API returned empty response");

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
                var text = payload.Trim();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }

            throw new FhirProviderException("Unable to parse identifier from IdGen API response");
        }

        private async Task<string> CreatePatientViaRestAsync(PatientDto patientData, string identifier)
        {
            var payload = new
            {
                person = new
                {
                    names = new[] { new { givenName = patientData.GivenName, familyName = patientData.FamilyName } },
                    gender = ConvertGenderForRest(patientData.Gender),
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
                        identifier = identifier,
                        identifierType = _config.IdentifierTypeUuid,
                        location = _config.LocationUuid,
                        preferred = true
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/ws/rest/v1/patient", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new FhirProviderException($"Failed to create patient via REST fallback: {error}");
            }

            var result = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(result);
            var root = doc.RootElement;
            var uuid = root.TryGetProperty("uuid", out var uuidProp) ? uuidProp.GetString() : null;
            if (string.IsNullOrEmpty(uuid))
                throw new FhirProviderException("Invalid REST response when creating patient");

            return uuid!;
        }

        private string ConvertGenderForRest(string gender)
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
    }
}
