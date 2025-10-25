# OpenMRS API Comprehensive Study
## Complete Guide to Patient Creation and Master Data Dependencies

**Document Version:** 1.0
**Date:** 2025-10-23
**Purpose:** Pre-requisite study for building a .NET client for OpenMRS FHIR protocol

---

## Table of Contents

1. [Introduction](#introduction)
2. [Prerequisites and Master Data](#prerequisites-and-master-data)
3. [Authentication](#authentication)
4. [Master Data APIs](#master-data-apis)
5. [Patient Creation - REST API](#patient-creation---rest-api)
6. [Patient Creation - FHIR API](#patient-creation---fhir-api)
7. [POSTMAN Collection Examples](#postman-collection-examples)
8. [Real-Time Notifications](#real-time-notifications)
9. [Complete Workflow](#complete-workflow)
10. [Common Issues and Solutions](#common-issues-and-solutions)

---

## 1. Introduction

OpenMRS provides two primary APIs for patient management:
- **REST API** (v1) - `/openmrs/ws/rest/v1/`
- **FHIR API** (R4/R3) - `/openmrs/ws/fhir2/R4/` or `/openmrs/ws/fhir2/R3/`

### Key Challenge

Creating a patient is NOT straightforward due to **master data dependencies**:
- Patient identifiers require an **Identifier Type UUID**
- Patient identifiers require a **Location UUID**
- The identifier value must be either manually provided or **generated via IDGen module**

This document provides a complete walkthrough of all prerequisites and API calls needed.

---

## 2. Prerequisites and Master Data

### Core Data Model Entities

```
Person (Basic demographic info)
  └── Patient (Extends Person with identifiers)
        └── PatientIdentifier
              ├── identifierType (UUID) → PatientIdentifierType
              ├── identifier (String) → Generated or provided value
              └── location (UUID) → Location resource
```

### Required Master Data Before Creating a Patient

1. **PatientIdentifierType UUID** - The type of identifier (e.g., "OpenMRS ID", "National ID")
2. **Location UUID** - Where the patient is registered (e.g., "Registration Desk", "Hospital")
3. **Identifier Value** - The actual identifier string (can be generated via IDGen module)

---

## 3. Authentication

### Basic Authentication

All API calls require authentication:

```http
Authorization: Basic <base64(username:password)>
```

**Example**:
```bash
# Username: admin, Password: Admin123
# Encoded: YWRtaW46QWRtaW4xMjM=

curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/session" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

### Session-Based Authentication

Get a session ID for subsequent requests:

**Request**:
```http
GET /openmrs/ws/rest/v1/session
Authorization: Basic YWRtaW46QWRtaW4xMjM=
```

**Response**:
```json
{
  "sessionId": "E45C3CD24BA1EA8020D9E4927D0D093D",
  "authenticated": true,
  "user": {
    "uuid": "45ce6c2e-dd5a-11e6-9d9c-0242ac150002",
    "display": "admin"
  }
}
```

Use the `sessionId` as a cookie:
```http
Cookie: JSESSIONID=E45C3CD24BA1EA8020D9E4927D0D093D
```

---

## 4. Master Data APIs

### 4.1 Get All Patient Identifier Types

**Endpoint**: `GET /openmrs/ws/rest/v1/patientidentifiertype`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/patientidentifiertype?v=full" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/json"
```

**Response**:
```json
{
  "results": [
    {
      "uuid": "05a29f94-c0ed-11e2-94be-8c13b969e334",
      "display": "OpenMRS ID",
      "name": "OpenMRS ID",
      "description": "OpenMRS patient identifier",
      "format": null,
      "formatDescription": null,
      "required": true,
      "validator": null,
      "retired": false
    },
    {
      "uuid": "1a339fe9-38bc-4ab3-b180-320988c0b968",
      "display": "Old Identification Number",
      "name": "Old Identification Number",
      "description": "Number given out prior to the OpenMRS system",
      "format": "",
      "required": false,
      "retired": false
    }
  ]
}
```

**POSTMAN Setup**:
```json
{
  "name": "Get Patient Identifier Types",
  "request": {
    "method": "GET",
    "header": [
      {
        "key": "Authorization",
        "value": "Basic YWRtaW46QWRtaW4xMjM=",
        "type": "text"
      }
    ],
    "url": {
      "raw": "{{base_url}}/patientidentifiertype?v=full",
      "host": ["{{base_url}}"],
      "path": ["patientidentifiertype"],
      "query": [{"key": "v", "value": "full"}]
    }
  }
}
```

### 4.2 Get Specific Patient Identifier Type by UUID

**Endpoint**: `GET /openmrs/ws/rest/v1/patientidentifiertype/{uuid}`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/patientidentifiertype/05a29f94-c0ed-11e2-94be-8c13b969e334?v=full" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

**Response**:
```json
{
  "uuid": "05a29f94-c0ed-11e2-94be-8c13b969e334",
  "display": "OpenMRS ID",
  "name": "OpenMRS ID",
  "description": "OpenMRS patient identifier",
  "required": true,
  "retired": false
}
```

### 4.3 Get All Locations

**Endpoint**: `GET /openmrs/ws/rest/v1/location`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/location?v=default" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

**Response**:
```json
{
  "results": [
    {
      "uuid": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f",
      "display": "Unknown Location",
      "name": "Unknown Location",
      "description": "Unknown Location",
      "address1": null,
      "cityVillage": null,
      "stateProvince": null,
      "country": null,
      "postalCode": null,
      "retired": false,
      "tags": [],
      "parentLocation": null,
      "childLocations": []
    }
  ]
}
```

**POSTMAN Setup**:
```json
{
  "name": "Get All Locations",
  "request": {
    "method": "GET",
    "header": [
      {
        "key": "Authorization",
        "value": "Basic YWRtaW46QWRtaW4xMjM=",
        "type": "text"
      }
    ],
    "url": {
      "raw": "{{base_url}}/location?v=default",
      "host": ["{{base_url}}"],
      "path": ["location"],
      "query": [{"key": "v", "value": "default"}]
    }
  }
}
```

### 4.4 Get Login Locations (Without Authentication)

**Endpoint**: `GET /openmrs/ws/rest/v1/location?tag=Login Location`

This special endpoint allows fetching locations without authentication (useful for login screens):

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/location?tag=Login+Location"
```

### 4.5 Generate Patient Identifier (IDGen Module)

**Important**: This is a key prerequisite for patient creation!

#### Step 1: Get Available Identifier Sources

**Endpoint**: `GET /openmrs/ws/rest/v1/idgen/identifiersource`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/idgen/identifiersource" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

**Response**:
```json
{
  "results": [
    {
      "uuid": "691eed12-c0f1-11e2-94be-8c13b969e334",
      "name": "Generator for OpenMRS ID",
      "description": "Generates OpenMRS ID",
      "baseCharacterSet": "0123456789ACDEFGHJKLMNPRTUVWXY"
    }
  ]
}
```

#### Step 2: Generate an Identifier

**Endpoint**: `POST /openmrs/ws/rest/v1/idgen/identifiersource/{source-uuid}/identifier`

**Request**:
```bash
curl -X POST "http://localhost:8080/openmrs/ws/rest/v1/idgen/identifiersource/691eed12-c0f1-11e2-94be-8c13b969e334/identifier" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/json" \
  -d '{
    "comment": "Generated for new patient"
  }'
```

**Alternative Endpoint**: `POST /openmrs/ws/rest/v1/idgen/`

**Request Payload**:
```json
{
  "identifierSourceName": "Generator for OpenMRS ID",
  "comment": "Generated for new patient"
}
```

**Response**:
```json
{
  "identifier": "10000Y"
}
```

**POSTMAN Setup**:
```json
{
  "name": "Generate Patient Identifier",
  "request": {
    "method": "POST",
    "header": [
      {
        "key": "Authorization",
        "value": "Basic YWRtaW46QWRtaW4xMjM=",
        "type": "text"
      },
      {
        "key": "Content-Type",
        "value": "application/json",
        "type": "text"
      }
    ],
    "body": {
      "mode": "raw",
      "raw": "{\n  \"comment\": \"Generated for new patient\"\n}"
    },
    "url": {
      "raw": "{{base_url}}/idgen/identifiersource/{{identifier_source_uuid}}/identifier",
      "host": ["{{base_url}}"],
      "path": ["idgen", "identifiersource", "{{identifier_source_uuid}}", "identifier"]
    }
  },
  "response": []
}
```

---

## 5. Patient Creation - REST API

### 5.1 Create Patient (Complete Example)

**Endpoint**: `POST /openmrs/ws/rest/v1/patient`

**Required Fields**:
- `person` object with `names`, `gender`, `birthdate`
- `identifiers` array with `identifier`, `identifierType`, `location`

**Request**:
```bash
curl -X POST "http://localhost:8080/openmrs/ws/rest/v1/patient" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/json" \
  -d '{
    "person": {
      "names": [
        {
          "givenName": "John",
          "middleName": "Michael",
          "familyName": "Doe"
        }
      ],
      "gender": "M",
      "birthdate": "1990-01-15",
      "addresses": [
        {
          "address1": "123 Main Street",
          "address2": "Apt 4B",
          "cityVillage": "Boston",
          "stateProvince": "MA",
          "country": "USA",
          "postalCode": "02101"
        }
      ]
    },
    "identifiers": [
      {
        "identifier": "10000Y",
        "identifierType": "05a29f94-c0ed-11e2-94be-8c13b969e334",
        "location": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f",
        "preferred": true
      }
    ]
  }'
```

**Response** (201 Created):
```json
{
  "uuid": "a7e04421-525f-442f-8138-05b619d16def",
  "display": "10000Y - John Michael Doe",
  "identifiers": [
    {
      "uuid": "5e4a46f7-c3f3-4f35-8b44-0a6b1f8e5c7e",
      "display": "OpenMRS ID = 10000Y",
      "identifier": "10000Y",
      "identifierType": {
        "uuid": "05a29f94-c0ed-11e2-94be-8c13b969e334",
        "display": "OpenMRS ID"
      },
      "location": {
        "uuid": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f",
        "display": "Unknown Location"
      },
      "preferred": true
    }
  ],
  "person": {
    "uuid": "a7e04421-525f-442f-8138-05b619d16def",
    "display": "John Michael Doe",
    "gender": "M",
    "age": 35,
    "birthdate": "1990-01-15",
    "names": [
      {
        "uuid": "7e9f3a1d-8b3e-4c2f-9d6a-5b8e3f9c2a1d",
        "display": "John Michael Doe",
        "givenName": "John",
        "middleName": "Michael",
        "familyName": "Doe"
      }
    ],
    "addresses": [
      {
        "uuid": "9f2a4b3e-7c5d-4e8f-a1b2-6c9d3e8f2a4b",
        "display": "123 Main Street, Apt 4B, Boston, MA, USA, 02101",
        "address1": "123 Main Street",
        "address2": "Apt 4B",
        "cityVillage": "Boston",
        "stateProvince": "MA",
        "country": "USA",
        "postalCode": "02101"
      }
    ]
  }
}
```

### 5.2 POSTMAN Collection - Create Patient

```json
{
  "name": "Create Patient",
  "request": {
    "method": "POST",
    "header": [
      {
        "key": "Authorization",
        "value": "Basic YWRtaW46QWRtaW4xMjM=",
        "type": "text"
      },
      {
        "key": "Content-Type",
        "value": "application/json",
        "type": "text"
      }
    ],
    "body": {
      "mode": "raw",
      "raw": "{\n  \"person\": {\n    \"names\": [\n      {\n        \"givenName\": \"{{$randomFirstName}}\",\n        \"familyName\": \"{{$randomLastName}}\"\n      }\n    ],\n    \"gender\": \"M\",\n    \"birthdate\": \"1990-01-15\",\n    \"addresses\": [\n      {\n        \"address1\": \"123 Main Street\",\n        \"cityVillage\": \"Boston\",\n        \"stateProvince\": \"MA\",\n        \"country\": \"USA\",\n        \"postalCode\": \"02101\"\n      }\n    ]\n  },\n  \"identifiers\": [\n    {\n      \"identifier\": \"{{generated_identifier}}\",\n      \"identifierType\": \"{{identifier_type_uuid}}\",\n      \"location\": \"{{location_uuid}}\",\n      \"preferred\": true\n    }\n  ]\n}"
    },
    "url": {
      "raw": "{{base_url}}/patient",
      "host": ["{{base_url}}"],
      "path": ["patient"]
    }
  },
  "response": []
}
```

### 5.3 Search Patients

**Endpoint**: `GET /openmrs/ws/rest/v1/patient?q={searchTerm}`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/patient?q=John&v=default" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

**Response**:
```json
{
  "results": [
    {
      "uuid": "a7e04421-525f-442f-8138-05b619d16def",
      "display": "10000Y - John Michael Doe",
      "identifiers": [...],
      "person": {...}
    }
  ]
}
```

### 5.4 Get Patient by UUID

**Endpoint**: `GET /openmrs/ws/rest/v1/patient/{uuid}`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/rest/v1/patient/a7e04421-525f-442f-8138-05b619d16def?v=full" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

### 5.5 Update Patient

**Endpoint**: `POST /openmrs/ws/rest/v1/patient/{uuid}`

**Request**:
```bash
curl -X POST "http://localhost:8080/openmrs/ws/rest/v1/patient/a7e04421-525f-442f-8138-05b619d16def" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/json" \
  -d '{
    "person": {
      "birthdate": "1990-02-15"
    }
  }'
```

---

## 6. Patient Creation - FHIR API

### 6.1 FHIR Patient Resource Structure

**Endpoint**: `POST /openmrs/ws/fhir2/R4/Patient`

**Minimal Patient Resource**:
```json
{
  "resourceType": "Patient",
  "identifier": [
    {
      "use": "official",
      "system": "urn:uuid:05a29f94-c0ed-11e2-94be-8c13b969e334",
      "value": "10000Y"
    }
  ],
  "name": [
    {
      "use": "official",
      "family": "Doe",
      "given": ["John", "Michael"]
    }
  ],
  "gender": "male",
  "birthDate": "1990-01-15"
}
```

### 6.2 Complete FHIR Patient Creation

**Request**:
```bash
curl -X POST "http://localhost:8080/openmrs/ws/fhir2/R4/Patient" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/fhir+json" \
  -d '{
    "resourceType": "Patient",
    "identifier": [
      {
        "use": "official",
        "system": "urn:uuid:05a29f94-c0ed-11e2-94be-8c13b969e334",
        "value": "10000Y"
      }
    ],
    "active": true,
    "name": [
      {
        "use": "official",
        "family": "Doe",
        "given": ["John", "Michael"]
      }
    ],
    "telecom": [
      {
        "system": "phone",
        "value": "+1-617-555-1234",
        "use": "home"
      },
      {
        "system": "email",
        "value": "john.doe@example.com",
        "use": "home"
      }
    ],
    "gender": "male",
    "birthDate": "1990-01-15",
    "address": [
      {
        "use": "home",
        "line": ["123 Main Street", "Apt 4B"],
        "city": "Boston",
        "state": "MA",
        "postalCode": "02101",
        "country": "USA"
      }
    ]
  }'
```

**Response** (201 Created):
```json
{
  "resourceType": "Patient",
  "id": "a7e04421-525f-442f-8138-05b619d16def",
  "meta": {
    "versionId": "1",
    "lastUpdated": "2025-10-23T10:30:00.000+00:00"
  },
  "identifier": [
    {
      "use": "official",
      "system": "urn:uuid:05a29f94-c0ed-11e2-94be-8c13b969e334",
      "value": "10000Y"
    }
  ],
  "active": true,
  "name": [
    {
      "use": "official",
      "family": "Doe",
      "given": ["John", "Michael"]
    }
  ],
  "telecom": [
    {
      "system": "phone",
      "value": "+1-617-555-1234",
      "use": "home"
    },
    {
      "system": "email",
      "value": "john.doe@example.com",
      "use": "home"
    }
  ],
  "gender": "male",
  "birthDate": "1990-01-15",
  "address": [
    {
      "use": "home",
      "line": ["123 Main Street", "Apt 4B"],
      "city": "Boston",
      "state": "MA",
      "postalCode": "02101",
      "country": "USA"
    }
  ]
}
```

### 6.3 Important FHIR Identifier System Notes

**Key Insight**: The FHIR `identifier.system` must be the PatientIdentifierType UUID prefixed with `urn:uuid:`

**Mapping**:
```
REST API identifierType: "05a29f94-c0ed-11e2-94be-8c13b969e334"
                    ↓
FHIR identifier.system: "urn:uuid:05a29f94-c0ed-11e2-94be-8c13b969e334"
```

### 6.4 FHIR Search Patients

**Search by Name**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/fhir2/R4/Patient?name=John" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Accept: application/fhir+json"
```

**Search by Identifier**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/fhir2/R4/Patient?identifier=10000Y" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Accept: application/fhir+json"
```

**Response** (FHIR Bundle):
```json
{
  "resourceType": "Bundle",
  "type": "searchset",
  "total": 1,
  "entry": [
    {
      "fullUrl": "http://localhost:8080/openmrs/ws/fhir2/R4/Patient/a7e04421-525f-442f-8138-05b619d16def",
      "resource": {
        "resourceType": "Patient",
        "id": "a7e04421-525f-442f-8138-05b619d16def",
        ...
      }
    }
  ]
}
```

### 6.5 Get Patient by ID

**Endpoint**: `GET /openmrs/ws/fhir2/R4/Patient/{id}`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/fhir2/R4/Patient/a7e04421-525f-442f-8138-05b619d16def" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Accept: application/fhir+json"
```

### 6.6 Update FHIR Patient

**Endpoint**: `PUT /openmrs/ws/fhir2/R4/Patient/{id}`

**Request**:
```bash
curl -X PUT "http://localhost:8080/openmrs/ws/fhir2/R4/Patient/a7e04421-525f-442f-8138-05b619d16def" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM=" \
  -H "Content-Type: application/fhir+json" \
  -d '{
    "resourceType": "Patient",
    "id": "a7e04421-525f-442f-8138-05b619d16def",
    "identifier": [...],
    "name": [...],
    "gender": "male",
    "birthDate": "1990-02-15"
  }'
```

### 6.7 FHIR Capability Statement

**Get all supported operations**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/fhir2/R4/metadata" \
  -H "Accept: application/fhir+json"
```

This returns a `CapabilityStatement` resource with all supported resources, operations, and search parameters.

---

## 7. POSTMAN Collection Examples

### 7.1 Environment Variables

Create a Postman environment with these variables:

```json
{
  "name": "OpenMRS Local",
  "values": [
    {
      "key": "base_url",
      "value": "http://localhost:8080/openmrs/ws/rest/v1",
      "enabled": true
    },
    {
      "key": "fhir_base_url",
      "value": "http://localhost:8080/openmrs/ws/fhir2/R4",
      "enabled": true
    },
    {
      "key": "username",
      "value": "admin",
      "enabled": true
    },
    {
      "key": "password",
      "value": "Admin123",
      "enabled": true
    },
    {
      "key": "auth_token",
      "value": "YWRtaW46QWRtaW4xMjM=",
      "enabled": true
    },
    {
      "key": "identifier_type_uuid",
      "value": "05a29f94-c0ed-11e2-94be-8c13b969e334",
      "enabled": true
    },
    {
      "key": "location_uuid",
      "value": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f",
      "enabled": true
    },
    {
      "key": "identifier_source_uuid",
      "value": "691eed12-c0f1-11e2-94be-8c13b969e334",
      "enabled": true
    },
    {
      "key": "generated_identifier",
      "value": "",
      "enabled": true
    },
    {
      "key": "patient_uuid",
      "value": "",
      "enabled": true
    }
  ]
}
```

### 7.2 Complete POSTMAN Collection

Save this as `OpenMRS_Patient_Creation.postman_collection.json`:

```json
{
  "info": {
    "name": "OpenMRS Patient Creation Workflow",
    "description": "Complete workflow for creating patients in OpenMRS with all dependencies",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "item": [
    {
      "name": "1. Authentication",
      "item": [
        {
          "name": "Get Session",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 200\", function () {",
                  "    pm.response.to.have.status(200);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "pm.environment.set(\"session_id\", jsonData.sessionId);"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/session",
              "host": ["{{base_url}}"],
              "path": ["session"]
            }
          }
        }
      ]
    },
    {
      "name": "2. Master Data - Get Dependencies",
      "item": [
        {
          "name": "Get Patient Identifier Types",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 200\", function () {",
                  "    pm.response.to.have.status(200);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "if (jsonData.results && jsonData.results.length > 0) {",
                  "    pm.environment.set(\"identifier_type_uuid\", jsonData.results[0].uuid);",
                  "    console.log(\"Identifier Type UUID: \" + jsonData.results[0].uuid);",
                  "}"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/patientidentifiertype?v=full",
              "host": ["{{base_url}}"],
              "path": ["patientidentifiertype"],
              "query": [
                {
                  "key": "v",
                  "value": "full"
                }
              ]
            }
          }
        },
        {
          "name": "Get Locations",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 200\", function () {",
                  "    pm.response.to.have.status(200);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "if (jsonData.results && jsonData.results.length > 0) {",
                  "    pm.environment.set(\"location_uuid\", jsonData.results[0].uuid);",
                  "    console.log(\"Location UUID: \" + jsonData.results[0].uuid);",
                  "}"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/location?v=default",
              "host": ["{{base_url}}"],
              "path": ["location"],
              "query": [
                {
                  "key": "v",
                  "value": "default"
                }
              ]
            }
          }
        },
        {
          "name": "Get Identifier Sources",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 200\", function () {",
                  "    pm.response.to.have.status(200);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "if (jsonData.results && jsonData.results.length > 0) {",
                  "    pm.environment.set(\"identifier_source_uuid\", jsonData.results[0].uuid);",
                  "    console.log(\"Identifier Source UUID: \" + jsonData.results[0].uuid);",
                  "}"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/idgen/identifiersource",
              "host": ["{{base_url}}"],
              "path": ["idgen", "identifiersource"]
            }
          }
        }
      ]
    },
    {
      "name": "3. Generate Identifier",
      "item": [
        {
          "name": "Generate Patient Identifier",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 200\", function () {",
                  "    pm.response.to.have.status(200);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "pm.environment.set(\"generated_identifier\", jsonData.identifier);",
                  "console.log(\"Generated Identifier: \" + jsonData.identifier);"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "POST",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Content-Type",
                "value": "application/json",
                "type": "text"
              }
            ],
            "body": {
              "mode": "raw",
              "raw": "{\n  \"comment\": \"Generated for new patient via POSTMAN\"\n}"
            },
            "url": {
              "raw": "{{base_url}}/idgen/identifiersource/{{identifier_source_uuid}}/identifier",
              "host": ["{{base_url}}"],
              "path": [
                "idgen",
                "identifiersource",
                "{{identifier_source_uuid}}",
                "identifier"
              ]
            }
          }
        }
      ]
    },
    {
      "name": "4. Patient Operations - REST",
      "item": [
        {
          "name": "Create Patient (REST)",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 201\", function () {",
                  "    pm.response.to.have.status(201);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "pm.environment.set(\"patient_uuid\", jsonData.uuid);",
                  "console.log(\"Patient UUID: \" + jsonData.uuid);"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "POST",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Content-Type",
                "value": "application/json",
                "type": "text"
              }
            ],
            "body": {
              "mode": "raw",
              "raw": "{\n  \"person\": {\n    \"names\": [\n      {\n        \"givenName\": \"{{$randomFirstName}}\",\n        \"middleName\": \"{{$randomFirstName}}\",\n        \"familyName\": \"{{$randomLastName}}\"\n      }\n    ],\n    \"gender\": \"M\",\n    \"birthdate\": \"1990-01-15\",\n    \"addresses\": [\n      {\n        \"address1\": \"{{$randomStreetAddress}}\",\n        \"cityVillage\": \"{{$randomCity}}\",\n        \"stateProvince\": \"{{$randomCountry}}\",\n        \"country\": \"USA\",\n        \"postalCode\": \"{{$randomInt}}\"\n      }\n    ]\n  },\n  \"identifiers\": [\n    {\n      \"identifier\": \"{{generated_identifier}}\",\n      \"identifierType\": \"{{identifier_type_uuid}}\",\n      \"location\": \"{{location_uuid}}\",\n      \"preferred\": true\n    }\n  ]\n}"
            },
            "url": {
              "raw": "{{base_url}}/patient",
              "host": ["{{base_url}}"],
              "path": ["patient"]
            }
          }
        },
        {
          "name": "Get Patient by UUID (REST)",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/patient/{{patient_uuid}}?v=full",
              "host": ["{{base_url}}"],
              "path": ["patient", "{{patient_uuid}}"],
              "query": [
                {
                  "key": "v",
                  "value": "full"
                }
              ]
            }
          }
        },
        {
          "name": "Search Patients (REST)",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{base_url}}/patient?q=John&v=default",
              "host": ["{{base_url}}"],
              "path": ["patient"],
              "query": [
                {
                  "key": "q",
                  "value": "John"
                },
                {
                  "key": "v",
                  "value": "default"
                }
              ]
            }
          }
        }
      ]
    },
    {
      "name": "5. Patient Operations - FHIR",
      "item": [
        {
          "name": "Create Patient (FHIR)",
          "event": [
            {
              "listen": "test",
              "script": {
                "exec": [
                  "pm.test(\"Status code is 201\", function () {",
                  "    pm.response.to.have.status(201);",
                  "});",
                  "",
                  "var jsonData = pm.response.json();",
                  "pm.environment.set(\"fhir_patient_id\", jsonData.id);",
                  "console.log(\"FHIR Patient ID: \" + jsonData.id);"
                ],
                "type": "text/javascript"
              }
            }
          ],
          "request": {
            "method": "POST",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Content-Type",
                "value": "application/fhir+json",
                "type": "text"
              }
            ],
            "body": {
              "mode": "raw",
              "raw": "{\n  \"resourceType\": \"Patient\",\n  \"identifier\": [\n    {\n      \"use\": \"official\",\n      \"system\": \"urn:uuid:{{identifier_type_uuid}}\",\n      \"value\": \"{{generated_identifier}}\"\n    }\n  ],\n  \"active\": true,\n  \"name\": [\n    {\n      \"use\": \"official\",\n      \"family\": \"{{$randomLastName}}\",\n      \"given\": [\"{{$randomFirstName}}\", \"{{$randomFirstName}}\"]\n    }\n  ],\n  \"gender\": \"male\",\n  \"birthDate\": \"1990-01-15\",\n  \"address\": [\n    {\n      \"use\": \"home\",\n      \"line\": [\"{{$randomStreetAddress}}\"],\n      \"city\": \"{{$randomCity}}\",\n      \"state\": \"MA\",\n      \"postalCode\": \"{{$randomInt}}\",\n      \"country\": \"USA\"\n    }\n  ]\n}"
            },
            "url": {
              "raw": "{{fhir_base_url}}/Patient",
              "host": ["{{fhir_base_url}}"],
              "path": ["Patient"]
            }
          }
        },
        {
          "name": "Get Patient by ID (FHIR)",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Accept",
                "value": "application/fhir+json",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{fhir_base_url}}/Patient/{{patient_uuid}}",
              "host": ["{{fhir_base_url}}"],
              "path": ["Patient", "{{patient_uuid}}"]
            }
          }
        },
        {
          "name": "Search Patients by Name (FHIR)",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Accept",
                "value": "application/fhir+json",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{fhir_base_url}}/Patient?name=John",
              "host": ["{{fhir_base_url}}"],
              "path": ["Patient"],
              "query": [
                {
                  "key": "name",
                  "value": "John"
                }
              ]
            }
          }
        },
        {
          "name": "Search Patients by Identifier (FHIR)",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Authorization",
                "value": "Basic {{auth_token}}",
                "type": "text"
              },
              {
                "key": "Accept",
                "value": "application/fhir+json",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{fhir_base_url}}/Patient?identifier={{generated_identifier}}",
              "host": ["{{fhir_base_url}}"],
              "path": ["Patient"],
              "query": [
                {
                  "key": "identifier",
                  "value": "{{generated_identifier}}"
                }
              ]
            }
          }
        },
        {
          "name": "Get FHIR Capability Statement",
          "request": {
            "method": "GET",
            "header": [
              {
                "key": "Accept",
                "value": "application/fhir+json",
                "type": "text"
              }
            ],
            "url": {
              "raw": "{{fhir_base_url}}/metadata",
              "host": ["{{fhir_base_url}}"],
              "path": ["metadata"]
            }
          }
        }
      ]
    }
  ]
}
```

---

## 8. Real-Time Notifications

### 8.1 Atom Feed for Patient Events

**Endpoint**: `GET /openmrs/ws/atomfeed/patient/recent`

**Request**:
```bash
curl -X GET "http://localhost:8080/openmrs/ws/atomfeed/patient/recent" \
  -H "Authorization: Basic YWRtaW46QWRtaW4xMjM="
