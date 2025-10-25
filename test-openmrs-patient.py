"""
OpenMRS FHIR Patient Creation Test
Tests different patient payload variations to find what works
"""

import requests
import json
from datetime import datetime

# Configuration
OPENMRS_BASE_URL = "http://localhost:8080/openmrs/ws/fhir2/R4"
USERNAME = "admin"
PASSWORD = "Admin123"

def test_patient_creation(payload, test_name):
    """Test patient creation with given payload"""
    url = f"{OPENMRS_BASE_URL}/Patient"
    headers = {
        "Content-Type": "application/fhir+json",
        "Accept": "application/fhir+json"
    }

    print(f"\n{'='*60}")
    print(f"TEST: {test_name}")
    print(f"{'='*60}")
    print(f"Payload:\n{json.dumps(payload, indent=2)}\n")

    try:
        response = requests.post(
            url,
            json=payload,
            headers=headers,
            auth=(USERNAME, PASSWORD),
            timeout=10
        )

        print(f"Status Code: {response.status_code}")
        print(f"Response:\n{json.dumps(response.json(), indent=2)}")

        if response.status_code == 201:
            print(f"✅ SUCCESS: Patient created!")
            return True
        else:
            print(f"❌ FAILED: {response.status_code}")
            return False

    except Exception as e:
        print(f"❌ ERROR: {e}")
        return False

# Test 1: Your current request (complete version)
test1_payload = {
    "resourceType": "Patient",
    "identifier": [
        {
            "use": "official",
            "system": "http://your-organization.com/patient-id",
            "value": f"PATIENT-TEST-{datetime.now().strftime('%Y%m%d%H%M%S')}"
        }
    ],
    "active": True,
    "name": [
        {
            "use": "official",
            "family": "Doe",
            "given": ["John", "Michael"],
            "prefix": ["Mr."]
        }
    ],
    "telecom": [
        {
            "system": "phone",
            "value": "+1-555-123-4567",
            "use": "home"
        },
        {
            "system": "email",
            "value": "john.doe@email.com",
            "use": "home"
        }
    ],
    "gender": "male",
    "birthDate": "1990-01-15",
    "address": [
        {
            "use": "home",
            "type": "both",
            "line": ["123 Main Street", "Apt 4B"],
            "city": "Boston",
            "state": "MA",
            "postalCode": "02101",
            "country": "USA"
        }
    ]
}

# Test 2: Absolute minimal (just required fields)
test2_payload = {
    "resourceType": "Patient",
    "identifier": [
        {
            "use": "official",
            "system": "http://test.org/patient-id",
            "value": f"MIN-{datetime.now().strftime('%Y%m%d%H%M%S')}"
        }
    ],
    "name": [
        {
            "family": "TestPatient",
            "given": ["Test"]
        }
    ]
}

# Test 3: With OpenMRS-specific identifier system
# OpenMRS often uses specific identifier types that need to be configured
test3_payload = {
    "resourceType": "Patient",
    "identifier": [
        {
            "use": "official",
            "type": {
                "coding": [
                    {
                        "system": "http://terminology.hl7.org/CodeSystem/v2-0203",
                        "code": "MR",
                        "display": "Medical Record Number"
                    }
                ]
            },
            "system": "http://hospital.org/mrn",
            "value": f"MRN-{datetime.now().strftime('%Y%m%d%H%M%S')}"
        }
    ],
    "name": [
        {
            "use": "official",
            "family": "Smith",
            "given": ["Jane"]
        }
    ],
    "gender": "female",
    "birthDate": "1985-06-20"
}

# Test 4: Multiple identifiers with first one official
test4_payload = {
    "resourceType": "Patient",
    "identifier": [
        {
            "use": "official",
            "system": "http://test.org/patient-id",
            "value": f"PAT-{datetime.now().strftime('%Y%m%d%H%M%S')}"
        },
        {
            "use": "secondary",
            "type": {
                "coding": [
                    {
                        "system": "http://terminology.hl7.org/CodeSystem/v2-0203",
                        "code": "MR",
                        "display": "Medical Record Number"
                    }
                ]
            },
            "system": "http://hospital.org/mrn",
            "value": f"MRN-{datetime.now().strftime('%Y%m%d%H%M%S')}"
        }
    ],
    "active": True,
    "name": [
        {
            "use": "official",
            "family": "Doe",
            "given": ["John"]
        }
    ],
    "gender": "male",
    "birthDate": "1990-01-15"
}

def check_server_capabilities():
    """Check OpenMRS capabilities"""
    print("\n" + "="*60)
    print("CHECKING SERVER CAPABILITIES")
    print("="*60)

    try:
        url = f"{OPENMRS_BASE_URL}/metadata"
        response = requests.get(url, timeout=10)

        if response.status_code == 200:
            capability = response.json()
            print(f"✅ Server: {capability.get('software', {}).get('name', 'Unknown')}")
            print(f"✅ FHIR Version: {capability.get('fhirVersion', 'Unknown')}")

            # Find Patient resource capabilities
            rest = capability.get('rest', [{}])[0]
            patient_resource = next(
                (r for r in rest.get('resource', []) if r.get('type') == 'Patient'),
                None
            )

            if patient_resource:
                print(f"\n📋 Patient Resource Capabilities:")
                print(f"  - Interactions: {[i.get('code') for i in patient_resource.get('interaction', [])]}")
                print(f"  - Conditional Create: {patient_resource.get('conditionalCreate', False)}")
                print(f"  - Search Params: {[sp.get('name') for sp in patient_resource.get('searchParam', [])]}")
        else:
            print(f"❌ Failed to get capabilities: {response.status_code}")

    except Exception as e:
        print(f"❌ ERROR: {e}")

def main():
    print("OpenMRS FHIR Patient Creation Validator")
    print(f"Target: {OPENMRS_BASE_URL}")
    print(f"Time: {datetime.now()}")

    # First check server capabilities
    check_server_capabilities()

    # Run tests
    tests = [
        (test2_payload, "Absolute Minimal Patient"),
        (test3_payload, "Patient with MRN Identifier Type"),
        (test4_payload, "Patient with Multiple Identifiers"),
        (test1_payload, "Complete Patient (Your Original Request)"),
    ]

    results = []
    for payload, name in tests:
        success = test_patient_creation(payload, name)
        results.append((name, success))

        if not success:
            print("\n⚠️  This test failed. Trying next variation...\n")

    # Summary
    print("\n" + "="*60)
    print("TEST SUMMARY")
    print("="*60)
    for name, success in results:
        status = "✅ PASS" if success else "❌ FAIL"
        print(f"{status}: {name}")

    # Provide recommendation
    print("\n" + "="*60)
    print("RECOMMENDATION")
    print("="*60)

    if any(success for _, success in results):
        print("✅ At least one test passed!")
        print("Use the successful payload format for your .NET client.")
    else:
        print("❌ All tests failed!")
        print("\nPossible issues:")
        print("1. OpenMRS identifier type might not be configured")
        print("2. Check OpenMRS admin console: Administration > Manage Patient Identifier Types")
        print("3. You may need to create a patient identifier type first")
        print("4. Verify your OpenMRS credentials and permissions")

if __name__ == "__main__":
    main()
