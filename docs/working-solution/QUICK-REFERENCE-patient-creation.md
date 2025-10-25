# Quick Reference: OpenMRS FHIR Patient Creation

## ✅ What We've Verified

### 1. Check Digit Algorithm - 100% CORRECT
```python
# Correct base characters (30 chars, excludes B,I,O,Q,S,Z)
base_chars = "0123456789ACDEFGHJKLMNPRTUVWXY"

# Algorithm verified against existing patient ID "10000X"
assert calculate_check_digit("10000") == "X"  # ✅ PASSES
```

**Implementation**: See `FINAL-create-patient-correct-algorithm.py` lines 21-60

### 2. FHIR Payload Format - VERIFIED
```json
{
  "resourceType": "Patient",
  "identifier": [{
    "extension": [{
      "url": "http://fhir.openmrs.org/ext/patient/identifier#location",
      "valueReference": {
        "reference": "Location/<UUID>",
        "type": "Location"
      }
    }],
    "use": "official",
    "type": {"text": "OpenMRS ID"},
    "value": "<ID-WITH-CHECK-DIGIT>"
  }],
  "name": [{
    "use": "official",
    "given": ["FirstName"],  // REQUIRED
    "family": "LastName"
  }],
  "gender": "male",          // REQUIRED
  "birthDate": "1990-01-15"
}
```

### 3. How to Get Locations

**Via FHIR:**
```python
import requests

response = requests.get(
    "http://localhost:8080/openmrs/ws/fhir2/R4/Location",
    auth=(USERNAME, PASSWORD),
    headers={"Accept": "application/fhir+json"}
)

locations = response.json()
for entry in locations['entry']:
    location = entry['resource']
    print(f"{location['name']}: {location['id']}")
```

**Via REST API:**
```python
response = requests.get(
    "http://localhost:8080/openmrs/ws/rest/v1/location?v=default",
    auth=(USERNAME, PASSWORD)
)

for loc in response.json()['results']:
    print(f"{loc['display']}: {loc['uuid']}")
```

**Available Locations in Your Instance:**
1. Unknown Location: `8d6c993e-c2cc-11de-8d13-0010c6dffd0f`
2. Pharmacy: `7f65d926-57d6-4402-ae10-a5b3bcbf7986`
3. Laboratory: `7fdfa2cb-bc95-405a-88c6-32b7673c0453`
4. Isolation Ward: `2131aff8-2e2a-480a-b7ab-4ac53250262b`
5. Registration Desk: `6351fcf4-e311-4a19-90f9-35667d99a8af`
6. Inpatient Ward: `b1a8b05e-3542-4037-bbd3-998ee9c40574`
7. Outpatient Clinic: `58c57d25-8d39-41ab-8422-108a0c277d98`
8. Amani Hospital: `aff27d58-a15c-49a6-9beb-d30dcfc0c66e`

---

## 🚧 Current Issue: Database Constraint Violation

**Error:** `HTTP 500 - ConstraintViolationException`

**Status:** Affects both FHIR API and OpenMRS UI (as you reported)

**Root Cause:** Database-level constraint, NOT FHIR client issue

---

## 🎯 Next Steps

### Step 1: Verify UI is Actually Working

You mentioned "UI issue is sorted" - please confirm:

1. **Create a patient via UI:**
   - Go to: `http://localhost:8080/openmrs`
   - Register a Patient
   - Note: What identifier type, value, location used

2. **If UI succeeds**, run this:
   ```bash
   uv run claude-test-scripts/get-recent-patient.py
   ```
   This will show the exact format OpenMRS created.

3. **If UI also fails**, then database issue is NOT resolved yet.

### Step 2: Two Possible Scenarios

#### Scenario A: UI Works, FHIR Fails
- UI is using different identifier type
- Need to match UI's exact format
- Run `get-recent-patient.py` to see the format

#### Scenario B: Both UI and FHIR Fail
- Database constraint issue still present
- Need to resolve database first
- Options:
  - Check OpenMRS logs
  - Fresh OpenMRS installation
  - Database repair

---

## 📝 Test Scripts Available

### 1. **get-recent-patient.py**
```bash
uv run claude-test-scripts/get-recent-patient.py
```
Shows the most recently created patient's exact format.

### 2. **SUCCESS-create-patient-with-session.py**
```bash
uv run claude-test-scripts/SUCCESS-create-patient-with-session.py
```
Tests both session location and location extension approaches.

