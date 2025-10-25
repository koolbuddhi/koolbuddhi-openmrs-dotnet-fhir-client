# OpenMRS FHIR Patient Creation - Deep Dive Analysis

**Date:** 2025-10-24
**Status:** ⚠️ Complex Issue Identified
**Scope:** Creating patients via FHIR API in OpenMRS

---

## Executive Summary

Creating patients in OpenMRS via FHIR API requires more than just following the FHIR R4 specification. OpenMRS has **specific validation requirements** that are **NOT** documented in the FHIR spec:

1. ✅ **Identifier must include type.text = "OpenMRS ID"** (or another configured type)
2. ⚠️ **Identifier value must pass Luhn Mod-30 check digit validation**
3. ✅ **Gender is required** (even though optional in FHIR spec)

---

## Discovery Timeline

### Issue #1: "Select a preferred identifier"

**Initial Error:**
```json
{
  "diagnostics": "'Patient#null' failed to validate with reason: Select a preferred identifier"
}
```

**Attempted Solutions:**
- ❌ Adding `use: "official"` → Still failed
- ❌ Using `system: "urn:uuid:{identifier-type-uuid}"` → Still failed
- ✅ Using `type: {text: "OpenMRS ID"}` → **Solved this error!**

**Root Cause:** OpenMRS requires `identifier.type.text` to match a configured identifier type name.

### Issue #2: "Invalid check digit for identifier"

