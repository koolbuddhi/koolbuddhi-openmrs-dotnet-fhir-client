# OpenMRS POSTMAN Testing Guide

## Quick Start

This directory contains a complete POSTMAN collection for testing OpenMRS REST and FHIR APIs, specifically focused on patient creation workflows and master data dependencies.

---

## Files in This Directory

1. **OpenMRS_Patient_Creation_Workflow.postman_collection.json** - The main POSTMAN collection
2. **OpenMRS_Local.postman_environment.json** - Environment for local OpenMRS instance
3. **OpenMRS_Demo_Server.postman_environment.json** - Environment for OpenMRS demo server

---

## Step 1: Import into POSTMAN

### 1.1 Import Collection

1. Open POSTMAN
2. Click **Import** button (top left)
3. Select **OpenMRS_Patient_Creation_Workflow.postman_collection.json**
4. Click **Import**

### 1.2 Import Environment

Choose ONE environment based on your testing needs:

**Option A: Testing with Local OpenMRS Instance**
- Import **OpenMRS_Local.postman_environment.json**

**Option B: Testing with OpenMRS Demo Server**
- Import **OpenMRS_Demo_Server.postman_environment.json**

**Import Steps:**
1. Click **Environments** tab (left sidebar)
2. Click **Import**
3. Select the environment file
4. Click **Import**

### 1.3 Activate Environment

1. In the top-right corner, click the environment dropdown
2. Select either **"OpenMRS Local"** or **"OpenMRS Demo Server"**
3. Verify it's selected (should show checkmark)

---

## Step 2: Configure Environment (If Needed)

### For Local OpenMRS Instance

If using a local instance with different settings:

1. Click **Environments** → **OpenMRS Local**
2. Edit these variables if needed:
   - `server_host` - Default: `localhost`
   - `server_port` - Default: `8080`
   - `username` - Default: `admin`
   - `password` - Default: `Admin123`