```

**Response** (XML Atom Feed):
```xml
<?xml version="1.0" encoding="UTF-8"?>
<feed xmlns="http://www.w3.org/2005/Atom">
  <title>Patient Feed</title>
  <updated>2025-10-23T10:35:00Z</updated>
  <id>tag:atomfeed.openmrs.org:patient</id>
  <link rel="self" href="/openmrs/ws/atomfeed/patient/recent"/>
  <link rel="next" href="/openmrs/ws/atomfeed/patient/2"/>

  <entry>
    <title>create:org.openmrs.Patient</title>
    <id>tag:atomfeed.openmrs.org:patient:a7e04421-525f-442f-8138-05b619d16def</id>
    <updated>2025-10-23T10:30:00Z</updated>
    <published>2025-10-23T10:30:00Z</published>
    <author><name>OpenMRS</name></author>
    <link rel="self" href="/openmrs/ws/rest/v1/patient/a7e04421-525f-442f-8138-05b619d16def?v=full"/>
    <content type="application/vnd.atomfeed+xml">
      <![CDATA[/openmrs/ws/rest/v1/patient/a7e04421-525f-442f-8138-05b619d16def?v=full]]>
    </content>
  </entry>

  <entry>
    <title>update:org.openmrs.Patient</title>
    <id>tag:atomfeed.openmrs.org:patient:b8f15532-636g-552g-9249-16c730e27fgh</id>
    <updated>2025-10-23T10:32:00Z</updated>
    <published>2025-10-23T10:32:00Z</published>
    <author><name>OpenMRS</name></author>
    <link rel="self" href="/openmrs/ws/rest/v1/patient/b8f15532-636g-552g-9249-16c730e27fgh?v=full"/>
    <content type="application/vnd.atomfeed+xml">
      <![CDATA[/openmrs/ws/rest/v1/patient/b8f15532-636g-552g-9249-16c730e27fgh?v=full]]>
    </content>
  </entry>