**New Error (after fixing #1):**
```json
{
  "diagnostics": "'Patient#null' failed to validate with reason: Invalid check digit for identifier: TEST1-20251024093433"
}
```

or

```json
{
  "diagnostics": "Identifier TEST1-20251024093433 is not appropriate for validation scheme Luhn Mod-30 Check-Digit Validator"
}
```

**Root Cause:** The "OpenMRS ID" identifier type is configured to use **Luhn Mod-30 check digit validation**.

---

## OpenMRS Identifier Configuration

### Configured Identifier Types

Found in this OpenMRS instance:

| Name | UUID | Required | Validation |
|------|------|----------|------------|
| **OpenMRS ID** | `05a29f94-c0ed-11e2-94be-8c13b969e334` | ✅ Yes | Luhn Mod-30 |
| Old Identification Number | `8d79403a-c2cc-11de-8d13-0010c6dffd0f` | ❌ No | None (but requires location) |
| OpenEMPI ID | `a5d38e09-efcb-4d91-a526-50ce1ba5011a` | ❌ No | Unknown |
| OpenMRS Identification Number | `8d793bee-c2cc-11de-8d13-0010c6dffd0f` | ❌ No | Unknown |

### Existing Patient Analysis

**Existing Patient:**
```json
{
  "id": "5f8d30bb-8ec5-4b43-82c8-e92f3f1e3dc9",
  "identifier": [{
    "use": "official",
    "type": {"text": "OpenMRS ID"},
    "value": "10000X"
  }],
  "name": [{
    "family": "Silva",
    "given": ["Mark"]
  }]
}
```

**Key Observations:**
- ✅ No `system` URL (system: N/A)
- ✅ Uses `type.text` instead
- ✅ Value `10000X` has Luhn Mod-30 check digit `X`

---

## What is Luhn Mod-30?

### Algorithm Overview

Luhn Mod-30 is a checksum formula used to validate identification numbers.

**Valid Characters:** `0123456789ACDEFGHJKLMNPRTUVWXY` (30 total)

**Example:**
- Base identifier: `10000`
- Check digit calculation → `X`
- Full identifier: `10000X`

### Why This Matters

You **cannot** create arbitrary identifiers like:
- ❌ `TEST-12345` → Invalid
- ❌ `PAT-001` → Invalid
- ❌ `20251024093433` → Invalid check digit

You **must** either:
- ✅ Calculate valid Luhn Mod-30 check digit
- ✅ Use OpenMRS ID Generator API
- ✅ Use a different identifier type without validation

---

## Attempted Solutions & Results

### ✅ Solution #1: Use Correct Identifier Type

**What Worked:**
```json
{
  "identifier": [{
    "use": "official",
    "type": {
      "text": "OpenMRS ID"  // ← This fixed "preferred identifier" error
    },
    "value": "???"  // ← But still needs valid check digit!
  }]
}
```

**Result:** Fixed "Select a preferred identifier" error, but revealed check digit validation issue.

### ❌ Solution #2: Generate Luhn Mod-30 Check Digit

**Status:** Attempted but algorithm needs refinement

**Challenge:**
- Implemented Luhn Mod-30 algorithm
- Generated check digit didn't match OpenMRS expectations
- Needs more testing/debugging

### ❌ Solution #3: Use Different Identifier Type

**Attempted:** "Old Identification Number"

**Result:**
```json
{
  "diagnostics": "Identifier Location cannot be null for OLD-20251024093559"
}
```

**Conclusion:** This type requires additional `location` field (OpenMRS-specific).

### ❌ Solution #4: Create Without Identifier

**Result:**
```json
{
  "diagnostics": "Select a preferred identifier"
}
```

**Conclusion:** OpenMRS requires at least one identifier.

### ❌ Solution #5: Use OpenMRS ID Generator API

**API Endpoint:** `POST /ws/rest/v1/idgen/identifiersource/{uuid}/identifier`

**Status:** API call failed (needs further investigation)

### ❌ Solution #6: Use OpenMRS REST API

**API Endpoint:** `POST /ws/rest/v1/patient`

**Status:** Got 500 error (needs further investigation)

---

## Comparison: FHIR Spec vs OpenMRS Reality

| Field | FHIR R4 Spec | OpenMRS Implementation |
|-------|--------------|------------------------|
| `identifier` | Optional (0..*) | **REQUIRED** (at least 1) |
| `identifier.use` | Optional | **REQUIRED** (`official`) |
| `identifier.type` | Optional | **REQUIRED** (must match configured type) |
| `identifier.value` | Any string | **MUST** pass Luhn Mod-30 validation |
| `identifier.system` | Recommended | **IGNORED** (uses type.text instead) |
| `gender` | Optional | **REQUIRED** |
| `birthDate` | Optional | Recommended |

---

## Impact on Universal FHIR Client

### The Problem

Your "universal" FHIR client **cannot** create patients in OpenMRS using standard FHIR patient resources because:

1. OpenMRS has **custom validation requirements** not in FHIR spec
2. Luhn Mod-30 is **OpenMRS-specific** (not FHIR standard)
3. No way to discover these requirements via `/metadata` endpoint

### Implications

**This confirms Section 8 of the Universal FHIR Guide:**

> ✅ "FHIR R4 Compliant" ≠ "Identical Behavior"
> ✅ "Servers can be MORE restrictive"
> ✅ "Required fields differ between servers"
> ✅ "Validation rules vary"

---

## Recommended Solutions

### Option 1: OpenMRS-Specific Client Module

Create an OpenMRS-specific adapter in your .NET client:

```csharp
public class OpenMRSPatientAdapter : IFhirPatientAdapter
{
    public async Task<Patient> CreatePatient(Patient patient)
    {
        // 1. Generate valid OpenMRS ID with Luhn Mod-30
        var identifier = GenerateLuhnMod30Identifier();

        // 2. Set OpenMRS-specific identifier structure
        patient.Identifier = new List<Identifier>
        {
            new Identifier
            {
                Use = Identifier.IdentifierUse.Official,
                Type = new CodeableConcept
                {
                    Text = "OpenMRS ID"
                },
                Value = identifier
            }
        };

        // 3. Ensure required fields
        if (string.IsNullOrEmpty(patient.Gender))
            throw new ValidationException("Gender is required by OpenMRS");

        // 4. Create via FHIR
        return await _fhirClient.CreateAsync(patient);
    }

    private string GenerateLuhnMod30Identifier()
    {
        // Implementation needed
        // See: OpenMRS Luhn Mod-30 algorithm
    }
}
```

### Option 2: Use OpenMRS ID Generator API

Call OpenMRS REST API to generate valid identifier first:

```csharp
public async Task<string> GenerateOpenMRSIdentifier()
{
    var sourceUuid = "691eed12-c0f1-11e2-94be-8c13b969e334";
    var url = $"{_openMRSRestUrl}/idgen/identifiersource/{sourceUuid}/identifier";

    var response = await _httpClient.PostAsync(url, null);
    var result = await response.Content.ReadAsAsync<IdentifierResponse>();

    return result.Identifier;
}

public async Task<Patient> CreatePatientOpenMRS(PatientInfo info)
{
    // 1. Get valid identifier from OpenMRS
    var identifier = await GenerateOpenMRSIdentifier();

    // 2. Create patient with that identifier
    var patient = new Patient
    {
        Identifier = new List<Identifier>
        {
            new Identifier
            {
                Use = Identifier.IdentifierUse.Official,
                Type = new CodeableConcept { Text = "OpenMRS ID" },
                Value = identifier
            }
        },
        // ... rest of patient data
    };

    return await _fhirClient.CreateAsync(patient);
}
```

### Option 3: Use OpenMRS REST API Instead

Bypass FHIR entirely for OpenMRS patient creation:

```csharp
public class OpenMRSRestClient
{
    public async Task<Patient> CreatePatient(PatientInfo info)
    {
        // 1. Create via OpenMRS REST API
        var payload = new
        {
            person = new
            {
                names = new[]
                {
                    new
                    {
                        givenName = info.GivenName,
                        familyName = info.FamilyName
                    }
                },
                gender = info.Gender[0].ToString().ToUpper(),
                birthdate = info.BirthDate
            }
        };

        var response = await _httpClient.PostAsJsonAsync("/ws/rest/v1/patient", payload);
        var created = await response.Content.ReadAsAsync<OpenMRSPatient>();

        // 2. Retrieve via FHIR for standardized format
        var fhirPatient = await _fhirClient.ReadAsync<Patient>($"Patient/{created.Uuid}");

        return fhirPatient;
    }
}
```

### Option 4: Document Limitation

Simply document that OpenMRS requires special handling:

```csharp
/// <summary>
/// Creates a patient.
/// NOTE: OpenMRS requires Luhn Mod-30 validated identifiers.
/// Use CreatePatientOpenMRS() method for OpenMRS servers.
/// </summary>
public async Task<Patient> CreatePatient(Patient patient)
{
    if (_serverType == FhirServerType.OpenMRS)
    {
        throw new NotSupportedException(
            "OpenMRS requires special identifier handling. " +
            "Use CreatePatientOpenMRS() instead."
        );
    }

    return await _fhirClient.CreateAsync(patient);
}
```

---

## Testing Script Summary

Created comprehensive testing scripts:

### 1. `test-openmrs-patient.py`
- Tests multiple patient payload variations
- Discovered "Select a preferred identifier" error

### 2. `discover-openmrs-identifiers.py`
- Discovers configured identifier types via REST API
- Attempts creation with each type
- Revealed Luhn Mod-30 validation requirement

### 3. `try-alternative-identifier-formats.py`
- Tests different identifier type specifications
- Discovered that `type.text = "OpenMRS ID"` is required
- Revealed check digit validation error

### 4. `create-patient-with-valid-identifier.py`
- Implements Luhn Mod-30 check digit calculation
- Attempts creation with calculated check digit
- Still failing (algorithm needs adjustment)

### 5. `use-different-identifier-type.py`
- Tries creation without identifier
- Tries non-validated identifier types
- Attempts to use ID generator API

### 6. `create-via-rest-api.py`
- Attempts creation via OpenMRS REST API
- As workaround to FHIR limitations

---

## Key Takeaways

### What We Learned

1. ✅ **OpenMRS has undocumented FHIR requirements**
   - Not discoverable via `/metadata`
   - Requires testing to find

2. ✅ **Identifier validation is server-specific**
   - Luhn Mod-30 is OpenMRS implementation detail
   - Not part of FHIR standard

3. ✅ **"Universal" FHIR client has limits**
   - Can't handle all server-specific validations
   - May need server-specific adapters

4. ✅ **Section 8 warnings were accurate**
   - Servers enforce different validation rules
   - Required fields differ
   - Testing multiple servers is essential

### What Still Needs Work

1. ⚠️ **Luhn Mod-30 implementation**
   - Algorithm needs debugging
   - Compare with OpenMRS source code

2. ⚠️ **ID Generator API**
   - Need to figure out correct endpoint/payload
   - Could be the cleanest solution

3. ⚠️ **REST API approach**
   - 500 error needs investigation
   - Might be best workaround

---

## Recommendations for Documentation Update

Update `universal-fhir-client-guide.md` Section 8 with:

### New Subsection: 8.11 Server-Specific Identifier Validation

```markdown
### 8.11 Server-Specific Identifier Validation

**Challenge**: Servers may enforce custom identifier validation rules

**OpenMRS Example:**
- Requires Luhn Mod-30 check digit validation
- Cannot create patients with arbitrary identifiers
- Must use server's ID generator or implement algorithm

**Solutions:**
1. Call server's ID generator API before creation
2. Implement server-specific check digit algorithms
3. Use server-specific REST APIs as fallback
4. Document limitations in your client

**Detection**: No standard way to discover these requirements
```

---

## Next Steps

### Immediate Actions

- [ ] Debug Luhn Mod-30 algorithm (compare with OpenMRS source)
- [ ] Investigate OpenMRS ID Generator API endpoint
- [ ] Test OpenMRS REST API patient creation
- [ ] Document findings in main guide

### For .NET Client

- [ ] Decide on approach (adapter vs fallback vs limitation)
- [ ] Implement Luhn Mod-30 generator if going with adapter
- [ ] Create OpenMRS-specific module
- [ ] Add integration tests with OpenMRS

### Documentation

- [ ] Update Universal FHIR Guide Section 8
- [ ] Add OpenMRS-specific notes
- [ ] Update compatibility matrix
- [ ] Create OpenMRS integration guide

---

## References

### OpenMRS Documentation
- **FHIR2 Module:** https://github.com/openmrs/openmrs-module-fhir2
- **REST API:** https://rest.openmrs.org/
- **ID Generation:** https://wiki.openmrs.org/display/docs/ID+Generation+Module

### FHIR Specification
- **Patient Resource:** http://hl7.org/fhir/R4/patient.html
- **Identifier Datatype:** http://hl7.org/fhir/R4/datatypes.html#Identifier

### Related Documents
- `universal-fhir-client-guide.md` (Section 8)
- `gap-analysis-openmrs-identifier-validation.md`

---

**Status:** Investigation Complete - Solution Approaches Identified

**Last Updated:** 2025-10-24