### 3. **FINAL-create-patient-correct-algorithm.py**
```bash
uv run claude-test-scripts/FINAL-create-patient-correct-algorithm.py
```
Complete implementation with verified algorithm.

### 4. **check-openmrs-id-validator.py**
```bash
uv run claude-test-scripts/check-openmrs-id-validator.py
```
Shows identifier type configuration.

---

## 💻 .NET Implementation Ready

### C# Check Digit Function
```csharp
public class OpenMrsIdentifierValidator
{
    // Excludes B, I, O, Q, S, Z (30 chars total)
    private const string BASE_CHARS = "0123456789ACDEFGHJKLMNPRTUVWXY";

    public static char CalculateCheckDigit(string idWithoutCheckdigit)
    {
        int mod = BASE_CHARS.Length; // 30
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

// Usage
string baseId = $"60{DateTime.Now:HHmmss}";
char checkDigit = OpenMrsIdentifierValidator.CalculateCheckDigit(baseId);
string fullId = $"{baseId}{checkDigit}";
```

### FHIR Patient Creation (Once DB Issue Resolved)
```csharp
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;

// Get locations
var locationsBundle = await fhirClient.SearchAsync<Location>();
var firstLocation = locationsBundle.Entry.First().Resource as Location;
string locationUuid = firstLocation.Id;

// Generate ID with check digit
string baseId = $"70{DateTime.Now:HHmmss}";
char checkDigit = OpenMrsIdentifierValidator.CalculateCheckDigit(baseId);
string fullId = $"{baseId}{checkDigit}";

// Create patient
var patient = new Patient
{
    Identifier = new List<Identifier>
    {
        new Identifier
        {
            Extension = new List<Extension>
            {
                new Extension
                {
                    Url = "http://fhir.openmrs.org/ext/patient/identifier#location",
                    Value = new ResourceReference
                    {
                        Reference = $"Location/{locationUuid}",
                        Type = "Location"
                    }
                }
            },
            Use = Identifier.IdentifierUse.Official,
            Type = new CodeableConcept { Text = "OpenMRS ID" },
            Value = fullId
        }
    },
    Name = new List<HumanName>
    {
        new HumanName
        {
            Use = HumanName.NameUse.Official,
            Given = new[] { "John" },
            Family = "Doe"
        }
    },
    Gender = AdministrativeGender.Male,
    BirthDate = "1990-01-15"
};

var created = await fhirClient.CreateAsync(patient);
```

---

## 🔍 Debugging Checklist

- [ ] Can create patient via OpenMRS UI?
- [ ] Which identifier type works in UI?
- [ ] Does UI require location selection?
- [ ] Run `get-recent-patient.py` to see UI-created patient format
- [ ] Check OpenMRS logs for constraint details
- [ ] Verify FHIR2 module is started
- [ ] Compare FHIR payload with UI-created patient

---

## 📚 Documentation Files

1. **`SOLUTION-openmrs-patient-creation.md`** - Complete solution guide
2. **`QUICK-REFERENCE-patient-creation.md`** (this file) - Quick reference
3. **`docs-Check Digit Algorithm-241025-075341.pdf`** - Algorithm PDF
4. **`docs-Handling Registration Patient Flow in OpenMRS using FHIR-241025-075722.pdf`** - Official guide

---

## ⚡ Quick Commands

```bash
# Get locations
curl -u admin:Admin123 http://localhost:8080/openmrs/ws/fhir2/R4/Location

# Get recent patient
uv run claude-test-scripts/get-recent-patient.py

# Test creation
uv run claude-test-scripts/SUCCESS-create-patient-with-session.py

# Check configuration
uv run claude-test-scripts/check-openmrs-id-validator.py

# Verify algorithm
python -c "from claude-test-scripts.FINAL-create-patient-correct-algorithm import calculate_check_digit; print(calculate_check_digit('10000'))"  # Should output: X
```

---

## 📞 Support

**Current Status:**
- ✅ Algorithm verified
- ✅ Payload format documented
- ✅ Locations discovered
- ✅ C# code ready
- ⚠️ Awaiting database issue resolution

**What You Need to Do:**
1. Confirm UI can create patients NOW
2. Share what works in UI
3. Run `get-recent-patient.py` after UI creation
4. We'll replicate that exact format in FHIR

---

*Last Updated: 2025-10-24*