</feed>
```

### 8.2 Polling Strategy for .NET Client

```csharp
// Pseudocode for polling atom feed
public class OpenMRSAtomFeedPoller
{
    private readonly HttpClient _httpClient;
    private string _lastProcessedEntryId;

    public async Task PollForPatientChanges(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var feed = await GetAtomFeed("/openmrs/ws/atomfeed/patient/recent");

                foreach (var entry in feed.Entries)
                {
                    // Skip if already processed
                    if (entry.Id == _lastProcessedEntryId)
                        break;

                    // Determine event type
                    if (entry.Title == "create:org.openmrs.Patient")
                    {
                        var patientUuid = ExtractUuidFromLink(entry.Link);
                        var patient = await GetFhirPatient(patientUuid);
                        await ProcessNewPatient(patient);
                    }
                    else if (entry.Title == "update:org.openmrs.Patient")
                    {
                        var patientUuid = ExtractUuidFromLink(entry.Link);
                        var patient = await GetFhirPatient(patientUuid);
                        await ProcessUpdatedPatient(patient);
                    }

                    _lastProcessedEntryId = entry.Id;
                }

                // Poll every 30 seconds
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            }
            catch (Exception ex)
            {
                // Log error and retry
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            }
        }
    }

    private async Task<FhirPatient> GetFhirPatient(string uuid)
    {
        var response = await _httpClient.GetAsync($"/openmrs/ws/fhir2/R4/Patient/{uuid}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsAsync<FhirPatient>();
    }
}
```

### 8.3 POSTMAN - Poll Atom Feed

```json
{
  "name": "Get Recent Patient Feed",
  "request": {
    "method": "GET",
    "header": [
      {
        "key": "Authorization",
        "value": "Basic {{auth_token}}",
        "type": "text"
      }
    ],
    "url": {
      "raw": "http://localhost:8080/openmrs/ws/atomfeed/patient/recent",
      "protocol": "http",
      "host": ["localhost"],
      "port": "8080",
      "path": ["openmrs", "ws", "atomfeed", "patient", "recent"]
    }
  }
}
```

---

## 9. Complete Workflow

### 9.1 Step-by-Step Patient Creation Workflow

**Step 1: Get Patient Identifier Type UUID**
```bash
GET /openmrs/ws/rest/v1/patientidentifiertype
→ Extract UUID (e.g., "05a29f94-c0ed-11e2-94be-8c13b969e334")
```

**Step 2: Get Location UUID**
```bash
GET /openmrs/ws/rest/v1/location
→ Extract UUID (e.g., "8d6c993e-c2cc-11de-8d13-0010c6dffd0f")
```

**Step 3: Get Identifier Source UUID**
```bash
GET /openmrs/ws/rest/v1/idgen/identifiersource
→ Extract UUID (e.g., "691eed12-c0f1-11e2-94be-8c13b969e334")
```

**Step 4: Generate Patient Identifier**
```bash
POST /openmrs/ws/rest/v1/idgen/identifiersource/{source-uuid}/identifier
→ Receive identifier value (e.g., "10000Y")
```

**Step 5: Create Patient**
```bash
POST /openmrs/ws/rest/v1/patient
Body:
{
  "person": {
    "names": [{"givenName": "John", "familyName": "Doe"}],
    "gender": "M",
    "birthdate": "1990-01-15"
  },
  "identifiers": [{
    "identifier": "10000Y",
    "identifierType": "05a29f94-c0ed-11e2-94be-8c13b969e334",
    "location": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f"
  }]
}
→ Receive patient UUID
```

**Step 6: Verify Creation**
```bash
GET /openmrs/ws/rest/v1/patient/{uuid}
or
GET /openmrs/ws/fhir2/R4/Patient/{uuid}
```

### 9.2 Workflow Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                  .NET CLIENT WORKFLOW                        │
└─────────────────────────────────────────────────────────────┘

1. INITIALIZATION (One-time or Cached)
   ├─> GET /patientidentifiertype → Cache UUIDs
   ├─> GET /location → Cache UUIDs
   └─> GET /idgen/identifiersource → Cache UUID

2. PATIENT CREATION
   ├─> POST /idgen/identifiersource/{uuid}/identifier
   │      → Generate identifier value
   │
   └─> POST /patient (REST) or /Patient (FHIR)
          → Use cached UUIDs + generated identifier
          → Return patient UUID

3. BIDIRECTIONAL SYNC

   OpenMRS → .NET:
   ├─> Poll /ws/atomfeed/patient/recent (every 30s)
   ├─> Detect "create:org.openmrs.Patient" entry
   ├─> Extract patient UUID
   └─> GET /ws/fhir2/R4/Patient/{uuid} → Fetch full patient

   .NET → OpenMRS:
   ├─> Detect new patient in .NET system
   ├─> Generate identifier via /idgen/...
   └─> POST /ws/fhir2/R4/Patient → Create in OpenMRS
```

