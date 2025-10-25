# Plan: .NET FHIR Client (Hl7.Fhir.R4) with Patient CRUD against OpenMRS

## Goal
Build a minimal .NET client using Firely’s `Hl7.Fhir.R4` to perform end‑to‑end CRUD (Create, Read, Update, Delete) operations on `Patient` against a local OpenMRS FHIR R4 endpoint, with automated tests demonstrating each operation.

## Assumptions
- Local OpenMRS is running and exposes FHIR R4 at a URL like:
  - `http://localhost:8080/openmrs/ws/fhir2/R4` (typical for OpenMRS FHIR2 module)
- Test credentials are available and permitted to create/update/delete `Patient` resources.
- Some OpenMRS deployments require a valid patient identifier (e.g., “OpenMRS ID” with Luhn Mod-30 check digit). Tests will support:
  - Configurable identifier system and value via environment/config, or
  - Optional pre-generation via IDGEN REST if available.

## Prerequisites
- .NET SDK `>= 8.0` (or `>= 6.0` if preferred)
- NuGet access to install `Hl7.Fhir.R4`
- Credentials for OpenMRS (`username` / `password`)

## Project Structure
```
 dotnet-sample/
 ├── OpenMrsFhirSample.sln
 ├── OpenMrs.Fhir.Client/          # Class library wrapping Firely FhirClient
 ├── OpenMrs.Fhir.Tests/           # xUnit tests for Patient CRUD
 └── PLAN.md
```

## Configuration
Use environment variables (or a local `appsettings.json`) for runtime configuration:
- `OPENMRS_FHIR_BASE_URL` e.g., `http://localhost:8080/openmrs/ws/fhir2/R4`
- `OPENMRS_USERNAME`
- `OPENMRS_PASSWORD`
- Optional (if required by your server):
  - `OPENMRS_IDENTIFIER_SYSTEM` (namespace/URI to tag identifiers)
  - `OPENMRS_IDGEN_SOURCE_UUID` (if using IDGEN REST to pre-generate IDs)

## Setup Steps
1. Create solution and projects
   - `dotnet new sln -n OpenMrsFhirSample`
   - `dotnet new classlib -n OpenMrs.Fhir.Client -f net8.0`
   - `dotnet new xunit -n OpenMrs.Fhir.Tests -f net8.0`
   - `dotnet sln OpenMrsFhirSample.sln add OpenMrs.Fhir.Client OpenMrs.Fhir.Tests`

2. Add packages
   - Client: `dotnet add OpenMrs.Fhir.Client package Hl7.Fhir.R4`
   - Tests: `dotnet add OpenMrs.Fhir.Tests package xunit`
   - Tests (optional): `dotnet add OpenMrs.Fhir.Tests package FluentAssertions`

3. Wire up a thin client wrapper
   - Create `OpenMrsFhirClient` to encapsulate Firely’s `FhirClient` with:
     - Base URL from env/config
     - Basic auth header injection
     - Helpful defaults (`PreferredReturn = ReturnRepresentation`)

## Client Implementation (Outline)
- `OpenMrsFhirClient` responsibilities:
  - Construct `FhirClient` with base URL and settings
  - Inject Basic Auth on requests
  - Provide methods:
    - `Task<Patient> CreatePatientAsync(Patient p)`
    - `Task<Patient> ReadPatientAsync(string id)`
    - `Task<Patient> UpdatePatientAsync(Patient p)`
    - `Task DeletePatientAsync(string id)`
  - Optional helpers:
    - `Task<string> GenerateIdentifierAsync()` via OpenMRS IDGEN REST if configured
    - `Patient BuildMinimalPatient(...)` to standardize test data

- Minimal `Patient` example (pseudocode):
  ```csharp
  var p = new Patient
  {
      Name = new [] { new HumanName { Given = new [] { "Test" }, Family = "Patient" } },
      Gender = AdministrativeGender.Male,
      BirthDate = "1980-01-01",
      Identifier = new []
      {
          new Identifier
          {
              System = identifierSystem,        // configurable, may be required by OpenMRS
              Value = generatedOrProvidedValue  // via IDGEN or env/config
          }
      }
  };
  ```

- Auth injection (two options):
  - Use `HttpClient` with `Authorization: Basic base64(user:pass)` and pass to `FhirClient`
  - Or use `FhirClientSettings` hooks to add headers before requests

## Test Implementation (xUnit)
- Test scenarios (each independent, clean up if necessary):
  1. `CreatePatient_ReturnsResourceWithId`
     - Arrange: minimal valid `Patient` (with identifier if server requires)
     - Act: create via `CreatePatientAsync`
     - Assert: returned resource has `Id` and expected fields

  2. `ReadPatientById_ReturnsExpectedFields`
     - Arrange: ensure a patient exists (create or use ID from test 1)
     - Act: read via `ReadPatientAsync(id)`
     - Assert: verify name, gender, birthDate, identifier

  3. `UpdatePatient_ChangesPersist`
     - Arrange: existing patient
     - Act: modify a field (e.g., add address or change family name) and call `UpdatePatientAsync`
     - Assert: read back and verify changes persisted

  4. `DeletePatient_RemovesResource`
     - Arrange: existing patient
     - Act: delete via `DeletePatientAsync(id)`
     - Assert: attempt to read should yield not found (handle error/exception appropriately)

- Test utilities:
  - `TestConfig` reads env vars for base URL and credentials
  - `TestDataFactory` creates minimal `Patient`
  - `IdGenHelper` (optional) to fetch an identifier via REST if configured

## Running
- Set env vars:
  - On Windows PowerShell:
    ```powershell
    $env:OPENMRS_FHIR_BASE_URL = "http://localhost:8080/openmrs/ws/fhir2/R4"
    $env:OPENMRS_USERNAME = "admin"
    $env:OPENMRS_PASSWORD = "Admin123"
    # Optional:
    $env:OPENMRS_IDENTIFIER_SYSTEM = "http://openmrs.org/id"
    $env:OPENMRS_IDGEN_SOURCE_UUID = "<uuid>"
    ```
- Run tests:
  - `dotnet test OpenMrsFhirSample.sln -v minimal`

## Notes & Edge Cases
- Identifier requirements vary by site; if `Create` fails due to missing/invalid identifier:
  - Provide a valid identifier value from env/config, or
  - Call OpenMRS IDGEN REST to fetch a valid identifier before `Create`.
- Deletion policies vary; some sites may disable FHIR `DELETE` or perform soft-deletes.
  - If `DELETE` is not supported, consider marking this test as skipped with a clear message.
- Ensure your OpenMRS user has permissions for FHIR CRUD.

## Stretch Goals (Optional)
- Add CI workflow to run tests against a local/dev OpenMRS instance
- Add retry/backoff for transient network errors
- Add logging and richer error handling around FHIR operations

## Deliverables
- `OpenMrs.Fhir.Client`: Thin wrapper around `FhirClient` with auth & helpers
- `OpenMrs.Fhir.Tests`: xUnit tests covering Patient CRUD
- Documentation: This `PLAN.md` and brief README in each project