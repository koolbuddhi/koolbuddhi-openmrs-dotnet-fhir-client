# Universal FHIR Client - Testing Guide
## Testing Your .NET Client Against Multiple FHIR Servers

---

## 🎯 Purpose

This guide will help you test the Universal FHIR collection against different FHIR R4 servers to understand:
- What features each server supports
- What limitations you'll encounter
- How to build a truly universal .NET client

---

## 📦 What's Included

### Collection
- **Universal_FHIR_R4_Client.postman_collection.json** - Pure FHIR R4 standard operations

### Environments
1. **HAPI_FHIR_Public.postman_environment.json** - Public test server (no auth needed)
2. **OpenMRS_FHIR.postman_environment.json** - Local OpenMRS instance
3. **Custom_FHIR_Server_Template.postman_environment.json** - Template for your own server

---

## 🚀 Quick Start (5 Minutes)

### Step 1: Import Collection

```
POSTMAN → Import → Select "Universal_FHIR_R4_Client.postman_collection.json"
```

### Step 2: Import Environment

Start with the public HAPI server (easiest, no setup needed):

```
POSTMAN → Environments → Import → Select "HAPI_FHIR_Public.postman_environment.json"
```

### Step 3: Activate Environment

```
Top-right dropdown → Select "HAPI FHIR Public Server"
```

### Step 4: Discover Capabilities

Run this request first:
```
1. Server Discovery & Capabilities → Get CapabilityStatement
```

**What you'll see:**
```
=== FHIR Server Capabilities ===
Server Name: HAPI FHIR Server
FHIR Version: 4.0.1
Formats: json, xml

=== Patient Resource Support ===
Supported interactions: create, read, update, delete, search-type
  ✓ Create: YES
  ✓ Update: YES
  ✓ Delete: YES
  ✓ Search: YES

=== Supported Search Parameters ===
  • identifier (token)
  • name (string)
  • birthdate (date)
  • gender (token)
  ...

=== Advanced Features ===
  ✓ Conditional Create: YES
  ✓ Subscriptions: YES
```

### Step 5: Create a Patient

Run these in order:
```
3. Patient - Create (Universal) → Create Patient (Client-Generated ID)
```

**Success!** You've just created a patient using a universal approach that works on ANY FHIR server.

---

## 📊 Multi-Server Comparison Test

### Test Matrix

Test the same operations against different servers to see variations:

| Operation | HAPI | OpenMRS | Azure | Epic | Your Server |
|-----------|------|---------|-------|------|-------------|
| Read Patient | ✅ | ✅ | ✅ | ✅ | ? |
| Create Patient | ✅ | ✅ | ✅ | ⚠️* | ? |
| Update Patient | ✅ | ✅ | ✅ | ⚠️* | ? |
| Delete Patient | ✅ | ✅ | ✅ | ❌ | ? |
| Search by Name | ✅ | ✅ | ✅ | ✅ | ? |
| Conditional Create | ✅ | ✅ | ✅ | ✅ | ? |
| Subscriptions | ✅ | ⚠️ | ✅ | ❌ | ? |
| _lastUpdated Search | ✅ | ✅ | ✅ | ✅ | ? |

*May require special permissions

### How to Test Multiple Servers

**1. Test Server A**
- Select "HAPI FHIR Public Server" environment
- Run collection
- Note what works/fails

**2. Switch to Server B**
- Select different environment (e.g., "OpenMRS FHIR")
- Run same collection
- Note differences

**3. Compare Results**
- Document which features work on which servers
- Identify lowest common denominator
- Plan for graceful degradation

---

## 🔍 Recommended Testing Workflow

### Phase 1: Discovery (Run Once Per Server)

**Request:** `Get CapabilityStatement`

**What to check:**
- [ ] FHIR version (should be 4.0.1)
- [ ] Supported formats (json required, xml optional)
- [ ] Patient resource supported
- [ ] Which operations are supported (create, update, delete, search)
- [ ] Which search parameters are supported
- [ ] Advanced features (conditional create, subscriptions)

**Action:** Document findings in a spreadsheet

### Phase 2: Basic Operations

**1. Read Operations** (should work on all servers)
```
✓ Search All Patients (Basic)
✓ Search Patient by Name
✓ Read Patient by ID
```

**Expected:** All should return 200 OK

**2. Create Patient** (may fail on read-only servers)
```
✓ Create Patient (Client-Generated ID)
```

**Possible outcomes:**
- ✅ 201 Created - Server supports creation
- ❌ 405 Method Not Allowed - Read-only server
- ❌ 403 Forbidden - Insufficient permissions