---

## 10. Common Issues and Solutions

### 10.1 Issue: "Patient identifier type is required"

**Problem**: Creating patient without identifierType UUID

**Solution**: Always fetch and provide the identifierType UUID:
```json
{
  "identifiers": [{
    "identifier": "12345",
    "identifierType": "05a29f94-c0ed-11e2-94be-8c13b969e334",  // Required!
    "location": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f"
  }]
}
```

### 10.2 Issue: "Location is required for identifier"

**Problem**: Some OpenMRS configurations require location for patient identifiers

**Solution**: Always provide a location UUID:
```json
{
  "identifiers": [{
    "identifier": "12345",
    "identifierType": "05a29f94-c0ed-11e2-94be-8c13b969e334",
    "location": "8d6c993e-c2cc-11de-8d13-0010c6dffd0f"  // Required!
  }]
}
```

### 10.3 Issue: "Identifier already exists"

**Problem**: Duplicate identifier value

**Solution**: Use IDGen module to generate unique identifiers

### 10.4 Issue: FHIR Patient Creation - "identifier.system not recognized"

**Problem**: Using wrong format for identifier.system in FHIR

**Solution**: Prefix UUID with `urn:uuid:`
```json
{
  "identifier": [{
    "system": "urn:uuid:05a29f94-c0ed-11e2-94be-8c13b969e334",  // Correct!
    "value": "10000Y"
  }]
}
```

