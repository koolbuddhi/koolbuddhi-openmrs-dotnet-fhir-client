using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;
using Task = System.Threading.Tasks.Task;

namespace OpenMrs.Fhir.Client
{
    internal sealed class AuthHeaderHandler : DelegatingHandler
    {
        private readonly string _authValue;
        public string? CookieHeader { get; set; }
        public AuthHeaderHandler(string authValue) : base(new HttpClientHandler())
        {
            _authValue = authValue;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _authValue);
            if (!string.IsNullOrWhiteSpace(CookieHeader))
            {
                request.Headers.Add("Cookie", CookieHeader);
            }
            return base.SendAsync(request, cancellationToken);
        }
    }

    public sealed class OpenMrsFhirClient
    {
        private readonly OpenMrsConfig _config;
        private readonly FhirClient _fhirClient;
        private readonly IdentifierService _identifierService;
        private readonly AuthHeaderHandler _authHandler;
        private bool _sessionInitialized;

        public OpenMrsFhirClient(OpenMrsConfig config)
        {
            _config = config;
            _identifierService = new IdentifierService(config);

            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            var endpoint = new Uri(_config.FhirBaseUrl);

            var settings = new FhirClientSettings
            {
                VerifyFhirVersion = false,
            };

            _authHandler = new AuthHeaderHandler(basic);
            _fhirClient = new FhirClient(endpoint, settings, _authHandler);
        }

        private Uri DeriveOpenMrsRootUri()
        {
            if (!string.IsNullOrWhiteSpace(_config.OpenMrsRootUrl))
            {
                return new Uri(_config.OpenMrsRootUrl!);
            }

            var fhir = new Uri(_config.FhirBaseUrl);
            var baseStr = fhir.GetLeftPart(UriPartial.Authority);
            var path = fhir.AbsolutePath;
            var idx = path.IndexOf("/openmrs", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var rootPath = path.Substring(0, idx + "/openmrs".Length);
                return new Uri(baseStr + rootPath);
            }
            return new Uri(baseStr);
        }

        private async System.Threading.Tasks.Task EnsureSessionLocationAsync()
        {
            if (_sessionInitialized) return;
            if (string.IsNullOrWhiteSpace(_config.LocationUuid)) return;

            var root = DeriveOpenMrsRootUri();
            using var http = new HttpClient { BaseAddress = root };
            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basic);
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var content = new StringContent($"{{ \"sessionLocation\": \"{_config.LocationUuid}\" }}", Encoding.UTF8, "application/json");
            using var resp = await http.PostAsync("/openmrs/ws/rest/v1/session", content);
            if (resp.IsSuccessStatusCode)
            {
                if (resp.Headers.TryGetValues("Set-Cookie", out var cookieHeaders))
                {
                    // Extract JSESSIONID from Set-Cookie
                    var jsess = cookieHeaders.FirstOrDefault(h => h.IndexOf("JSESSIONID=", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!string.IsNullOrWhiteSpace(jsess))
                    {
                        var semi = jsess.IndexOf(';');
                        var token = semi > 0 ? jsess.Substring(0, semi) : jsess;
                        _authHandler.CookieHeader = token;
                        _sessionInitialized = true;
                    }
                }
            }
        }

        public async Task<Patient> CreatePatientAsync(Patient p)
        {
            // Establish session location so OpenMRS can bind identifier location correctly
            await EnsureSessionLocationAsync();
            try
            {
                return await _fhirClient.CreateAsync(p);
            }
            catch (FhirOperationException ex) when (ex.Status == System.Net.HttpStatusCode.UnprocessableEntity)
            {
                // Fallback via REST when FHIR rejects due to identifier location issues
                var msg = ex.Message?.ToLowerInvariant() ?? string.Empty;
                if (msg.Contains("identifier location") || msg.Contains("location cannot be null") || msg.Contains("preferred identifier"))
                {
                    // Use the first identifier from the Patient resource
                    var id = p.Identifier != null && p.Identifier.Count > 0 ? p.Identifier[0] : null;
                    if (id == null) throw;
                    var restCreated = await CreatePatientViaRestAsync(p, id);
                    return restCreated;
                }
                throw;
            }
        }

        private async System.Threading.Tasks.Task<string?> DiscoverDefaultLocationUuidAsync()
        {
            var root = DeriveOpenMrsRootUri();
            using var http = new HttpClient { BaseAddress = root };
            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basic);
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var resp = await http.GetAsync("/openmrs/ws/rest/v1/location?v=default");
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    string? firstUuid = null;
                    foreach (var item in results.EnumerateArray())
                    {
                        var uuid = item.TryGetProperty("uuid", out var u) && u.ValueKind == System.Text.Json.JsonValueKind.String ? u.GetString() : null;
                        var name = item.TryGetProperty("display", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.String ? d.GetString() : null;
                        firstUuid ??= uuid;
                        if (!string.IsNullOrWhiteSpace(name) && name.IndexOf("Unknown", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return uuid;
                        }
                    }
                    return firstUuid;
                }
            }
            catch { }
            return null;
        }

        private async System.Threading.Tasks.Task<Patient> CreatePatientViaRestAsync(Patient p, Identifier id)
        {
            var root = DeriveOpenMrsRootUri();
            using var http = new HttpClient { BaseAddress = root };
            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basic);
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
 
            var given = p.Name != null && p.Name.Count > 0 && p.Name[0].Given != null && p.Name[0].Given.Any() ? p.Name[0].Given.FirstOrDefault() ?? "Test" : "Test";
            var family = p.Name != null && p.Name.Count > 0 ? p.Name[0].Family : "Patient";
            var genderCode = p.Gender == AdministrativeGender.Female ? "F" : "M";
            var birth = string.IsNullOrWhiteSpace(p.BirthDate) ? "1980-01-01" : p.BirthDate;
            var idVal = id.Value ?? "";
            var typeUuid = (id.System != null && id.System.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase)) ? id.System.Substring("urn:uuid:".Length) : null;
            var locUuid = _config.LocationUuid;
 
            if (string.IsNullOrWhiteSpace(locUuid))
            {
                locUuid = await DiscoverDefaultLocationUuidAsync();
            }
 
            if (string.IsNullOrWhiteSpace(typeUuid) || string.IsNullOrWhiteSpace(locUuid))
            {
                throw new InvalidOperationException("Missing identifier type UUID or Location UUID for REST patient creation.");
            }
 
            var payload = $"{{\n" +
                          $"  \"person\": {{ \"names\": [ {{ \"givenName\": \"{given}\", \"familyName\": \"{family}\" }} ], \"gender\": \"{genderCode}\", \"birthdate\": \"{birth}\" }},\n" +
                          $"  \"identifiers\": [ {{ \"identifier\": \"{idVal}\", \"preferred\": true, \"identifierType\": {{ \"uuid\": \"{typeUuid}\" }}, \"location\": {{ \"uuid\": \"{locUuid}\" }} }} ]\n" +
                          $"}}";
 
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var resp = await http.PostAsync("/openmrs/ws/rest/v1/patient", content);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
 
            // Extract UUID: response shape typically contains root-level \"uuid\"
            string? uuid = null;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("uuid", out var u) && u.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    uuid = u.GetString();
                }
            }
            catch { }
 
            if (string.IsNullOrWhiteSpace(uuid))
            {
                throw new InvalidOperationException("Unable to extract patient UUID from REST creation response.");
            }
 
            // Read back via FHIR to return a consistent resource type
            var fhirPatient = await _fhirClient.ReadAsync<Patient>($"Patient/{uuid}");
            return fhirPatient;
        }
        public async Task<Patient> ReadPatientAsync(string id)
        {
            return await _fhirClient.ReadAsync<Patient>($"Patient/{id}");
        }

        public async Task<Patient> UpdatePatientAsync(Patient p)
        {
            return await _fhirClient.UpdateAsync(p);
        }

        public async Task DeletePatientAsync(string id)
        {
            await _fhirClient.DeleteAsync($"Patient/{id}");
        }

        public async Task<Patient> BuildMinimalPatientAsync(string given = "Test", string family = "Patient", AdministrativeGender gender = AdministrativeGender.Male, string birthDate = "1980-01-01")
        {
            var patient = new Patient
            {
                Name = new List<HumanName> { new HumanName { Use = HumanName.NameUse.Official, Given = new[] { given }, Family = family } },
                Gender = gender,
                BirthDate = birthDate,
                Active = true
            };

            // Build an identifier suitable for OpenMRS based on metadata discovery
            var identifier = await _identifierService.BuildIdentifierAsync();

            patient.Identifier = new List<Identifier> { identifier };

            return patient;
        }
    }
}