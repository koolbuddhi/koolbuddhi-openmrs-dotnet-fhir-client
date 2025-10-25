# Trae Progress: OpenMRS FHIR Patient CRUD

Date: 2025-10-24

## Overview
- Goal: Implement Patient CRUD against OpenMRS using FHIR, and resolve creation failures caused by required identifier location.
- Environment: `OPENMRS_FHIR_BASE_URL`, `OPENMRS_USERNAME`, `OPENMRS_PASSWORD`; optional `OPENMRS_LOCATION_UUID`, optional `OPENMRS_IDGEN_SOURCE_UUID`.

## FHIR CRUD Implementation
- Create:
  - Build `Patient` with one official `identifier` via `IdentifierService`.
  - Identifier fields: `use=official`, `type.text` from discovered `PatientIdentifierType`, `system=urn:uuid:{typeUuid}`, `value` generated via IDGen or Luhn-based fallback.
  - Added two location hints:
    - `identifier.assigner=Location/{LocationUuid}`.
    - OpenMRS-specific extension: `http://fhir.openmrs.org/ext/patient/identifier#location` with a `Location` reference.
  - Established session location by POSTing `{ sessionLocation: "{LocationUuid}" }` to `/openmrs/ws/rest/v1/session`, attaching `JSESSIONID` cookie to subsequent FHIR calls.
- Read:
  - Standard `GET Patient/{uuid}` using FHIR client.
- Update:
  - Standard FHIR `Update` of `Patient` after changing name.
- Delete:
  - Standard FHIR `Delete Patient/{uuid}`.

## FHIR Limitations Observed
- Identifier location requirement:
  - OpenMRS rejected FHIR `Patient` creation with `UnprocessableEntity` when `identifier location` was not recognized, even with `assigner` and the OpenMRS extension present.
  - The FHIR module did not reliably map the extension or `assigner` to the required REST `identifiers[].location` field.
- Session location:
  - Attaching a session location cookie did not resolve the creation error on its own; the module still enforced `identifier location` in the payload.
- Update behavior:
  - Updating `Patient.name[0].family` via FHIR did not persist; likely due to module constraints (e.g., partial support for updating name, need for `If-Match`/ETag, or differing behavior for records created via REST fallback).
- Delete behavior:
  - FHIR delete did not result in a subsequent 404 on read; OpenMRS may soft-delete (void) or require purge semantics not exposed via FHIR in this environment.

## Alternative Approach Implemented
- REST-backed creation fallback in `OpenMrsFhirClient.CreatePatientAsync`:
  - On FHIR `422 UnprocessableEntity` errors containing `identifier location`/`location cannot be null`/`preferred identifier`, create the patient via REST:
    - POST `/openmrs/ws/rest/v1/patient` with:
      - `person.names[].givenName/familyName`, `person.gender` (M/F), `person.birthdate`.
      - `identifiers[].identifier` (value), `identifiers[].preferred=true`.
      - `identifiers[].identifierType.uuid` parsed from FHIR `identifier.system`.
      - `identifiers[].location.uuid` using `OPENMRS_LOCATION_UUID` or discovered default location.
  - After REST success, read back the `Patient` via FHIR to maintain a consistent return type for callers.
- Default location discovery:
  - If no `OPENMRS_LOCATION_UUID`, GET `/openmrs/ws/rest/v1/location?v=default` and prefer the `Unknown` location if present, otherwise the first result.

## Test Outcomes
- Successes:
  - Create: `CreatePatient_ReturnsResourceWithId` passes via REST fallback; patient is then readable by FHIR.
  - Read: `ReadPatientById_ReturnsExpectedFields` passes.
- Pending/Failures:
  - Update: `UpdatePatient_ChangesPersist` fails (family name remains `Patient-Original`).
    - Likely causes: missing concurrency headers (`If-Match`), limited FHIR support for name changes, or differences when record originated via REST.
  - Delete: `DeletePatient_RemovesResource` fails to observe 404 after delete.
    - Likely causes: soft-delete (void) semantics vs hard purge, or FHIR delete not mapping to REST purge.

## Current Guidance
- Creation: Use FHIR first; automatically fall back to REST if `identifier location` errors occur.
- Reads: Use FHIR.
- Updates: Consider REST update for `person` name fields to ensure persistence; keep FHIR for fields demonstrated to support update.
- Deletes: Consider REST delete with purge when you require strict non-existence; otherwise adapt the test to expect soft-delete behavior.

## Next Steps (Deferred)
- Implement REST-backed update for patient name changes, reading back via FHIR afterward.
- Implement REST delete with purge option; confirm FHIR read returns 404 post-purge.
- Re-verify whether the OpenMRS FHIR module version supports mapping the location extension and `assigner`—enable pure-FHIR creation if confirmed.
- Add ETag-aware updates (use `meta.versionId` and `If-Match`) if required by the server.
- Document environment requirements and assumptions in README for reproducibility.

## Environment Notes
- Required: `OPENMRS_FHIR_BASE_URL`, `OPENMRS_USERNAME`, `OPENMRS_PASSWORD`.
- Optional: `OPENMRS_LOCATION_UUID` (recommended to avoid discovery call), `OPENMRS_IDGEN_SOURCE_UUID`.
- If no `LocationUuid`, client auto-discovers a default location, preferring `Unknown`.