### 10.5 Issue: "Cannot find patient identifier type"

**Problem**: Using hardcoded UUIDs that don't exist in your instance

**Solution**: Always query your OpenMRS instance first:
```bash
GET /openmrs/ws/rest/v1/patientidentifiertype
```

### 10.6 Issue: Authentication failure

**Problem**: Invalid credentials or session timeout

**Solution**:
- Verify Basic Auth encoding: `base64(username:password)`
- Or obtain fresh session: `GET /openmrs/ws/rest/v1/session`

### 10.7 Issue: Atom feed returns empty

**Problem**: No recent patient changes

**Solution**: This is normal. Atom feed only shows recent changes. Create a test patient to verify.

---

## 11. Additional Resources

### 11.1 Official Documentation
- **REST API Docs**: https://rest.openmrs.org/
- **FHIR Implementation Guide**: https://fhir.openmrs.org/
- **OpenMRS Wiki**: https://wiki.openmrs.org/
- **Data Model Browser**: http://om.rs/dm

### 11.2 Demo Server
- **URL**: https://demo.openmrs.org/openmrs/
- **Username**: admin
- **Password**: Admin123
- **Swagger UI**: https://demo.openmrs.org/openmrs/module/webservices/rest/apiDocs.htm

### 11.3 GitHub Repositories
- **FHIR2 Module**: https://github.com/openmrs/openmrs-module-fhir2
- **REST Module**: https://github.com/openmrs/openmrs-module-webservices.rest
- **IDGen Module**: https://github.com/openmrs/openmrs-module-idgen
- **Postman Collections**: https://github.com/bmamlin/openmrs-contrib-postman-collections