**3. Update Patient** (may fail)
```
✓ Update Patient
```

**Possible outcomes:**
- ✅ 200 OK - Updated successfully
- ❌ 405 - Server doesn't support updates
- ❌ 403 - Insufficient permissions

**4. Delete Patient** (often not supported)
```
✓ Delete Patient
```

**Possible outcomes:**
- ✅ 204 No Content - Deleted
- ❌ 405 - Server doesn't support delete
- ❌ 501 Not Implemented - Delete not enabled

### Phase 3: Advanced Features

**1. Conditional Create**
```
✓ Conditional Create (If-None-Exist)
```

**Run twice** to verify it prevents duplicates:
- First run: Should create new patient (201)
- Second run: Should return existing patient (200)

**2. Polling Pattern**
```
✓ Search with _lastUpdated (Polling Pattern)
```

**Verify:**
- Returns patients updated since last poll time
- Can be used for real-time sync if subscriptions not supported

### Phase 4: Compatibility Testing

**1. Test Create Support**
```
✓ Test Patient Create Support
```

**Check console for:**
```
✅ Server SUPPORTS patient creation
or
❌ Server does NOT support patient creation (Method Not Allowed)
   This is likely a READ-ONLY FHIR server.
```

**2. Cleanup**
```
✓ Cleanup - Delete Test Patient
```

---

## 📝 Documenting Server Capabilities

### Create a Compatibility Matrix

As you test each server, fill out this template:

```markdown
## Server: [Server Name]

**Base URL:** [URL]
**FHIR Version:** [Version]
**Tested Date:** [Date]

### Supported Operations
- [x] Read Patient
- [x] Search Patient
- [ ] Create Patient - **REASON:** Read-only server
- [x] Update Patient
- [ ] Delete Patient - **REASON:** Not implemented

### Search Parameters
- [x] name
- [x] identifier
- [x] birthdate
- [x] gender
- [ ] address-city - **REASON:** Not supported
- [x] _lastUpdated

### Advanced Features
- [x] Conditional Create
- [ ] Subscriptions - **REASON:** Not enabled
- [x] Polling with _lastUpdated

### Notes
- Requires OAuth2 authentication
- Rate limit: 1000 requests/5 minutes
- Identifier system must use urn:oid format
```

---

## ⚠️ Common Issues & Solutions

### Issue 1: "Unauthorized" (401)

**Problem:** Missing or invalid authentication

**Solutions by Server:**

**HAPI Public:**
```
No auth needed - skip this
```

**OpenMRS:**
```
1. Add to request headers:
   Authorization: Basic YWRtaW46QWRtaW4xMjM=

2. Or use environment variable:
   Authorization: Basic {{auth_token}}
```

**Azure FHIR:**
```
1. Get Azure AD token first
2. Add to request headers:
   Authorization: Bearer [azure-ad-token]
```

### Issue 2: "Method Not Allowed" (405)

**Problem:** Server doesn't support the operation

**Example:**
```
DELETE /Patient/123 → 405 Method Not Allowed
```

**Solution:** Document this limitation

```csharp
// Your .NET client should handle this
try {
    await fhirClient.DeleteAsync(patient);
}
catch (FhirOperationException ex) when (ex.Status == HttpStatusCode.MethodNotAllowed) {
    _logger.Warning("Server doesn't support delete - patient will remain");
    // Don't treat as error - just log it
}
```

### Issue 3: "Patient identifier is required"

**Problem:** Server enforces required fields that FHIR spec doesn't require

**Solution:** Check CapabilityStatement or server documentation

```csharp
// Add required fields for specific servers
if (serverType == FhirServerType.Epic) {
    patient.Identifier = new List<Identifier> {
        new Identifier {
            System = "urn:oid:1.2.840.114350...",  // Epic requires specific OID
            Value = generatedId
        }
    };
    patient.BirthDate = "1990-01-15";  // Epic requires birthDate
}
```

### Issue 4: Subscriptions Not Working

**Problem:** Only ~40% of FHIR servers support subscriptions

**Solution:** Implement polling fallback

```csharp
public async Task StartNotificationMonitoring() {
    if (await SupportsSubscriptions()) {
        await SetupSubscription();
    } else {
        _logger.Info("Subscriptions not supported, using polling");
        await StartPolling();
    }
}
```

### Issue 5: Search Parameter Not Supported

**Problem:** Server returns 400 for valid search parameter

**Example:**
```
GET /Patient?address-city=Boston → 400 Bad Request
```

**Solution:** Use broader search + client-side filtering