3. If you changed username/password, update `auth_token`:
   - Open any Base64 encoder (e.g., https://www.base64encode.org/)
   - Encode: `username:password` (e.g., `admin:Admin123`)
   - Update `auth_token` with the result

### For Demo Server

The demo server environment is pre-configured. No changes needed!

---

## Step 3: Test the Collection (Recommended Order)

### 🎯 Testing Workflow

Follow this order to test the complete patient creation workflow:

#### **Phase 1: Authentication** ✅

1. **Get Session**
   - Verifies your credentials
   - Saves session ID for subsequent requests
   - ✅ **Expected Result**: Status 200, authenticated = true

#### **Phase 2: Fetch Master Data** ✅

Run these in sequence (or use "Run Collection" to automate):

2. **Get Patient Identifier Types**
   - Fetches all identifier types
   - Auto-saves first identifier type UUID to environment
   - ✅ **Expected Result**: Status 200, list of identifier types
   - 📋 **Check Console**: See all available identifier types

3. **Get Locations**
   - Fetches all locations
   - Auto-saves first location UUID to environment
   - ✅ **Expected Result**: Status 200, list of locations
   - 📋 **Check Console**: See all available locations

4. **Get Identifier Sources (IDGen)**
   - Fetches identifier generation sources
   - Auto-saves first source UUID to environment
   - ✅ **Expected Result**: Status 200, list of identifier sources
   - 📋 **Check Console**: See all available sources

#### **Phase 3: Generate Identifier** ✅

5. **Generate Patient Identifier**
   - Generates a unique patient identifier
   - Auto-saves generated identifier to environment
   - ✅ **Expected Result**: Status 200, identifier value (e.g., "10000Y")
   - 📋 **Check Console**: See the generated identifier
   - ⚠️ **Important**: You need a new identifier for each patient creation!

#### **Phase 4: Create Patient (REST API)** ✅

6. **Create Patient (REST)**
   - Creates a patient using REST API
   - Uses all previously saved UUIDs and generated identifier
   - Auto-saves patient UUID to environment
   - ✅ **Expected Result**: Status 201 Created
   - 📋 **Check Console**: See patient details (UUID, name, gender, birthdate)

7. **Get Patient by UUID (REST)**
   - Retrieves the patient you just created
   - ✅ **Expected Result**: Status 200, full patient data

8. **Search Patients by Name (REST)**
   - Search for patients by name
   - ✅ **Expected Result**: Status 200, list of matching patients

#### **Phase 5: Create Patient (FHIR API)** ✅

**⚠️ Important**: Generate a NEW identifier before creating FHIR patient!

9. **Generate Patient Identifier** (run again)
   - Get a fresh identifier for FHIR patient

10. **Create Patient (FHIR)**
    - Creates a patient using FHIR R4 API
    - Note: Uses `urn:uuid:` prefix for identifier system
    - Auto-saves FHIR patient ID to environment
    - ✅ **Expected Result**: Status 201 Created
    - 📋 **Check Console**: See FHIR patient details

11. **Get Patient by ID (FHIR)**
    - Retrieves FHIR patient
    - ✅ **Expected Result**: Status 200, FHIR Patient resource

12. **Search Patients by Name (FHIR)**
    - Search using FHIR API
    - ✅ **Expected Result**: Status 200, FHIR Bundle with results

13. **Search Patients by Identifier (FHIR)**
    - Search by the identifier you generated
    - ✅ **Expected Result**: Status 200, FHIR Bundle

14. **Get FHIR Capability Statement**
    - Retrieves server capabilities
    - ✅ **Expected Result**: Status 200, CapabilityStatement resource
    - 📋 **Use this to discover**: All supported resources, operations, search parameters

#### **Phase 6: Real-Time Notifications** ✅

15. **Get Recent Patient Feed (Atom)**
    - Polls the atom feed for patient events
    - ✅ **Expected Result**: Status 200, XML feed
    - 📋 **Look for**: `<title>create:org.openmrs.Patient</title>` entries
    - 💡 **Tip**: Create a patient first, then poll the feed to see the event

---

## Step 4: Automated Testing (Run Collection)

POSTMAN can run the entire collection automatically:

### 4.1 Using Collection Runner

1. Click on **OpenMRS Patient Creation Workflow** collection
2. Click **Run** (or three dots → Run collection)
3. Select requests to run (or select all)
4. Click **Run OpenMRS Patient Creation Workflow**

### 4.2 Recommended Run Order

**For Complete Workflow Test:**

1. Authentication
   - ✅ Get Session

2. Master Data
   - ✅ Get Patient Identifier Types
   - ✅ Get Locations
   - ✅ Get Identifier Sources

3. Patient Creation (REST)
   - ✅ Generate Patient Identifier
   - ✅ Create Patient (REST)
   - ✅ Get Patient by UUID (REST)

4. Patient Creation (FHIR)
   - ✅ Generate Patient Identifier (again for new patient)
   - ✅ Create Patient (FHIR)
   - ✅ Get Patient by ID (FHIR)

5. Search Operations
   - ✅ Search Patients by Name (REST)
   - ✅ Search Patients by Name (FHIR)
   - ✅ Search Patients by Identifier (FHIR)

6. Real-Time Feed
   - ✅ Get Recent Patient Feed

---

## Step 5: Understand What's Happening

### How the Collection Uses Variables

The collection automatically manages dependencies using environment variables:

```
Request 1: Get Patient Identifier Types
   ↓ Saves: identifier_type_uuid

Request 2: Get Locations
   ↓ Saves: location_uuid

Request 3: Get Identifier Sources
   ↓ Saves: identifier_source_uuid

Request 4: Generate Patient Identifier
   Uses: identifier_source_uuid
   ↓ Saves: generated_identifier

Request 5: Create Patient
   Uses: identifier_type_uuid, location_uuid, generated_identifier
   ↓ Saves: patient_uuid

Request 6: Get Patient by UUID
   Uses: patient_uuid
```

### What Gets Auto-Saved

The collection automatically saves these to your environment:

| Variable | Saved By | Used By |
|----------|----------|---------|
| `session_id` | Get Session | All requests (optional) |
| `identifier_type_uuid` | Get Patient Identifier Types | Create Patient |
| `location_uuid` | Get Locations | Create Patient |
| `identifier_source_uuid` | Get Identifier Sources | Generate Identifier |
| `generated_identifier` | Generate Patient Identifier | Create Patient |
| `patient_uuid` | Create Patient | Get Patient, Update Patient |
| `fhir_patient_id` | Create Patient (FHIR) | Get Patient (FHIR) |

**💡 Tip**: Check the **Console** (bottom of POSTMAN) to see what values are being saved!

---

## Step 6: Common Issues & Solutions

### Issue 1: "Unauthorized" (401)

**Problem**: Invalid credentials

**Solutions**:
- Verify `username` and `password` in environment
- Regenerate `auth_token` (base64 of `username:password`)
- Run "Get Session" first to verify credentials

### Issue 2: "Patient identifier type is required"

**Problem**: `identifier_type_uuid` not set

**Solution**: Run "Get Patient Identifier Types" first

### Issue 3: "Location is required"

**Problem**: `location_uuid` not set

**Solution**: Run "Get Locations" first

### Issue 4: "Identifier already exists"

**Problem**: Trying to reuse the same identifier

**Solution**: Run "Generate Patient Identifier" again to get a new unique identifier

### Issue 5: Empty `generated_identifier`

**Problem**: Forgot to generate identifier

**Solution**: Run "Generate Patient Identifier" before creating patient

### Issue 6: FHIR Patient Creation Fails

**Problem**: Wrong identifier.system format

**Solution**: Ensure you're using `urn:uuid:{{identifier_type_uuid}}` (with the prefix)

### Issue 7: Connection Refused

**Problem**: OpenMRS not running or wrong host/port

**Solutions**:
- Verify OpenMRS is running: `http://localhost:8080/openmrs`
- Check `server_host` and `server_port` in environment
- For local instance, ensure it's started
- For demo server, check internet connection

---

## Step 7: Viewing Results

### Console Output

The collection includes helpful console logging:

1. Open POSTMAN Console: View → Show Postman Console (or Alt+Ctrl+C / Cmd+Alt+C)
2. Run any request
3. See detailed logs with:
   - ✅ Success messages
   - 📋 Lists of available resources
   - 🔍 Search results
   - ⚠️ Warnings

**Example Console Output:**
```
✅ Session ID saved: E45C3CD24BA1EA8020D9E4927D0D093D
👤 Logged in as: admin

✅ Identifier Type UUID saved: 05a29f94-c0ed-11e2-94be-8c13b969e334
   Name: OpenMRS ID
   Description: OpenMRS patient identifier

📋 All Available Identifier Types:
   1. OpenMRS ID (05a29f94-c0ed-11e2-94be-8c13b969e334)
   2. Old Identification Number (1a339fe9-38bc-4ab3-b180-320988c0b968)

✅ Generated Identifier: 10000Y
   This identifier will be used for patient creation.

✅ Patient Created Successfully!
   UUID: a7e04421-525f-442f-8138-05b619d16def
   Display: 10000Y - John Doe
   Gender: M
   Birth Date: 1990-01-15
```

### Response Body

Each request shows the full JSON response in the **Body** tab:
- Click on a request
- Send it
- View **Body** tab to see the full response

### Test Results

The collection includes automated tests:
- View **Test Results** tab after running a request
- See pass/fail status for each assertion
- Example: "Status code is 200 ✓"

---

## Step 8: Modify and Experiment

### Change Patient Data

Edit the request body in **Create Patient (REST)** or **Create Patient (FHIR)**:

**Dynamic Variables** (auto-generated):
- `{{$randomFirstName}}` - Random first name
- `{{$randomLastName}}` - Random last name
- `{{$randomStreetAddress}}` - Random street address
- `{{$randomCity}}` - Random city

**Static Values**:
You can replace dynamic variables with static values:
```json
{
  "person": {
    "names": [{
      "givenName": "Jane",
      "familyName": "Smith"
    }],
    "gender": "F",
    "birthdate": "1985-06-20"
  }
}
```

### Test Different Search Parameters

Modify search requests:

**REST API Search:**
- Change `?q=John` to `?q=Jane`
- Add parameters: `?q=John&gender=M`

**FHIR API Search:**
- `?name=John`
- `?gender=male`
- `?birthdate=1990-01-15`
- `?identifier=10000Y`
- Combine: `?name=John&gender=male`

### Create Multiple Patients

To create multiple patients:

1. Run "Generate Patient Identifier"
2. Run "Create Patient (REST)" or "Create Patient (FHIR)"
3. Repeat steps 1-2 for each new patient

**💡 Pro Tip**: Use Collection Runner with iterations:
- Set iterations to 5
- Each iteration generates new identifier and creates new patient

---

## Step 9: Export Your Results

### Save Environment with Your UUIDs

After running the collection, your environment contains real UUIDs from your instance:

1. Click **Environments** → Your active environment
2. Click **Export** (three dots menu)
3. Save as `OpenMRS_[YourInstance]_Configured.postman_environment.json`
4. Use this configured environment for future sessions

### Export Collection

If you modified the collection:

1. Click on collection (three dots)
2. Click **Export**
3. Save with your changes

---

## Step 10: Next Steps

### ✅ After Successfully Testing

Once you've successfully tested the APIs, you're ready to:

1. **Document Your Instance's UUIDs**
   - Note the specific UUIDs for your instance
   - Save the configured environment

2. **Understand the Workflow**
   - Master data must be fetched first
   - Identifiers must be generated before patient creation
   - REST vs FHIR API differences

3. **Proceed to .NET Client Architecture**
   - You now have validated API knowledge
   - You understand the dependency chain
   - You can design your client with confidence

### 📚 Reference Materials

Keep these handy:
- **Comprehensive API Study**: `docs/openmrs-api-comprehensive-study.md`
- **This POSTMAN Collection**: For testing and validation
- **Configured Environment**: With your instance-specific UUIDs

---

## Advanced: Scripting and Automation

### Pre-request Scripts

The collection uses pre-request scripts to validate:

```javascript
// Example: Check if identifier was generated
if (!pm.environment.get("generated_identifier")) {
    console.log("⚠️ Warning: No identifier generated.");
}
```

### Test Scripts

The collection uses test scripts to:
- Validate responses
- Auto-save variables
- Log helpful information

**Example Test Script:**
```javascript
pm.test("Status code is 201 Created", function () {
    pm.response.to.have.status(201);
});

var jsonData = pm.response.json();
pm.environment.set("patient_uuid", jsonData.uuid);
console.log("✅ Patient UUID saved: " + jsonData.uuid);
```

### Adding Custom Tests

You can add your own tests:

1. Select a request
2. Go to **Tests** tab
3. Add JavaScript code
4. Use POSTMAN test snippets (right sidebar)

---

## Troubleshooting

### Can't Connect to Local OpenMRS

**Check if OpenMRS is running:**
```bash
# Test in browser
http://localhost:8080/openmrs

# Or use curl
curl http://localhost:8080/openmrs/ws/rest/v1/session
```

### Demo Server Issues

The demo server may occasionally be:
- Under maintenance
- Slow to respond
- Reset (all test data deleted)

**Solution**: Use local instance for development

### POSTMAN Console Not Showing Logs

1. View → Show Postman Console (or Alt+Ctrl+C)
2. Ensure it's open when running requests
3. Logs appear after request completes

### Variables Not Saving

1. Check correct environment is selected (top-right dropdown)
2. Look for test script errors in Console
3. Verify Tests tab shows "✓" checkmarks

---

## Quick Reference: Request Dependencies

```
┌─────────────────────────────────────────────────┐
│         DEPENDENCY CHAIN                        │
└─────────────────────────────────────────────────┘

1. Authentication (Optional)
   └─> Get Session

2. Master Data (Required, run once)
   ├─> Get Patient Identifier Types → identifier_type_uuid
   ├─> Get Locations → location_uuid
   └─> Get Identifier Sources → identifier_source_uuid

3. Patient Creation (Run for each patient)
   ├─> Generate Patient Identifier → generated_identifier
   └─> Create Patient (REST or FHIR)
         Uses: identifier_type_uuid, location_uuid, generated_identifier
         Returns: patient_uuid

4. Patient Operations (After creation)
   ├─> Get Patient by UUID
   ├─> Search Patients
   └─> Update Patient

5. Real-Time Sync
   └─> Get Recent Patient Feed (Atom)
```

---

## Support

### Documentation
- **Comprehensive API Study**: `docs/openmrs-api-comprehensive-study.md`
- **OpenMRS REST API Docs**: https://rest.openmrs.org/
- **OpenMRS FHIR Docs**: https://fhir.openmrs.org/

### Community
- **OpenMRS Talk**: https://talk.openmrs.org/
- **OpenMRS Wiki**: https://wiki.openmrs.org/

---

## Summary Checklist

Before proceeding to .NET client development:

- [ ] POSTMAN collection imported successfully
- [ ] Environment configured and activated
- [ ] Authentication tested (Get Session)
- [ ] Master data fetched (identifier types, locations, sources)
- [ ] Patient identifier generated successfully
- [ ] Patient created via REST API
- [ ] Patient created via FHIR API
- [ ] Search operations tested
- [ ] Atom feed polled successfully
- [ ] Environment exported with configured UUIDs
- [ ] All API dependencies understood

**Once all checkboxes are complete, you're ready to design your .NET client architecture!** ✅

---

**Happy Testing! 🚀**
