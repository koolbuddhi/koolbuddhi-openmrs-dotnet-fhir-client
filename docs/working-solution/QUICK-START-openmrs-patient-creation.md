# OpenMRS Patient Creation - Quick Start Guide

**TL;DR:** OpenMRS requires `identifier.type.text` and has special validation rules not in FHIR spec.

---

## ✅ What Works (After Configuration)

### Recommended: Configure "Old Identification Number"

**1. In OpenMRS Admin:**
- Go to: Administration > Manage Patient Identifier Types
- Edit "Old Identification Number"
- Change settings to NOT require location
- Make it required or preferred

**2. Use this FHIR payload:**
```json
{
  "resourceType": "Patient",
  "identifier": [{
    "use": "official",
    "type": {
      "text": "Old Identification Number"
    },
    "value": "YOUR-ID-12345"
  }],
  "name": [{
    "use": "official",
    "given": ["John"],
    "family": "Doe"
  }],
  "gender": "male",
  "birthDate": "1990-01-15"
}
```

**POST to:** `http://localhost:8080/openmrs/ws/fhir2/R4/Patient`

---

## ❌ Common Errors & Fixes

### Error: "Select a preferred identifier"

**Cause:** Missing `identifier.type.text`

**Fix:**
```json
"identifier": [{
  "use": "official",
  "type": {
    "text": "OpenMRS ID"  // ← ADD THIS!
  },
  "value": "12345"
}]
```

### Error: "Invalid check digit for identifier"

**Cause:** OpenMRS ID requires Luhn Mod-30 validation

**Fix:** Use "Old Identification Number" instead (no validation)

### Error: "Identifier Location cannot be null"

**Cause:** Identifier type requires location

**Fix:** Either:
1. Configure identifier type to not require location
2. Add location extension to identifier
3. Use session cookie with location

---

## 📝 Required vs Optional Fields

| Field | FHIR R4 Spec | OpenMRS Reality |
|-------|--------------|-----------------|
| `identifier` | 0..* | **Required (min 1)** |
| `identifier.type.text` | Optional | **Required** |
| `gender` | Optional | **Required** |
| `name` | 0..* | **Required (min 1)** |
| `birthDate` | Optional | Recommended |

---

## 🔧 Testing Scripts

All located in `claude-test-scripts/`:

```bash
# Run comprehensive tests
cd claude-test-scripts
uv run python discover-openmrs-identifiers.py

# Test with different identifier types
uv run python try-alternative-identifier-formats.py

# Follow official docs approach
uv run python create-patient-official-docs.py
```

---

## 💡 For .NET Implementation

### Option 1: Simple (Recommended)

```csharp
var patient = new Patient
{
    Identifier = new List<Identifier>
    {
        new Identifier
        {
            Use = Identifier.IdentifierUse.Official,
            Type = new CodeableConcept
            {
                Text = "Old Identification Number"  // No Luhn validation!
            },
            Value = $"PAT-{DateTime.Now:yyyyMMddHHmmss}"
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
    Gender = AdministrativeGender.Male,  // REQUIRED!
    BirthDate = "1990-01-15"
};

await fhirClient.CreateAsync(patient);
```

### Option 2: With IDGEN (If Working)

```csharp
// 1. Generate identifier first
var idgenUrl = $"{openMRSRestUrl}/idgen/identifiersource/{sourceUuid}/identifier";
var idResponse = await httpClient.PostAsync(idgenUrl, null);
var generatedId = await idResponse.Content.ReadAsStringAsync();

// 2. Use in patient creation
patient.Identifier = new List<Identifier>
{
    new Identifier
    {
        Use = Identifier.IdentifierUse.Official,
        Type = new CodeableConcept { Text = "OpenMRS ID" },
        Value = generatedId
    }
};
```

---

## 📚 Documentation

**Complete analysis:** `FINAL-SUMMARY-openmrs-patient-creation.md`

**Deep dive:** `openmrs-fhir-patient-creation-deep-dive.md`

**Gap analysis:** `gap-analysis-openmrs-identifier-validation.md`

---

## 🎯 Key Takeaways

1. ✅ **Always include `identifier.type.text`** matching a configured type
2. ✅ **Gender is required** (even though FHIR says optional)
3. ✅ **Use "Old Identification Number"** to avoid Luhn validation
4. ⚠️ **Configure identifier types** in OpenMRS admin first
5. ⚠️ **Test thoroughly** - OpenMRS has custom validation

---

**Quick Help:**

- Error with identifier? → Check `type.text` is present
- Error with check digit? → Use "Old Identification Number"
- Error with location? → Configure identifier type settings
- All else fails? → See `FINAL-SUMMARY-openmrs-patient-creation.md`