```csharp
// Try specific search first
try {
    return await _client.SearchAsync<Patient>(
        new SearchParams().Where("address-city=Boston")
    );
} catch (FhirOperationException) {
    // Fall back to broader search
    var allPatients = await _client.SearchAsync<Patient>();
    return FilterClientSide(allPatients, city: "Boston");
}
```

---

## 🎯 Building Your Compatibility Layer

### Strategy 1: Feature Detection

```csharp
public class FhirServerCapabilities {
    public bool SupportsPatientCreate { get; set; }
    public bool SupportsConditionalCreate { get; set; }
    public bool SupportsSubscriptions { get; set; }
    public List<string> SupportedSearchParams { get; set; }
}

// Detect once, cache forever (or 24 hours)
var capabilities = await DiscoverCapabilities();
_cache.Set("server-capabilities", capabilities, TimeSpan.FromHours(24));
```

### Strategy 2: Graceful Degradation

```csharp
public async Task<Patient> CreatePatientAdaptive(Patient patient) {
    // Try best approach first
    if (_capabilities.SupportsConditionalCreate) {
        try {
            return await CreateConditional(patient);
        } catch { /* fall through */ }
    }

    // Fall back to standard create
    if (_capabilities.SupportsPatientCreate) {
        return await _client.CreateAsync(patient);
    }

    throw new NotSupportedException("Server is read-only");
}
```

### Strategy 3: Configuration Profiles

```json
{
  "servers": {
    "hapi": {
      "baseUrl": "http://hapi.fhir.org/baseR4",
      "auth": "none",
      "requiredFields": ["name"],
      "identifierSystemFormat": "http://your-org.com/patient-id"
    },
    "openmrs": {
      "baseUrl": "http://localhost:8080/openmrs/ws/fhir2/R4",
      "auth": "basic",
      "requiredFields": ["identifier", "name"],
      "identifierSystemFormat": "http://your-org.com/patient-id"
    },
    "epic": {
      "baseUrl": "https://fhir.epic.com/...",
      "auth": "smart-on-fhir",
      "requiredFields": ["identifier", "name", "birthDate"],
      "identifierSystemFormat": "urn:oid:1.2.840.114350.{environment}.{practice}"
    }
  }
}
```

---

## 📊 Collecting Test Results

### Create a Test Report

After testing each server, create a report:

```markdown
# FHIR Server Compatibility Test Results

## Test Date: 2024-10-24
## Tester: [Your Name]

---

### Server 1: HAPI FHIR Public

**URL:** http://hapi.fhir.org/baseR4
**Auth:** None
**FHIR Version:** 4.0.1

#### Results:
✅ All operations supported
✅ All search parameters work
✅ Subscriptions enabled
✅ No limitations found

**Recommendation:** Use as reference implementation

---

### Server 2: OpenMRS FHIR (Local)

**URL:** http://localhost:8080/openmrs/ws/fhir2/R4
**Auth:** Basic (admin/Admin123)
**FHIR Version:** 4.0.1

#### Results:
✅ CRUD operations work
✅ Most search parameters work
⚠️ address-city search not supported
⚠️ Subscriptions limited support
❌ Delete requires special permissions

**Recommendation:** Use polling instead of subscriptions

---

### Server 3: [Your Server Name]

**URL:** [URL]
**Auth:** [Type]
**FHIR Version:** [Version]

#### Results:
[Your findings]

**Recommendation:** [Your notes]
```

---

## 🔄 Automated Testing Script

### Using Postman Collection Runner

**1. Select Collection**
```
Universal FHIR R4 Client → Run
```

**2. Select Environment**
```
Choose: HAPI FHIR Public Server
```

**3. Select Requests to Run**
```
☑ Server Discovery & Capabilities
☑ Patient - Read & Search (all)
☑ Patient - Create (both)
☑ Patient - Update & Delete (both)
☑ Advanced - Conditional Operations (all)
☑ Compatibility Testing (all)
```

**4. Run**
```
Click "Run Universal FHIR R4 Client"
```

**5. Review Results**
```
Check summary:
- ✅ Passed
- ❌ Failed (expected for some servers)
- ⚠️ Warnings

Export results for documentation
```

### Test Against Multiple Servers

**Option A: Manual Switching**
1. Run collection with Environment A
2. Export results
3. Switch to Environment B
4. Run collection again
5. Compare results

**Option B: Newman (CLI)**
```bash
# Install Newman
npm install -g newman

# Test against HAPI
newman run Universal_FHIR_R4_Client.postman_collection.json \
  -e HAPI_FHIR_Public.postman_environment.json \
  --reporters cli,json \
  --reporter-json-export hapi-results.json

# Test against OpenMRS
newman run Universal_FHIR_R4_Client.postman_collection.json \
  -e OpenMRS_FHIR.postman_environment.json \
  --reporters cli,json \
  --reporter-json-export openmrs-results.json

# Compare results
diff hapi-results.json openmrs-results.json
```

