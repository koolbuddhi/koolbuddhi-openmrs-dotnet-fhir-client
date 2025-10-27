# OpenMRS Integration Architecture

**Document Version:** 1.0
**Date:** 2025-01-25
**Architecture Pattern:** Hybrid FHIR-First with REST Fallback
**Target OpenMRS Version:** Platform 2.4+ with FHIR2 Module

---

## Table of Contents

1. [System Context](#system-context)
2. [Logical Architecture](#logical-architecture)
3. [Integration Patterns](#integration-patterns)
4. [Component Architecture](#component-architecture)
5. [Deployment Architecture](#deployment-architecture)
6. [Data Flow Diagrams](#data-flow-diagrams)
7. [Sequence Diagrams](#sequence-diagrams)
8. [Security Architecture](#security-architecture)
9. [API Routing Decision Tree](#api-routing-decision-tree)
10. [Integration Layers](#integration-layers)

---

## System Context

### High-Level System Context Diagram

```
┌─────────────────────────────────────────────────────────────────────────┐
│                        External Systems & Users                         │
└──────────────┬──────────────────────────────────────┬───────────────────┘
               │                                      │
               │                                      │
    ┌──────────▼──────────┐              ┌──────────▼──────────┐
    │  Clinical Users     │              │  External Systems   │
    │  - Clinicians       │              │  - Lab Systems      │
    │  - Nurses           │              │  - Pharmacy         │
    │  - Community Health │              │  - Mobile Apps      │
    │  - Patients         │              │  - Analytics        │
    └──────────┬──────────┘              └──────────┬──────────┘
               │                                      │
               │        ┌─────────────────────────────┘
               │        │
               │        │
        ┌──────▼────────▼─────────────────────────────────────┐
        │                                                      │
        │         Your Integration Application                │
        │     (FHIR-First with REST Fallback)                 │
        │                                                      │
        │  ┌──────────────────────────────────────────────┐  │
        │  │  Integration Service Layer                   │  │
        │  │  - API Router (FHIR vs REST decisions)       │  │
        │  │  - Authentication Manager                    │  │
        │  │  - Data Transformation Layer                 │  │
        │  └──────┬──────────────────────┬────────────────┘  │
        │         │                      │                    │
        │  ┌──────▼────────┐      ┌─────▼──────────────┐    │
        │  │ FHIR Client   │      │ REST Client        │    │
        │  │ (70-80%)      │      │ (20-30%)           │    │
        │  └──────┬────────┘      └─────┬──────────────┘    │
        │         │                      │                    │
        └─────────┼──────────────────────┼────────────────────┘
                  │                      │
                  │                      │
        ┌─────────▼──────────────────────▼─────────────────┐
        │                                                   │
        │            OpenMRS Platform                       │
        │                                                   │
        │  ┌────────────────────┐   ┌──────────────────┐  │
        │  │  FHIR2 Module      │   │  REST API        │  │
        │  │  /ws/fhir2/R4/*    │   │  /ws/rest/v1/*   │  │
        │  │  - OAuth2 Module   │   │  - Basic/OAuth   │  │
        │  └─────────┬──────────┘   └────────┬─────────┘  │
        │            │                       │             │
        │            └───────────┬───────────┘             │
        │                        │                         │
        │            ┌───────────▼──────────┐              │
        │            │   OpenMRS Core       │              │
        │            │   - Data Model       │              │
        │            │   - Business Logic   │              │
        │            │   - Security Layer   │              │
        │            └───────────┬──────────┘              │
        │                        │                         │
        └────────────────────────┼─────────────────────────┘
                                 │
                      ┌──────────▼──────────┐
                      │   Database          │
                      │   (MySQL/PostgreSQL)│
                      └─────────────────────┘
```

### Key Components

| Component | Responsibility | Technology |
|-----------|----------------|------------|
| **Integration Application** | Orchestrates FHIR/REST API calls, handles business logic | Your tech stack (Node.js, .NET, Python, etc.) |
| **FHIR2 Module** | Provides FHIR R4 interface, translates FHIR ↔ OpenMRS | HAPI FHIR, Spring Framework |
| **REST API** | Provides OpenMRS-specific operations | Spring MVC, Jackson |
| **OAuth2 Module** | Secures FHIR endpoints | Spring Security OAuth2 |
| **OpenMRS Core** | Business logic, data model, security | Hibernate, Spring, MySQL |

---

## Logical Architecture

### Layered Architecture View

```
┌──────────────────────────────────────────────────────────────────────────┐
│                       Presentation Layer                                 │
│  ┌────────────────┐  ┌────────────────┐  ┌────────────────┐            │
│  │  Web UI        │  │  Mobile App    │  │  External API  │            │
│  │  (Angular/React│  │  (Flutter/     │  │  Consumers     │            │
│  │   /Vue)        │  │   Native)      │  │                │            │
│  └────────┬───────┘  └────────┬───────┘  └────────┬───────┘            │
└───────────┼──────────────────┼─────────────────────┼────────────────────┘
            │                  │                     │
            └──────────────────┼─────────────────────┘
                               │
┌──────────────────────────────▼───────────────────────────────────────────┐
│                     Integration/Service Layer                            │
│                                                                           │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │  API Gateway / Router                                           │   │
│  │  - Routes to FHIR or REST based on operation type              │   │
│  │  - Handles authentication token management                      │   │
│  │  - Request/response transformation                              │   │
│  └─────────────────────────────────────────────────────────────────┘   │
│                                                                           │
│  ┌──────────────────────────┐        ┌──────────────────────────┐      │
│  │  Clinical Data Service   │        │  Admin Service           │      │
│  │  - Patient Management    │        │  - Concept Management    │      │
│  │  - Encounter Management  │        │  - Module Management     │      │
│  │  - Observation Service   │        │  - System Configuration  │      │
│  │  - Order Management      │        │  - User/Role Management  │      │
│  │  (Uses FHIR Client)      │        │  (Uses REST Client)      │      │
│  └──────────┬───────────────┘        └──────────┬───────────────┘      │
│             │                                   │                        │
│  ┌──────────▼───────────────┐        ┌─────────▼────────────────┐      │
│  │  FHIR Client Adapter     │        │  REST Client Adapter     │      │
│  │  - HAPI FHIR Client      │        │  - HTTP Client           │      │
│  │  - OAuth2 Token Handler  │        │  - Basic Auth Handler    │      │
│  │  - FHIR Resource Mapping │        │  - JSON Mapping          │      │
│  └──────────┬───────────────┘        └─────────┬────────────────┘      │
└─────────────┼──────────────────────────────────┼────────────────────────┘
              │                                  │
              │         HTTP/HTTPS               │
              │                                  │
┌─────────────▼──────────────────────────────────▼────────────────────────┐
│                     OpenMRS Platform Layer                               │
│                                                                           │
│  ┌──────────────────────────┐        ┌──────────────────────────┐      │
│  │  FHIR2 Module            │        │  REST API Module         │      │
│  │  /ws/fhir2/R4/*          │        │  /ws/rest/v1/*           │      │
│  │                          │        │                          │      │
│  │  ┌────────────────────┐  │        │  ┌────────────────────┐ │      │
│  │  │ Resource Providers │  │        │  │ REST Controllers   │ │      │
│  │  │ - PatientProvider  │  │        │  │ - ConceptResource  │ │      │
│  │  │ - ObsProvider      │  │        │  │ - ModuleResource   │ │      │
│  │  │ - EncounterProvider│  │        │  │ - SystemResource   │ │      │
│  │  └─────────┬──────────┘  │        │  └─────────┬──────────┘ │      │
│  │            │              │        │            │            │      │
│  │  ┌─────────▼──────────┐  │        │            │            │      │
│  │  │ Translation Layer  │  │        │            │            │      │
│  │  │ FHIR ↔ OpenMRS     │  │        │            │            │      │
│  │  └─────────┬──────────┘  │        │            │            │      │
│  │            │              │        │            │            │      │
│  └────────────┼──────────────┘        └────────────┼────────────┘      │
│               │                                    │                    │
│               └────────────────┬───────────────────┘                    │
│                                │                                        │
│               ┌────────────────▼─────────────────┐                     │
│               │  OpenMRS Service Layer           │                     │
│               │  - PatientService                │                     │
│               │  - EncounterService              │                     │
│               │  - ObsService                    │                     │
│               │  - ConceptService                │                     │
│               │  - Security & Authorization      │                     │
│               └────────────────┬─────────────────┘                     │
│                                │                                        │
│               ┌────────────────▼─────────────────┐                     │
│               │  Data Access Layer (Hibernate)   │                     │
│               │  - DAO Implementations           │                     │
│               │  - Query Generation              │                     │
│               └────────────────┬─────────────────┘                     │
└────────────────────────────────┼──────────────────────────────────────┘
                                 │
                     ┌───────────▼──────────┐
                     │  Database Layer      │
                     │  MySQL / PostgreSQL  │
                     │  - patient           │
                     │  - encounter         │
                     │  - obs               │
                     │  - concept           │
                     │  - orders            │
                     └──────────────────────┘
```

---

## Integration Patterns

### Pattern 1: FHIR-Only Operations (Clinical Data)

```
┌──────────────────┐
│  Your Application│
│                  │
│  Request:        │
│  Get Patient by  │
│  Identifier      │
└────────┬─────────┘
         │
         │ GET /ws/fhir2/R4/Patient?identifier=12345
         │ Authorization: Bearer {oauth2_token}
         │ Accept: application/fhir+json
         │
         ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                           │
│                                                 │
│  1. OAuth2 Filter validates token               │
│  2. PatientResourceProvider receives request    │
│  3. PatientService executes search              │
│  4. PatientTranslator: OpenMRS → FHIR          │
│  5. Return FHIR Bundle                          │
└────────┬────────────────────────────────────────┘
         │
         │ Response: FHIR Bundle with Patient resource(s)
         │ Content-Type: application/fhir+json
         │
         ▼
┌──────────────────┐
│  Your Application│
│                  │
│  Parse FHIR      │
│  Bundle          │
└──────────────────┘
```

**Use For:**
- Patient CRUD operations
- Clinical encounters
- Observations (vitals, labs, diagnostics)
- Medication orders and dispensing
- Allergies, conditions, immunizations
- All 17 supported FHIR resources

---

### Pattern 2: Hybrid Operations (Clinical + Admin)

```
┌─────────────────────────────────────────────────────────────────┐
│  Your Application: Create Custom Lab Test                      │
│                                                                 │
│  Scenario: Need to create new concept for lab test, then       │
│            use it in FHIR Observation                           │
└────────┬────────────────────────────────────────────────────────┘
         │
         │ STEP 1: Create Concept (NOT available via FHIR)
         │
         │ POST /ws/rest/v1/concept
         │ Authorization: Basic {base64_credentials}
         │ Content-Type: application/json
         │
         ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS REST API                               │
│                                                 │
│  1. BasicAuthenticationFilter validates         │
│  2. ConceptController receives request          │
│  3. ConceptService creates concept              │
│  4. Return concept JSON                         │
└────────┬────────────────────────────────────────┘
         │
         │ Response: Concept { uuid: "new-concept-uuid", ... }
         │
         ▼
┌──────────────────┐
│  Your Application│
│  Store concept   │
│  UUID            │
└────────┬─────────┘
         │
         │ STEP 2: Use concept in FHIR Observation
         │
         │ POST /ws/fhir2/R4/Observation
         │ Authorization: Bearer {oauth2_token}
         │ Content-Type: application/fhir+json
         │ Body: {
         │   "code": {
         │     "coding": [{
         │       "system": "http://openmrs.org/concepts",
         │       "code": "new-concept-uuid"
         │     }]
         │   }
         │ }
         │
         ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                           │
│                                                 │
│  1. Create observation with concept reference   │
│  2. Return created FHIR Observation             │
└────────┬────────────────────────────────────────┘
         │
         ▼
┌──────────────────┐
│  Your Application│
│  Success!        │
└──────────────────┘
```

**Use For:**
- Custom concept creation + clinical data
- System configuration + data operations
- User management + clinical workflows
- Any scenario combining admin + clinical operations

---

### Pattern 3: Performance-Optimized FHIR Operations

```
┌──────────────────────────────────────────────────────────────┐
│  Your Application: Display Last 5 Vital Signs               │
│                                                              │
│  Goal: Minimize API calls and bandwidth                     │
└────────┬─────────────────────────────────────────────────────┘
         │
         │ Use FHIR $lastn operation (server-side filtering)
         │
         │ GET /ws/fhir2/R4/Observation/$lastn?
         │     patient=patient-uuid&
         │     category=vital-signs&
         │     max=5
         │ Authorization: Bearer {oauth2_token}
         │
         ▼
┌─────────────────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                                       │
│                                                             │
│  1. ObservationProvider handles $lastn operation            │
│  2. Server-side query:                                      │
│     - Filter by patient                                     │
│     - Filter by category (vital-signs)                      │
│     - Sort by effectiveDateTime DESC                        │
│     - LIMIT 5                                               │
│  3. Translate results to FHIR Bundle                        │
└────────┬────────────────────────────────────────────────────┘
         │
         │ Response: FHIR Bundle with 5 Observation resources
         │ (Pre-filtered, no client-side processing needed)
         │
         ▼
┌──────────────────┐
│  Your Application│
│  Display vitals  │
│  directly        │
└──────────────────┘

Performance Comparison:
┌─────────────────────────────────────────────────────────────┐
│  Without $lastn (inefficient):                              │
│  1. GET all observations → 100+ resources, 500KB            │
│  2. Filter by category client-side                          │
│  3. Sort client-side                                        │
│  4. Take first 5                                            │
│  Result: 3-5 seconds, 500KB transfer                        │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  With $lastn (optimized):                                   │
│  1. GET with $lastn operation → 5 resources, 15KB           │
│  Result: 0.5 seconds, 15KB transfer                         │
│  Performance gain: 10x faster, 97% less bandwidth           │
└─────────────────────────────────────────────────────────────┘
```

**Use For:**
- Lab results (last N tests)
- Vital signs (recent measurements)
- Any "most recent" queries
- Low-bandwidth environments

---

## Component Architecture

### Integration Application Components

```
┌────────────────────────────────────────────────────────────────────┐
│                   Your Integration Application                     │
│                                                                    │
│  ┌──────────────────────────────────────────────────────────────┐ │
│  │  API Gateway / Router Component                             │ │
│  │  ┌──────────────────────────────────────────────────────┐   │ │
│  │  │  Decision Engine                                     │   │ │
│  │  │  - IF (clinical data operation)                      │   │ │
│  │  │      THEN use FHIR Client                            │   │ │
│  │  │  - ELSE IF (admin/config operation)                  │   │ │
│  │  │      THEN use REST Client                            │   │ │
│  │  └──────────────────────────────────────────────────────┘   │ │
│  └───────────┬──────────────────────────┬───────────────────────┘ │
│              │                          │                          │
│  ┌───────────▼────────────┐  ┌─────────▼──────────────┐          │
│  │  FHIR Client Module    │  │  REST Client Module    │          │
│  │                        │  │                        │          │
│  │  ┌──────────────────┐  │  │  ┌──────────────────┐ │          │
│  │  │ Auth Manager     │  │  │  │ Auth Manager     │ │          │
│  │  │ - OAuth2 tokens  │  │  │  │ - Basic Auth     │ │          │
│  │  │ - Token refresh  │  │  │  │ - Session mgmt   │ │          │
│  │  └──────────────────┘  │  │  └──────────────────┘ │          │
│  │                        │  │                        │          │
│  │  ┌──────────────────┐  │  │  ┌──────────────────┐ │          │
│  │  │ FHIR Resource    │  │  │  │ JSON Mapper      │ │          │
│  │  │ Parser/Builder   │  │  │  │                  │ │          │
│  │  │ - HAPI FHIR      │  │  │  │                  │ │          │
│  │  └──────────────────┘  │  │  └──────────────────┘ │          │
│  │                        │  │                        │          │
│  │  ┌──────────────────┐  │  │  ┌──────────────────┐ │          │
│  │  │ HTTP Client      │  │  │  │ HTTP Client      │ │          │
│  │  │ - Connection pool│  │  │  │ - Connection pool│ │          │
│  │  │ - Retry logic    │  │  │  │ - Retry logic    │ │          │
│  │  │ - Timeout config │  │  │  │ - Timeout config │ │          │
│  │  └──────────────────┘  │  │  └──────────────────┘ │          │
│  └────────────────────────┘  └─────────────────────────┘          │
│                                                                    │
│  ┌──────────────────────────────────────────────────────────────┐ │
│  │  Service Layer                                               │ │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │ │
│  │  │ Patient Svc  │  │ Encounter Svc│  │ Obs Service  │      │ │
│  │  └──────────────┘  └──────────────┘  └──────────────┘      │ │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │ │
│  │  │ Order Service│  │ Concept Svc  │  │ Admin Service│      │ │
│  │  └──────────────┘  └──────────────┘  └──────────────┘      │ │
│  └──────────────────────────────────────────────────────────────┘ │
│                                                                    │
│  ┌──────────────────────────────────────────────────────────────┐ │
│  │  Cross-Cutting Concerns                                      │ │
│  │  - Logging (structured logging to file/console)              │ │
│  │  - Error Handling (retry logic, circuit breaker)             │ │
│  │  - Caching (patient, practitioner, location cache)           │ │
│  │  - Configuration (environment-based config)                  │ │
│  │  - Monitoring (metrics, health checks)                       │ │
│  └──────────────────────────────────────────────────────────────┘ │
└────────────────────────────────────────────────────────────────────┘
```

---

## Deployment Architecture

### Deployment View - Production Environment

```
┌────────────────────────────────────────────────────────────────────────┐
│                            Internet / WAN                              │
└────────────────────────────┬───────────────────────────────────────────┘
                             │
                ┌────────────▼─────────────┐
                │   Load Balancer / CDN    │
                │   - SSL Termination      │
                │   - Rate Limiting        │
                └────────────┬─────────────┘
                             │
        ┌────────────────────┼────────────────────┐
        │                    │                    │
┌───────▼────────┐  ┌────────▼────────┐  ┌───────▼────────┐
│  Web Server 1  │  │  Web Server 2   │  │  Web Server N  │
│                │  │                 │  │                │
│  ┌──────────┐  │  │  ┌──────────┐   │  │  ┌──────────┐  │
│  │ Nginx/   │  │  │  │ Nginx/   │   │  │  │ Nginx/   │  │
│  │ Apache   │  │  │  │ Apache   │   │  │  │ Apache   │  │
│  └────┬─────┘  │  │  └────┬─────┘   │  │  └────┬─────┘  │
│       │        │  │       │         │  │       │        │
│  ┌────▼─────────────────┐ │  ┌──────▼──────┐  │  ┌──────▼──────┐
│  │ Your Integration App│ │  │ Your Integ. │  │  │ Your Integ. │
│  │ (Node/Java/.NET/etc)│ │  │ App         │  │  │ App         │
│  └──────────┬──────────┘ │  └──────┬──────┘  │  └──────┬──────┘
└─────────────┼────────────┘  └───────┼─────────┘  └───────┼──────┘
              │                       │                    │
              └───────────────────────┼────────────────────┘
                                      │
                         ┌────────────▼─────────────┐
                         │   API Gateway            │
                         │   (Optional)             │
                         │   - Request routing      │
                         │   - API aggregation      │
                         └────────────┬─────────────┘
                                      │
                    ┌─────────────────┼─────────────────┐
                    │                 │                 │
         ┌──────────▼─────────┐  ┌───▼──────────────┐  │
         │  OpenMRS Instance 1│  │ OpenMRS Instance │  │
         │                    │  │  2 (HA Setup)    │  │
         │  ┌──────────────┐  │  │  ┌──────────────┐│  │
         │  │ FHIR2 Module │  │  │  │ FHIR2 Module ││  │
         │  │ OAuth2 Module│  │  │  │ OAuth2 Module││  │
         │  │ REST API     │  │  │  │ REST API     ││  │
         │  └──────┬───────┘  │  │  └──────┬───────┘│  │
         │         │          │  │         │        │  │
         │  ┌──────▼───────┐  │  │  ┌──────▼───────┐│  │
         │  │ OpenMRS Core │  │  │  │ OpenMRS Core ││  │
         │  └──────┬───────┘  │  │  └──────┬───────┘│  │
         └─────────┼──────────┘  └─────────┼────────┘  │
                   │                       │           │
                   └───────────────┬───────┘           │
                                   │                   │
                        ┌──────────▼──────────┐        │
                        │  Database Cluster   │        │
                        │  - MySQL Primary    │        │
                        │  - MySQL Replicas   │        │
                        │  - Connection Pool  │        │
                        └──────────┬──────────┘        │
                                   │                   │
                        ┌──────────▼──────────┐        │
                        │  Backup & Recovery  │        │
                        │  - Daily backups    │        │
                        │  - Point-in-time    │        │
                        │    recovery         │        │
                        └─────────────────────┘        │
                                                        │
┌───────────────────────────────────────────────────────┼────────┐
│  Supporting Infrastructure                            │        │
│                                                        │        │
│  ┌──────────────────┐  ┌──────────────────┐  ┌───────▼──────┐ │
│  │ Log Aggregation  │  │ Monitoring       │  │ Cache Layer  │ │
│  │ - ELK/Splunk     │  │ - Prometheus     │  │ - Redis      │ │
│  │ - CloudWatch     │  │ - Grafana        │  │ - Memcached  │ │
│  └──────────────────┘  └──────────────────┘  └──────────────┘ │
└────────────────────────────────────────────────────────────────┘
```

### Deployment Options

#### Option 1: Cloud Deployment (AWS Example)

```
┌─────────────────────────────────────────────────────┐
│  AWS Region (e.g., us-east-1)                       │
│                                                     │
│  ┌───────────────────────────────────────────────┐ │
│  │  VPC (10.0.0.0/16)                            │ │
│  │                                               │ │
│  │  ┌─────────────────────────────────────────┐ │ │
│  │  │  Public Subnet (10.0.1.0/24)            │ │ │
│  │  │  - Application Load Balancer            │ │ │
│  │  │  - NAT Gateway                          │ │ │
│  │  └─────────────────────────────────────────┘ │ │
│  │                                               │ │
│  │  ┌─────────────────────────────────────────┐ │ │
│  │  │  Private Subnet 1 (10.0.2.0/24)         │ │ │
│  │  │  - ECS/EKS: Integration App containers  │ │ │
│  │  │  - Auto Scaling Group                   │ │ │
│  │  └─────────────────────────────────────────┘ │ │
│  │                                               │ │
│  │  ┌─────────────────────────────────────────┐ │ │
│  │  │  Private Subnet 2 (10.0.3.0/24)         │ │ │
│  │  │  - EC2: OpenMRS instances               │ │ │
│  │  │  - Auto Scaling Group                   │ │ │
│  │  └─────────────────────────────────────────┘ │ │
│  │                                               │ │
│  │  ┌─────────────────────────────────────────┐ │ │
│  │  │  Private Subnet 3 (10.0.4.0/24)         │ │ │
│  │  │  - RDS MySQL (Multi-AZ)                 │ │ │
│  │  │  - ElastiCache Redis                    │ │ │
│  │  └─────────────────────────────────────────┘ │ │
│  └───────────────────────────────────────────────┘ │
│                                                     │
│  Supporting Services:                               │
│  - Route 53 (DNS)                                   │
│  - CloudWatch (Monitoring & Logs)                   │
│  - S3 (Backups, static assets)                      │
│  - IAM (Access control)                             │
│  - Secrets Manager (credentials)                    │
└─────────────────────────────────────────────────────┘
```

#### Option 2: On-Premise Deployment

```
┌──────────────────────────────────────────────────────┐
│  Data Center / On-Premise Infrastructure             │
│                                                      │
│  ┌────────────────────────────────────────────────┐ │
│  │  DMZ Zone                                      │ │
│  │  - Firewall                                    │ │
│  │  - Reverse Proxy (Nginx/Apache)                │ │
│  │  - SSL/TLS termination                         │ │
│  └────────────────────────────────────────────────┘ │
│                       │                             │
│  ┌────────────────────▼──────────────────────────┐ │
│  │  Application Zone                             │ │
│  │  - Integration App servers (VM/Container)     │ │
│  │  - OpenMRS servers (VM/Container)             │ │
│  │  - Load balancer (HAProxy/Nginx)              │ │
│  └────────────────────────────────────────────────┘ │
│                       │                             │
│  ┌────────────────────▼──────────────────────────┐ │
│  │  Database Zone                                │ │
│  │  - MySQL Primary                              │ │
│  │  - MySQL Standby (replication)                │ │
│  │  - Redis cache                                │ │
│  └────────────────────────────────────────────────┘ │
│                       │                             │
│  ┌────────────────────▼──────────────────────────┐ │
│  │  Management Zone                              │ │
│  │  - Monitoring (Nagios/Zabbix)                 │ │
│  │  - Log server (Syslog)                        │ │
│  │  - Backup server (Bacula/Amanda)              │ │
│  └────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────┘
```

---

## Data Flow Diagrams

### Data Flow 1: Create Patient Encounter with Observations

```
┌────────────┐
│  Clinician │
│    User    │
└─────┬──────┘
      │ 1. Submit encounter form
      │    (patient vitals during visit)
      ▼
┌─────────────────────────────────────────────────┐
│  Your Integration Application                  │
│                                                 │
│  2. Validate input data                        │
│  3. Map to FHIR resources                      │
│     - Encounter resource                       │
│     - Multiple Observation resources           │
│  4. Create transaction Bundle                  │
└─────┬───────────────────────────────────────────┘
      │
      │ 5. POST /ws/fhir2/R4/ (Transaction Bundle)
      │    Authorization: Bearer {token}
      │    Bundle type: transaction
      │    Entry 1: Encounter
      │    Entry 2-5: Observations (BP, HR, Temp, Weight)
      │
      ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                           │
│                                                 │
│  6. Validate OAuth2 token                      │
│  7. Process transaction bundle atomically      │
│     a. Create Encounter                        │
│        - Translate FHIR → OpenMRS Visit/Enc    │
│        - Validate patient exists               │
│        - Validate practitioner exists          │
│        - Save to encounter table               │
│     b. Create Observations (linked to enc)     │
│        - Translate FHIR Obs → OpenMRS Obs      │
│        - Link to encounter                     │
│        - Validate concepts exist               │
│        - Save to obs table                     │
│  8. Generate response Bundle                   │
└─────┬───────────────────────────────────────────┘
      │
      │ 9. Database Transaction
      │
      ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS Database                               │
│                                                 │
│  10. BEGIN TRANSACTION                          │
│  11. INSERT INTO visit (...)                    │
│  12. INSERT INTO encounter (...)                │
│  13. INSERT INTO obs (... HR ...)               │
│  14. INSERT INTO obs (... BP ...)               │
│  15. INSERT INTO obs (... Temp ...)             │
│  16. INSERT INTO obs (... Weight ...)           │
│  17. COMMIT TRANSACTION                         │
└─────┬───────────────────────────────────────────┘
      │
      │ 18. Success response
      │     (or ROLLBACK on error)
      │
      ▼
┌─────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                           │
│                                                 │
│  19. Return transaction response Bundle         │
│      - HTTP 200 OK                              │
│      - Bundle with created resource IDs/URLs    │
└─────┬───────────────────────────────────────────┘
      │
      ▼
┌─────────────────────────────────────────────────┐
│  Your Integration Application                  │
│                                                 │
│  20. Parse response Bundle                      │
│  21. Extract created resource IDs               │
│  22. Update local state/cache                   │
│  23. Log audit trail                            │
└─────┬───────────────────────────────────────────┘
      │
      │ 24. Display success to user
      │
      ▼
┌────────────┐
│  Clinician │
│ (Success!) │
└────────────┘
```

### Data Flow 2: Create Custom Lab Test (Hybrid FHIR + REST)

```
┌────────────┐
│  Admin     │
│   User     │
└─────┬──────┘
      │ 1. Define new lab test
      │    (not in standard concept dictionary)
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  Your Integration Application                          │
│                                                         │
│  2. Recognize: custom concept needed                   │
│  3. Decision: Use REST API for concept creation        │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 4. POST /ws/rest/v1/concept
      │    Authorization: Basic {credentials}
      │    {
      │      "names": [{"name": "Custom Lab Test", ...}],
      │      "datatype": "...",
      │      "conceptClass": "Test"
      │    }
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  OpenMRS REST API                                       │
│                                                         │
│  5. Validate basic auth                                │
│  6. ConceptController.create()                         │
│  7. ConceptService validates and saves                 │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 8. INSERT INTO concept (...)
      │    INSERT INTO concept_name (...)
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  OpenMRS Database                                       │
│                                                         │
│  9. Concept created with UUID                          │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 10. Return: { uuid: "abc-123", name: "..." }
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  Your Integration Application                          │
│                                                         │
│  11. Store concept UUID: "abc-123"                      │
│  12. Decision: Now use FHIR for lab order              │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 13. POST /ws/fhir2/R4/ServiceRequest
      │     Authorization: Bearer {token}
      │     {
      │       "code": {
      │         "coding": [{
      │           "system": "http://openmrs.org/concepts",
      │           "code": "abc-123",
      │           "display": "Custom Lab Test"
      │         }]
      │       },
      │       "subject": {"reference": "Patient/..."},
      │       ...
      │     }
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  OpenMRS FHIR2 Module                                   │
│                                                         │
│  14. Validate OAuth2 token                             │
│  15. ServiceRequestProvider creates order              │
│  16. Translate FHIR → OpenMRS Order                    │
│  17. Reference concept UUID "abc-123"                  │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 18. INSERT INTO orders (concept_id = ...)
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  OpenMRS Database                                       │
│                                                         │
│  19. Lab order created with custom concept             │
└─────┬───────────────────────────────────────────────────┘
      │
      │ 20. Success responses back up the chain
      │
      ▼
┌────────────┐
│  Admin     │
│ (Success!) │
└────────────┘

Summary: Hybrid approach required because:
- Concept creation: NOT available via FHIR → Use REST API
- Lab order creation: Available via FHIR → Use FHIR API
```

---

## Sequence Diagrams

### Sequence 1: Patient Search with FHIR

```
User          Integration App    FHIR2 Module    OAuth2 Module    OpenMRS Core    Database
 │                 │                  │                │              │             │
 │ Search "John"   │                  │                │              │             │
 ├────────────────>│                  │                │              │             │
 │                 │                  │                │              │             │
 │                 │ GET /fhir2/R4/Patient?name=John  │              │             │
 │                 │  Authorization: Bearer {token}   │              │             │
 │                 ├─────────────────>│                │              │             │
 │                 │                  │                │              │             │
 │                 │                  │ Validate token │              │             │
 │                 │                  ├───────────────>│              │             │
 │                 │                  │                │              │             │
 │                 │                  │ Token valid ✓  │              │             │
 │                 │                  │<───────────────┤              │             │
 │                 │                  │                │              │             │
 │                 │                  │ Search patients(name="John") │             │
 │                 │                  ├─────────────────────────────>│             │
 │                 │                  │                │              │             │
 │                 │                  │                │              │ SELECT * FROM patient
 │                 │                  │                │              │ WHERE names LIKE '%John%'
 │                 │                  │                │              ├────────────>│
 │                 │                  │                │              │             │
 │                 │                  │                │              │ Result rows │
 │                 │                  │                │              │<────────────┤
 │                 │                  │                │              │             │
 │                 │                  │ List<Patient> OpenMRS objects │             │
 │                 │                  │<─────────────────────────────┤             │
 │                 │                  │                │              │             │
 │                 │                  │ Translate to FHIR Bundle     │             │
 │                 │                  │ (PatientTranslator)          │             │
 │                 │                  │                │              │             │
 │                 │ FHIR Bundle      │                │              │             │
 │                 │ (application/fhir+json)           │              │             │
 │                 │<─────────────────┤                │              │             │
 │                 │                  │                │              │             │
 │ Display results │                  │                │              │             │
 │<────────────────┤                  │                │              │             │
 │                 │                  │                │              │             │
```

### Sequence 2: Create Encounter (Transaction Bundle)

```
Clinician    Integration App    FHIR2 Module    OpenMRS Core    Database
    │              │                  │              │             │
    │ Submit form  │                  │              │             │
    ├─────────────>│                  │              │             │
    │              │                  │              │             │
    │              │ Build Bundle:    │              │             │
    │              │ - Encounter      │              │             │
    │              │ - Obs (BP)       │              │             │
    │              │ - Obs (HR)       │              │             │
    │              │ - Obs (Temp)     │              │             │
    │              │                  │              │             │
    │              │ POST /fhir2/R4/  │              │             │
    │              │ Bundle type=transaction         │             │
    │              ├─────────────────>│              │             │
    │              │                  │              │             │
    │              │                  │ BEGIN TRANSACTION          │
    │              │                  ├─────────────────────────────────>│
    │              │                  │              │             │
    │              │                  │ Process Entry 1: Encounter │
    │              │                  ├─────────────>│             │
    │              │                  │              │ INSERT visit│
    │              │                  │              ├────────────>│
    │              │                  │              │<────────────┤
    │              │                  │              │ INSERT enc  │
    │              │                  │              ├────────────>│
    │              │                  │<─────────────┤<────────────┤
    │              │                  │              │             │
    │              │                  │ Process Entry 2: Obs (BP)  │
    │              │                  ├─────────────>│             │
    │              │                  │              │ INSERT obs  │
    │              │                  │              ├────────────>│
    │              │                  │<─────────────┤<────────────┤
    │              │                  │              │             │
    │              │                  │ Process Entry 3: Obs (HR)  │
    │              │                  ├─────────────>│             │
    │              │                  │              │ INSERT obs  │
    │              │                  │              ├────────────>│
    │              │                  │<─────────────┤<────────────┤
    │              │                  │              │             │
    │              │                  │ Process Entry 4: Obs (Temp)│
    │              │                  ├─────────────>│             │
    │              │                  │              │ INSERT obs  │
    │              │                  │              ├────────────>│
    │              │                  │<─────────────┤<────────────┤
    │              │                  │              │             │
    │              │                  │ COMMIT TRANSACTION         │
    │              │                  ├─────────────────────────────────>│
    │              │                  │              │             │
    │              │ Bundle-response  │              │             │
    │              │ (created resources)             │             │
    │              │<─────────────────┤              │             │
    │              │                  │              │             │
    │ Success      │                  │              │             │
    │<─────────────┤                  │              │             │
    │              │                  │              │             │
```

### Sequence 3: Hybrid Flow - Create Custom Concept + Use in FHIR

```
Admin      Integration App    REST API    FHIR2 Module    Database
  │              │                │            │             │
  │ Create custom│                │            │             │
  │ lab test     │                │            │             │
  ├─────────────>│                │            │             │
  │              │                │            │             │
  │              │ POST /rest/v1/concept       │             │
  │              │ (Basic Auth)   │            │             │
  │              ├───────────────>│            │             │
  │              │                │            │             │
  │              │                │ ConceptService.create()  │
  │              │                ├────────────────────────────────>│
  │              │                │            │ INSERT concept
  │              │                │            │             │
  │              │                │<────────────────────────────────┤
  │              │                │ {uuid: "abc-123"}        │
  │              │<───────────────┤            │             │
  │              │                │            │             │
  │              │ Store UUID     │            │             │
  │              │ "abc-123"      │            │             │
  │              │                │            │             │
  │ Now order    │                │            │             │
  │ this test    │                │            │             │
  ├─────────────>│                │            │             │
  │              │                │            │             │
  │              │ POST /fhir2/R4/ServiceRequest            │
  │              │ (OAuth2 Token) │            │             │
  │              │ code.coding.code = "abc-123"             │
  │              ├────────────────────────────>│             │
  │              │                │            │             │
  │              │                │ ServiceRequestProvider   │
  │              │                │ Translate FHIR→Order     │
  │              │                │ (references concept abc-123)
  │              │                │            │             │
  │              │                │            │ INSERT orders
  │              │                │            │ (concept_id=abc-123)
  │              │                │            ├────────────>│
  │              │                │            │             │
  │              │                │<───────────────────────────────┤
  │              │ FHIR ServiceRequest created │             │
  │              │<────────────────────────────┤             │
  │              │                │            │             │
  │ Success      │                │            │             │
  │<─────────────┤                │            │             │
  │              │                │            │             │
```

---

## Security Architecture

### Authentication & Authorization Flow

```
┌─────────────────────────────────────────────────────────────────────┐
│  Security Architecture                                              │
│                                                                     │
│  ┌───────────────────────────────────────────────────────────────┐ │
│  │  FHIR API Security (OAuth2)                                   │ │
│  │                                                               │ │
│  │  1. Client authenticates with OAuth2 provider                │ │
│  │     POST /ws/oauth/token                                      │ │
│  │     grant_type=password&username=user&password=pass          │ │
│  │                                                               │ │
│  │  2. Receive access token                                      │ │
│  │     {                                                         │ │
│  │       "access_token": "eyJhbGciOiJIUzI1...",                 │ │
│  │       "token_type": "Bearer",                                 │ │
│  │       "expires_in": 3600,                                     │ │
│  │       "refresh_token": "tGzv3JOkF0...",                      │ │
│  │       "scope": "read write"                                   │ │
│  │     }                                                         │ │
│  │                                                               │ │
│  │  3. Include token in FHIR requests                           │ │
│  │     GET /ws/fhir2/R4/Patient                                 │ │
│  │     Authorization: Bearer eyJhbGciOiJIUzI1...                │ │
│  │                                                               │ │
│  │  4. OAuth2 filter validates token                            │ │
│  │     - Verify signature                                        │ │
│  │     - Check expiration                                        │ │
│  │     - Load user context                                       │ │
│  │     - Check scopes                                            │ │
│  │                                                               │ │
│  │  5. OpenMRS privilege checking                               │ │
│  │     - User must have appropriate privileges                  │ │
│  │     - "Get Patients", "Add Observations", etc.               │ │
│  └───────────────────────────────────────────────────────────────┘ │
│                                                                     │
│  ┌───────────────────────────────────────────────────────────────┐ │
│  │  REST API Security (Basic Auth or OAuth2)                     │ │
│  │                                                               │ │
│  │  Option A: Basic Authentication                              │ │
│  │  1. Base64 encode credentials                                │ │
│  │     base64("username:password") → "dXNlcm5hbWU6cGFzc3dvcmQ=" │ │
│  │                                                               │ │
│  │  2. Include in request                                        │ │
│  │     GET /ws/rest/v1/concept                                  │ │
│  │     Authorization: Basic dXNlcm5hbWU6cGFzc3dvcmQ=           │ │
│  │                                                               │ │
│  │  3. BasicAuthenticationFilter validates                      │ │
│  │     - Decode credentials                                      │ │
│  │     - Authenticate user                                       │ │
│  │     - Load user context                                       │ │
│  │                                                               │ │
│  │  Option B: OAuth2 (unified auth)                             │ │
│  │  - Same as FHIR API OAuth2 flow                              │ │
│  │  - Recommended for production                                │ │
│  └───────────────────────────────────────────────────────────────┘ │
│                                                                     │
│  ┌───────────────────────────────────────────────────────────────┐ │
│  │  Privilege-Based Authorization                                │ │
│  │                                                               │ │
│  │  OpenMRS Privileges (examples):                              │ │
│  │  ┌─────────────────────────────────────────────────────────┐ │ │
│  │  │ Clinical Data Access:                                   │ │ │
│  │  │ - Get Patients                                          │ │ │
│  │  │ - Add Patients                                          │ │ │
│  │  │ - Edit Patients                                         │ │ │
│  │  │ - Get Encounters                                        │ │ │
│  │  │ - Add Encounters                                        │ │ │
│  │  │ - Get Observations                                      │ │ │
│  │  │ - Add Observations                                      │ │ │
│  │  └─────────────────────────────────────────────────────────┘ │ │
│  │  ┌─────────────────────────────────────────────────────────┐ │ │
│  │  │ Administrative Access:                                  │ │ │
│  │  │ - Manage Concepts                                       │ │ │
│  │  │ - Manage Modules                                        │ │ │
│  │  │ - Manage System Properties                              │ │ │
│  │  │ - Manage Users                                          │ │ │
│  │  │ - Manage Roles                                          │ │ │
│  │  └─────────────────────────────────────────────────────────┘ │ │
│  │                                                               │ │
│  │  Role-Based Access Control (RBAC):                           │ │ │
│  │  - Roles bundle privileges                                   │ │ │
│  │  - Examples: Clinician, Nurse, Admin, Data Entry            │ │ │
│  │  - Use Data Filter Module for advanced RBAC                 │ │ │
│  └───────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────────┘
```

### Security Best Practices Checklist

```
┌─────────────────────────────────────────────────────────────┐
│  Security Implementation Checklist                          │
│                                                             │
│  Transport Security:                                        │
│  ☑ Use HTTPS/TLS for all API communication                 │
│  ☑ Use TLS 1.2 or higher                                   │
│  ☑ Configure strong cipher suites                          │
│  ☑ Implement certificate pinning (mobile apps)             │
│                                                             │
│  Authentication:                                            │
│  ☑ Use OAuth2 for FHIR endpoints (production)              │
│  ☑ Implement token refresh mechanism                       │
│  ☑ Set appropriate token expiration (3600s typical)        │
│  ☑ Never log or expose tokens                              │
│  ☑ Use secure token storage (keychain/keystore for mobile) │
│                                                             │
│  Authorization:                                             │
│  ☑ Implement least privilege principle                     │
│  ☑ Use OpenMRS privilege system                            │
│  ☑ Consider Data Filter Module for row-level security      │
│  ☑ Validate user permissions on every request              │
│  ☑ Log authorization failures                              │
│                                                             │
│  Input Validation:                                          │
│  ☑ Validate all FHIR resources against profiles            │
│  ☑ Sanitize user inputs                                    │
│  ☑ Use parameterized queries (prevent SQL injection)       │
│  ☑ Validate content types                                  │
│  ☑ Implement request size limits                           │
│                                                             │
│  Rate Limiting & DoS Protection:                            │
│  ☑ Implement rate limiting per user/IP                     │
│  ☑ Set request timeout limits                              │
│  ☑ Limit concurrent connections                            │
│  ☑ Implement circuit breakers                              │
│                                                             │
│  Audit & Logging:                                           │
│  ☑ Log all authentication attempts                         │
│  ☑ Log all authorization failures                          │
│  ☑ Log all data modifications                              │
│  ☑ Implement tamper-proof audit trail                      │
│  ☑ Monitor for suspicious patterns                         │
│                                                             │
│  Data Protection:                                           │
│  ☑ Encrypt sensitive data at rest                          │
│  ☑ Encrypt data in transit (TLS)                           │
│  ☑ Implement database encryption                           │
│  ☑ Secure backup encryption                                │
│  ☑ Proper key management (rotate keys)                     │
│                                                             │
│  Compliance:                                                │
│  ☑ HIPAA compliance (if US healthcare)                     │
│  ☑ GDPR compliance (if EU data)                            │
│  ☑ Local healthcare data regulations                       │
│  ☑ Regular security audits                                 │
│  ☑ Penetration testing                                     │
└─────────────────────────────────────────────────────────────┘
```

---

## API Routing Decision Tree

### Decision Flow: Which API to Use?

```
                     ┌───────────────────┐
                     │  Operation Needed │
                     └─────────┬─────────┘
                               │
                               ▼
                 ┌─────────────────────────────┐
                 │  Is this a clinical data    │
                 │  operation?                 │
                 └──────┬──────────────┬───────┘
                        │ YES          │ NO
                        ▼              ▼
         ┌──────────────────────┐  ┌──────────────────────┐
         │ Patient demographics │  │ System administration│
         │ Encounters           │  │ Module management    │
         │ Observations         │  │ Concept creation     │
         │ Orders (meds/labs)   │  │ User management      │
         │ Medications          │  │ Global properties    │
         │ Allergies            │  │ Form definitions     │
         │ Conditions           │  │ Reporting config     │
         │ Immunizations        │  └──────────┬───────────┘
         │ Diagnostic reports   │             │
         └──────────┬───────────┘             │
                    │                         │
                    ▼                         ▼
         ┌──────────────────────┐  ┌──────────────────────┐
         │  Is the resource     │  │  USE REST API        │
         │  in the supported    │  │  /ws/rest/v1/*       │
         │  FHIR list?          │  │                      │
         │  (17 resources)      │  │  - Basic Auth or     │
         └──────┬───────┬───────┘  │    OAuth2            │
                │ YES   │ NO       │  - JSON format       │
                ▼       ▼          │  - OpenMRS-specific  │
    ┌──────────────┐  ┌─────────┐ └──────────────────────┘
    │ USE FHIR API │  │ USE REST│
    │ /fhir2/R4/*  │  │ API     │
    │              │  └─────────┘
    │ - OAuth2     │
    │ - FHIR JSON  │
    │ - Standards  │
    └──────┬───────┘
           │
           ▼
    ┌──────────────────────────┐
    │ Is performance critical  │
    │ & requires optimization? │
    └──────┬──────────┬────────┘
           │ YES      │ NO
           ▼          ▼
    ┌──────────────┐  ┌──────────────┐
    │ Use FHIR     │  │ Use standard │
    │ operations:  │  │ FHIR CRUD    │
    │ - $lastn     │  │ operations   │
    │ - $everything│  └──────────────┘
    │ - Named      │
    │   queries    │
    └──────────────┘
```

### Quick Reference Matrix

| Need To... | Use This API | Endpoint Pattern |
|------------|-------------|------------------|
| **Get patient by ID** | FHIR | `GET /fhir2/R4/Patient/{id}` |
| **Search patients** | FHIR | `GET /fhir2/R4/Patient?name=...` |
| **Create patient** | FHIR | `POST /fhir2/R4/Patient` |
| **Get encounter** | FHIR | `GET /fhir2/R4/Encounter/{id}` |
| **Create encounter** | FHIR | `POST /fhir2/R4/Encounter` |
| **Get observations** | FHIR | `GET /fhir2/R4/Observation?patient=...` |
| **Last N observations** | FHIR | `GET /fhir2/R4/Observation/$lastn?...` |
| **Create observation** | FHIR | `POST /fhir2/R4/Observation` |
| **Order lab test** | FHIR | `POST /fhir2/R4/ServiceRequest` |
| **Order medication** | FHIR | `POST /fhir2/R4/MedicationRequest` |
| **Record dispense** | FHIR | `POST /fhir2/R4/MedicationDispense` |
| **Get allergies** | FHIR | `GET /fhir2/R4/AllergyIntolerance?...` |
| **Get conditions** | FHIR | `GET /fhir2/R4/Condition?...` |
| **Get immunizations** | FHIR | `GET /fhir2/R4/Immunization?...` |
| **Batch operations** | FHIR | `POST /fhir2/R4/` (Bundle type=batch) |
| **Transactional ops** | FHIR | `POST /fhir2/R4/` (Bundle type=transaction) |
| **Create concept** | REST | `POST /rest/v1/concept` |
| **Search concepts** | REST | `GET /rest/v1/concept?q=...` |
| **Manage modules** | REST | `GET/POST /rest/v1/module` |
| **System settings** | REST | `GET/POST /rest/v1/systemsetting` |
| **User management** | REST | `GET/POST /rest/v1/user` |
| **Role management** | REST | `GET/POST /rest/v1/role` |
| **Form definitions** | REST | `GET /rest/v1/form` |

---

## Integration Layers

### Layer Responsibilities

```
┌──────────────────────────────────────────────────────────────────┐
│  Layer 1: Presentation / UI Layer                                │
│  ────────────────────────────────────────────────────────────    │
│  Responsibility:                                                 │
│  - User interface rendering                                      │
│  - User input validation                                         │
│  - Display FHIR/REST data to users                               │
│  - Client-side routing                                           │
│                                                                  │
│  Technologies:                                                   │
│  - Web: React, Angular, Vue, Svelte                             │
│  - Mobile: Flutter, React Native, Native iOS/Android            │
│  - Desktop: Electron, .NET WPF, Java Swing                       │
└──────────────────────────────────────────────────────────────────┘
                               │
                               ▼
┌──────────────────────────────────────────────────────────────────┐
│  Layer 2: Application / Service Layer                           │
│  ────────────────────────────────────────────────────────────    │
│  Responsibility:                                                 │
│  - Business logic orchestration                                  │
│  - API routing decisions (FHIR vs REST)                          │
│  - Data transformation and mapping                               │
│  - Caching strategy                                              │
│  - Error handling and retry logic                                │
│                                                                  │
│  Components:                                                     │
│  - PatientService, EncounterService, ObservationService          │
│  - ConceptService, AdminService                                  │
│  - API Router / Gateway                                          │
│                                                                  │
│  Technologies:                                                   │
│  - Node.js (Express, NestJS, Fastify)                           │
│  - Java (Spring Boot, Quarkus)                                   │
│  - .NET (ASP.NET Core, C#)                                       │
│  - Python (FastAPI, Django, Flask)                               │
└──────────────────────────────────────────────────────────────────┘
                               │
                               ▼
┌──────────────────────────────────────────────────────────────────┐
│  Layer 3: Integration / Adapter Layer                           │
│  ────────────────────────────────────────────────────────────    │
│  Responsibility:                                                 │
│  - FHIR client implementation                                    │
│  - REST client implementation                                    │
│  - Authentication management (OAuth2, Basic Auth)                │
│  - Request/response serialization                                │
│  - HTTP communication                                            │
│                                                                  │
│  Components:                                                     │
│  - FHIRClientAdapter (HAPI FHIR Client)                         │
│  - RESTClientAdapter (HTTP Client)                              │
│  - OAuth2TokenManager                                            │
│  - RequestInterceptors, ResponseInterceptors                     │
│                                                                  │
│  Libraries:                                                      │
│  - HAPI FHIR Client (Java/.NET)                                 │
│  - fhirclient (Python)                                           │
│  - fhir.js (JavaScript)                                          │
│  - Axios, Fetch API, HttpClient                                  │
└──────────────────────────────────────────────────────────────────┘
                               │
                               ▼
┌──────────────────────────────────────────────────────────────────┐
│  Layer 4: OpenMRS Platform (External System)                    │
│  ────────────────────────────────────────────────────────────    │
│  Responsibility:                                                 │
│  - FHIR R4 interface (FHIR2 Module)                             │
│  - REST interface                                                │
│  - Business logic enforcement                                    │
│  - Data persistence                                              │
│  - Security & authorization                                      │
│                                                                  │
│  Components:                                                     │
│  - FHIR2 Module (/ws/fhir2/R4/*)                                │
│  - REST Module (/ws/rest/v1/*)                                  │
│  - OpenMRS Core services                                         │
│  - Hibernate DAOs                                                │
└──────────────────────────────────────────────────────────────────┘
```

---

## Technology Stack Recommendations

### Recommended Stack by Platform

#### Option A: Node.js / TypeScript Stack

```yaml
Backend (Integration Service):
  Language: TypeScript
  Framework: NestJS or Express
  FHIR Client: @types/fhir, axios
  REST Client: axios
  Auth: passport, passport-oauth2
  Testing: Jest, Supertest
  Logging: Winston

Frontend:
  Framework: React or Vue
  State Management: Redux Toolkit or Zustand
  FHIR: fhir.js
  HTTP: Axios

Deployment:
  Container: Docker
  Orchestration: Kubernetes or Docker Compose
  CI/CD: GitHub Actions, GitLab CI
```

#### Option B: Java / Spring Boot Stack

```yaml
Backend (Integration Service):
  Language: Java 17+
  Framework: Spring Boot
  FHIR Client: HAPI FHIR Client
  REST Client: RestTemplate or WebClient
  Auth: Spring Security OAuth2
  Testing: JUnit 5, MockMvc
  Logging: SLF4J + Logback

Frontend:
  Framework: Angular or React
  State Management: NgRx or Redux
  FHIR: HAPI FHIR JS

Deployment:
  Container: Docker
  Build: Maven or Gradle
  Orchestration: Kubernetes
```

#### Option C: .NET / C# Stack

```yaml
Backend (Integration Service):
  Language: C# (.NET 8)
  Framework: ASP.NET Core
  FHIR Client: Firely SDK (formerly FHIR .NET API)
  REST Client: HttpClient
  Auth: IdentityServer, OAuth2
  Testing: xUnit, NUnit
  Logging: Serilog

Frontend:
  Framework: Blazor or React
  FHIR: firely-net-sdk

Deployment:
  Container: Docker
  Orchestration: Kubernetes or Azure Container Apps
```

#### Option D: Python Stack

```yaml
Backend (Integration Service):
  Language: Python 3.11+
  Framework: FastAPI or Django
  FHIR Client: fhirclient
  REST Client: httpx or requests
  Auth: authlib
  Testing: pytest
  Logging: structlog

Frontend:
  Framework: React or Vue (separate)
  Or: Django templates (monolith)

Deployment:
  Container: Docker
  WSGI/ASGI: Gunicorn + Uvicorn
  Orchestration: Kubernetes
```

---

## Conclusion

This architecture document provides comprehensive guidance for integrating with OpenMRS using a hybrid FHIR-first approach with REST API fallback.

### Key Architectural Decisions

1. **FHIR-First for Clinical Data**: Use FHIR R4 API for all clinical operations (70-80% of use cases)
2. **REST for Administration**: Use REST API for system configuration and custom concept management (20-30%)
3. **OAuth2 for Security**: Implement OAuth2 authentication for production FHIR endpoints
4. **Layered Architecture**: Separate concerns across presentation, service, integration, and platform layers
5. **Performance Optimization**: Leverage FHIR operations ($lastn) for efficient queries

### Implementation Roadmap

**Phase 1: Foundation (Week 1-2)**
- Set up development environment
- Install OpenMRS Platform 2.4+ with FHIR2 module
- Configure OAuth2 module
- Create basic FHIR client integration

**Phase 2: Core Clinical Operations (Week 3-4)**
- Implement patient management (FHIR)
- Implement encounter management (FHIR)
- Implement observation operations (FHIR)
- Add OAuth2 authentication

**Phase 3: Administration & Hybrid (Week 5-6)**
- Implement concept management (REST)
- Build API routing layer
- Add hybrid operation support
- Implement error handling

**Phase 4: Optimization & Production (Week 7-8)**
- Add caching layer
- Implement performance optimizations ($lastn)
- Security hardening
- Load testing and tuning

---

**Document Maintained By:** Winston (Architect Agent)
**Last Updated:** 2025-01-25
**Status:** Living Document - Update as implementation evolves