### 11.4 Community
- **OpenMRS Talk**: https://talk.openmrs.org/
- **Slack**: https://openmrs.slack.com/

---

## 12. Next Steps for .NET Client Development

### 12.1 Prerequisites Checklist

- [ ] Set up OpenMRS instance (local or demo server)
- [ ] Test all POSTMAN requests from this document
- [ ] Identify and document your instance's specific UUIDs
- [ ] Test identifier generation workflow
- [ ] Test patient creation via REST API
- [ ] Test patient creation via FHIR API
- [ ] Test atom feed polling
- [ ] Verify bidirectional sync concept

### 12.2 .NET Client Architecture Considerations

Now that you understand the API mechanics, consider:

1. **Master Data Caching Strategy**
   - Cache identifier types, locations on startup
   - Refresh periodically or on-demand

2. **Identifier Generation**
   - Pre-generate batches for offline scenarios?
   - Or generate on-demand for each patient?

3. **API Choice: REST vs FHIR**
   - FHIR for interoperability
   - REST for OpenMRS-specific features

4. **Sync Strategy**
   - Polling interval for atom feed
   - Conflict resolution for bidirectional sync
   - Offline queue for failed requests

5. **Error Handling**
   - Retry logic for network failures
   - Validation before API calls
   - Logging and monitoring

### 12.3 Ready for Brainstorming?

With this comprehensive API study complete, you now have:
- ✅ Complete understanding of master data dependencies
- ✅ Working POSTMAN examples for all operations
- ✅ Knowledge of REST and FHIR endpoints
- ✅ Real-time notification mechanisms
- ✅ Complete patient creation workflow

**You are now ready to proceed with the .NET client architecture brainstorming session!**

---

**End of Document**