---

## 💡 Key Insights for .NET Client

### 1. ALWAYS Check Capabilities First

```csharp
public async Task<FhirClient> ConnectToServer(string baseUrl) {
    var client = new FhirClient(baseUrl);

    // FIRST: Get capabilities
    var capabilities = await client.CapabilityStatementAsync();

    // Store what's supported
    _serverCapabilities = ParseCapabilities(capabilities);

    // Log warnings for missing features
    if (!_serverCapabilities.SupportsPatientCreate) {
        _logger.Warning("Server is READ-ONLY");
    }

    return client;
}
```

### 2. Don't Assume Feature Support

```csharp
// ❌ BAD: Assume delete works
await _client.DeleteAsync(patient);

// ✅ GOOD: Check first
if (_serverCapabilities.SupportsPatientDelete) {
    await _client.DeleteAsync(patient);
} else {
    _logger.Info("Delete not supported - marking as inactive instead");
    patient.Active = false;
    await _client.UpdateAsync(patient);
}
```

### 3. Implement Fallback Strategies

```csharp
// ❌ BAD: One approach only
var results = await _client.SearchAsync<Patient>(
    new SearchParams().Where("address-city=Boston")
);

// ✅ GOOD: Try specific, fall back to broad
try {
    return await _client.SearchAsync<Patient>(
        new SearchParams().Where("address-city=Boston")
    );
} catch (FhirOperationException) {
    var all = await _client.SearchAsync<Patient>();
    return FilterByCity(all, "Boston");
}
```

### 4. Log Everything

```csharp
_logger.Info($"Connecting to FHIR server: {baseUrl}");
_logger.Info($"Server: {capabilities.Software?.Name}");
_logger.Info($"FHIR Version: {capabilities.FhirVersion}");
_logger.Info($"Supports Create: {capabilities.SupportsCreate}");
_logger.Info($"Supports Subscriptions: {capabilities.SupportsSubscriptions}");

// Later this helps debug: "Why doesn't it work with Server X?"
```

---

## ✅ Testing Checklist

Before proceeding to .NET client development:

### Server Discovery
- [ ] Can connect to FHIR server
- [ ] Can retrieve CapabilityStatement
- [ ] Can parse supported operations
- [ ] Can identify FHIR version

### Read Operations
- [ ] Can read patient by ID
- [ ] Can search all patients
- [ ] Can search by name
- [ ] Can search by identifier
- [ ] Can handle pagination

### Write Operations
- [ ] Can create patient (if supported)
- [ ] Can update patient (if supported)
- [ ] Can delete patient (if supported)
- [ ] Can handle read-only servers gracefully

### Advanced Features
- [ ] Can use conditional create (if supported)
- [ ] Can poll with _lastUpdated
- [ ] Can set up subscriptions (if supported)
- [ ] Can handle missing features gracefully

### Error Handling
- [ ] Can parse OperationOutcome errors
- [ ] Can handle authentication failures
- [ ] Can handle rate limiting
- [ ] Can retry transient failures

### Multi-Server Testing
- [ ] Tested against at least 2 different FHIR servers
- [ ] Documented differences between servers
- [ ] Identified lowest common denominator features
- [ ] Created fallback strategies for unsupported features

---

## 🚀 Next Steps

Once you've completed testing:

1. **Document Your Findings**
   - Create compatibility matrix
   - Note server-specific quirks
   - Identify required vs optional features

2. **Design Your .NET Client**
   - Capability discovery on startup
   - Feature detection
   - Graceful degradation
   - Configuration profiles

3. **Implement Adaptive Logic**
   - Try best approach first
   - Fall back to alternatives
   - Never assume feature support
   - Log all decisions

4. **Build Test Suite**
   - Test against multiple servers
   - Automate compatibility testing
   - Regression testing
   - Continuous integration

---

## 📚 Additional Resources

- **FHIR R4 Specification:** http://hl7.org/fhir/R4/
- **FHIR Server List:** https://wiki.hl7.org/FHIR_Connectathon_Servers
- **HAPI FHIR Public Server:** http://hapi.fhir.org/
- **SMART Health IT Sandbox:** https://launch.smarthealthit.org/

---

**Ready to build your truly universal .NET FHIR client!** 🎉

**Remember:** "Universal" means "works everywhere with graceful degradation", not "works identically everywhere".
