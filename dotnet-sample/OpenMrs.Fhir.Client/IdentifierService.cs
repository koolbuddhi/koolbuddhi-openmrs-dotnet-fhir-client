using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Hl7.Fhir.Model;

namespace OpenMrs.Fhir.Client
{
    public sealed class IdentifierService
    {
        private readonly OpenMrsConfig _config;
        private readonly HttpClient _httpClient;

        public IdentifierService(OpenMrsConfig config)
        {
            _config = config;
            _httpClient = new HttpClient();

            var root = DeriveOpenMrsRootUri();
            _httpClient.BaseAddress = root;

            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_config.Username}:{_config.Password}"));
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basic);
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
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

        private async Task<string?> DiscoverFirstSourceUuidAsync()
        {
            var url = "/openmrs/ws/rest/v1/idgen/identifiersource";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in results.EnumerateArray())
                    {
                        if (item.TryGetProperty("uuid", out var uuid) && uuid.ValueKind == JsonValueKind.String)
                            return uuid.GetString();
                    }
                }
            }
            catch { }
            return null;
        }

        private async Task<(string uuid, string name, string? validator)?> DiscoverPreferredIdentifierTypeAsync()
        {
            var url = "/openmrs/ws/rest/v1/patientidentifiertype?v=full";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                {
                    (string uuid, string name, string? validator)? required = null;
                    (string uuid, string name, string? validator)? openmrsId = null;
                    (string uuid, string name, string? validator)? first = null;
                    foreach (var item in results.EnumerateArray())
                    {
                        var uuid = item.TryGetProperty("uuid", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
                        var name = item.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                        var validator = item.TryGetProperty("validator", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                        if (string.IsNullOrWhiteSpace(uuid) || string.IsNullOrWhiteSpace(name)) continue;

                        first ??= (uuid!, name!, validator);
                        if (item.TryGetProperty("required", out var reqProp) && reqProp.ValueKind == JsonValueKind.True)
                        {
                            required = (uuid!, name!, validator);
                        }
                        if (name!.IndexOf("OpenMRS ID", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            openmrsId = (uuid!, name!, validator);
                        }
                    }

                    return required ?? openmrsId ?? first;
                }
            }
            catch { }
            return null;
        }

        private async Task<string?> DiscoverMatchingIdGenSourceAsync(string? identifierTypeName)
        {
            var url = "/openmrs/ws/rest/v1/idgen/identifiersource?v=default";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in results.EnumerateArray())
                    {
                        var uuid = item.TryGetProperty("uuid", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
                        var name = item.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                        if (string.IsNullOrWhiteSpace(uuid)) continue;
                        if (!string.IsNullOrWhiteSpace(_config.IdGenSourceUuid) && uuid == _config.IdGenSourceUuid)
                        {
                            return uuid;
                        }
                        if (!string.IsNullOrWhiteSpace(identifierTypeName) && !string.IsNullOrWhiteSpace(name))
                        {
                            if (name.IndexOf(identifierTypeName, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                return uuid;
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(name) && name.IndexOf("OpenMRS ID", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return uuid;
                        }
                    }
                }
            }
            catch { }
            return await DiscoverFirstSourceUuidAsync();
        }

        private async Task<string?> TryGenerateIdentifierForSourceAsync(string? preferredSourceUuid)
        {
            string? sourceUuid = preferredSourceUuid;
            if (string.IsNullOrWhiteSpace(sourceUuid))
            {
                sourceUuid = _config.IdGenSourceUuid;
            }
            if (string.IsNullOrWhiteSpace(sourceUuid))
            {
                sourceUuid = await DiscoverFirstSourceUuidAsync();
            }
            if (string.IsNullOrWhiteSpace(sourceUuid)) return null;

            // Try POST first (preferred by some IDGen setups)
            var postUrl = $"/openmrs/ws/rest/v1/idgen/identifiersource/{sourceUuid}/identifier";
            using (var postReq = new HttpRequestMessage(HttpMethod.Post, postUrl))
            {
                postReq.Content = new StringContent("{\"numberToGenerate\":1}", Encoding.UTF8, "application/json");
                using var postResp = await _httpClient.SendAsync(postReq);
                if (postResp.IsSuccessStatusCode)
                {
                    var json = await postResp.Content.ReadAsStringAsync();
                    try
                    {
                        using var doc = JsonDocument.Parse(json);
                        // Shape A: { identifiers: [ { identifier: "..." } ] }
                        if (doc.RootElement.TryGetProperty("identifiers", out var arr) && arr.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in arr.EnumerateArray())
                            {
                                if (item.TryGetProperty("identifier", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                                {
                                    var idVal = idProp.GetString();
                                    if (!string.IsNullOrWhiteSpace(idVal)) return idVal;
                                }
                            }
                        }
                        // Shape B: { identifier: "..." }
                        if (doc.RootElement.TryGetProperty("identifier", out var single) && single.ValueKind == JsonValueKind.String)
                        {
                            var idVal = single.GetString();
                            if (!string.IsNullOrWhiteSpace(idVal)) return idVal;
                        }
                    }
                    catch { }
                }
            }

            // Fallback: GET with query parameter
            var url = $"/openmrs/ws/rest/v1/idgen/identifiersource/{sourceUuid}/identifier?numberToGenerate=1";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var getJson = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(getJson);
                // Shape A: { identifiers: [ { identifier: "..." } ] }
                if (doc.RootElement.TryGetProperty("identifiers", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in arr.EnumerateArray())
                    {
                        if (item.TryGetProperty("identifier", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                        {
                            var idVal = idProp.GetString();
                            if (!string.IsNullOrWhiteSpace(idVal)) return idVal;
                        }
                    }
                }
                // Shape B: { identifier: "..." }
                if (doc.RootElement.TryGetProperty("identifier", out var single) && single.ValueKind == JsonValueKind.String)
                {
                    var idVal = single.GetString();
                    if (!string.IsNullOrWhiteSpace(idVal)) return idVal;
                }
            }
            catch { }
            return null;
        }

        private async Task<(string uuid, string name)?> DiscoverIdentifierTypeFromSourceAsync(string sourceUuid)
        {
            var url = $"/openmrs/ws/rest/v1/idgen/identifiersource/{sourceUuid}?v=full";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("identifierType", out var it) && it.ValueKind == JsonValueKind.Object)
                {
                    var uuid = it.TryGetProperty("uuid", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
                    var name = it.TryGetProperty("display", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(uuid) && !string.IsNullOrWhiteSpace(name))
                    {
                        return (uuid!, name!);
                    }
                }
            }
            catch { }
            return null;
        }

        private async Task<string?> DiscoverValidatorForIdentifierTypeUuidAsync(string typeUuid)
        {
            var url = "/openmrs/ws/rest/v1/patientidentifiertype?v=full";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in results.EnumerateArray())
                    {
                        var uuid = item.TryGetProperty("uuid", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
                        if (uuid == typeUuid)
                        {
                            var validator = item.TryGetProperty("validator", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                            return validator;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static string CalculateLuhnMod30CheckDigit(string baseValue)
        {
            const string validChars = "0123456789ACDEFGHJKLMNPRTUVWXY"; // 30 chars
            int sum = 0;
            var upper = baseValue.ToUpperInvariant();
            for (int i = 0; i < upper.Length; i++)
            {
                char c = upper[upper.Length - 1 - i]; // from right
                int idx = validChars.IndexOf(c);
                if (idx < 0) idx = 0; // treat invalid as 0
                int val = idx;
                if (i % 2 == 1) // double every second digit from right
                {
                    val = val * 2;
                }
                if (val >= 30)
                {
                    val = val - 30 + 1;
                }
                sum += val;
            }
            int checkVal = (30 - (sum % 30)) % 30;
            return validChars[checkVal].ToString();
        }

        private static string CalculateLuhnMod10CheckDigit(string numericBase)
        {
            int sum = 0;
            for (int i = 0; i < numericBase.Length; i++)
            {
                int digit = numericBase[numericBase.Length - 1 - i] - '0';
                if (digit < 0 || digit > 9) digit = 0;
                if (i % 2 == 0)
                {
                    sum += digit;
                }
                else
                {
                    int doubled = digit * 2;
                    sum += (doubled > 9) ? doubled - 9 : doubled;
                }
            }
            int check = (10 - (sum % 10)) % 10;
            return check.ToString();
        }

        private static string GenerateIdentifierForValidator(string? validator)
        {
            if (!string.IsNullOrWhiteSpace(validator))
            {
                var v = validator.ToLowerInvariant();
                if (v.Contains("luhn"))
                {
                    // Prefer Mod-30 only if explicitly stated, otherwise fall back to Mod-10
                    bool isMod30 = v.Contains("mod-30") || v.Contains("mod30") || v.Contains("mod 30");
                    if (isMod30)
                    {
                        return GenerateLuhnMod30Identifier();
                    }
                    // Default to Luhn Mod-10 when ambiguous
                    var rng = new Random();
                    var baseStr = rng.Next(100000000, 999999999).ToString();
                    var check = CalculateLuhnMod10CheckDigit(baseStr);
                    return baseStr + check;
                }
                if (v.Contains("mod-30") || v.Contains("mod30") || v.Contains("mod 30"))
                {
                    return GenerateLuhnMod30Identifier();
                }
            }
            // Fallback: 6-digit numeric without special scheme
            var fallbackRng = new Random();
            var fb = fallbackRng.Next(100000, 999999).ToString();
            return fb;
        }

        private static string GenerateLuhnMod30Identifier(string? baseValue = null)
        {
            string baseStr;
            if (!string.IsNullOrWhiteSpace(baseValue))
            {
                baseStr = baseValue!;
            }
            else
            {
                // Use a 5-digit numeric base to mimic typical OpenMRS IDs (e.g., 10000X)
                var rng = new Random();
                baseStr = rng.Next(10000, 99999).ToString();
            }
            string check = CalculateLuhnMod30CheckDigit(baseStr);
            return baseStr + check;
        }

        public async Task<Identifier> BuildIdentifierAsync()
        {
            var explicitSystem = _config.IdentifierSystem;
            var explicitValue = _config.IdentifierValue;

            string? system = null;
            string? value = explicitValue;
            CodeableConcept? typeConcept = null;

            // Prefer using configured/matched IDGen source and bind its identifier type
            string? sourceUuid = await DiscoverMatchingIdGenSourceAsync(null);
            (string uuid, string name)? sourceType = null;
            if (!string.IsNullOrWhiteSpace(sourceUuid))
            {
                sourceType = await DiscoverIdentifierTypeFromSourceAsync(sourceUuid!);
            }

            if (sourceType is not null)
            {
                typeConcept = new CodeableConcept { Text = sourceType.Value.name };
                system = $"urn:uuid:{sourceType.Value.uuid}";

                if (string.IsNullOrWhiteSpace(value))
                {
                    value = await TryGenerateIdentifierForSourceAsync(sourceUuid);
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        var validator = await DiscoverValidatorForIdentifierTypeUuidAsync(sourceType.Value.uuid);
                        value = GenerateIdentifierForValidator(validator);
                    }
                }
            }
            else
            {
                // Fall back to discovering a preferred patient identifier type
                (string uuid, string name, string? validator)? type = await DiscoverPreferredIdentifierTypeAsync();
                if (type is not null)
                {
                    typeConcept = new CodeableConcept { Text = type.Value.name };
                    system = $"urn:uuid:{type.Value.uuid}";
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        var matchedSourceUuid = await DiscoverMatchingIdGenSourceAsync(type.Value.name);
                        value = await TryGenerateIdentifierForSourceAsync(matchedSourceUuid);
                        if (string.IsNullOrWhiteSpace(value))
                        {
                            value = GenerateIdentifierForValidator(type.Value.validator);
                        }
                    }
                }
                else
                {
                    system = string.IsNullOrWhiteSpace(explicitSystem) ? null : explicitSystem!;
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        value = GenerateLuhnMod30Identifier();
                    }
                }
            }

            var id = new Identifier
            {
                Use = Identifier.IdentifierUse.Official,
                System = system,
                Value = value,
                Type = typeConcept,
                Assigner = string.IsNullOrWhiteSpace(_config.LocationUuid)
                    ? null
                    : new ResourceReference { Reference = $"Location/{_config.LocationUuid}" }
            };

            // Add OpenMRS identifier location extension per documentation
            if (!string.IsNullOrWhiteSpace(_config.LocationUuid))
            {
                id.Extension.Add(new Extension(
                    "http://fhir.openmrs.org/ext/patient/identifier#location",
                    new ResourceReference { Reference = $"Location/{_config.LocationUuid}", Type = "Location" }
                ));
            }

            return id;
        }

        public async Task<string?> TryGenerateIdentifierAsync()
        {
            return await TryGenerateIdentifierForSourceAsync(null);
        }
    }
}