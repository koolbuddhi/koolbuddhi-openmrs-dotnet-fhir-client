using System;
using System.Linq;
using BistecCare.Integration.Fhir;
using BistecCare.Integration.Fhir.Providers;
using FluentAssertions;
using Hl7.Fhir.Model;
using Xunit;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Fhir.Tests
{
    public class OpenMrsRestProviderTests
    {
        private OpenMrsRestProvider CreateProvider()
        {
            var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
            var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
            var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
            var config = new OpenMrsConfig
            {
                Username = username,
                Password = password,
                IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98"
            };
            return new OpenMrsRestProvider(baseUrl, config);
        }

        [Fact]
        public async Task TestConnection_ReturnsTrue()
        {
            var provider = CreateProvider();
            var ok = await provider.TestConnectionAsync();
            ok.Should().BeTrue("the OpenMRS REST session endpoint should be reachable");
        }

        [Fact]
        public async Task CreatePatient_Then_Read_ReturnsFhirPatient()
        {
            var provider = CreateProvider();

            var dto = new PatientDto
            {
                GivenName = "John",
                FamilyName = "Doe",
                Gender = "male",
                BirthDate = DateTime.UtcNow.AddYears(-30).ToString("yyyy-MM-dd"),
                Address1 = "123 Test Street",
                City = "Testville",
                State = "TS",
                PostalCode = "12345"
            };

            var created = await provider.CreatePatientAsync(dto);
            created.Should().NotBeNull();
            created.Name.Should().NotBeNullOrEmpty();
            created.Identifier.Should().NotBeNullOrEmpty();

            var id = created.Id;
            id.Should().NotBeNullOrEmpty();

            var readBack = await provider.GetPatientAsync(id);
            readBack.Id.Should().Be(id);
            readBack.Name[0].Family.Should().Be("Doe");
            readBack.Name[0].Given.FirstOrDefault().Should().Be("John");
        }

        [Fact]
        public async Task SearchByName_ReturnsBundle()
        {
            var provider = CreateProvider();
            var bundle = await provider.SearchPatientsAsync(new SearchParameters { Name = "John" });
            bundle.Should().NotBeNull();
            bundle.Type.Should().Be(Bundle.BundleType.Searchset);
        }

        [Fact]
        public async Task UpdatePatient_ThrowsNotImplemented()
        {
            var provider = CreateProvider();
        
            var dto = new PatientDto
            {
                GivenName = "Jane",
                FamilyName = "Doe",
                Gender = "F",
                BirthDate = DateTime.UtcNow.AddYears(-28).ToString("yyyy-MM-dd")
            };
        
            Func<Task> act = () => provider.UpdatePatientAsync("nonexistent-id", dto);
            await act.Should().ThrowAsync<NotImplementedException>();
        }

        [Fact]
        public async Task DeletePatient_ThrowsNotSupported()
        {
            var provider = CreateProvider();
        
            Func<Task> act = () => provider.DeletePatientAsync("nonexistent-id");
            await act.Should().ThrowAsync<NotSupportedException>();
        }

        [Fact]
        public async Task GetPatientIdentifierTypes_ReturnsListOfIdentifierTypes()
        {
            var provider = CreateProvider();
            
            var identifierTypes = await provider.GetPatientIdentifierTypesAsync();
            
            identifierTypes.Should().NotBeNull();
            identifierTypes.Should().NotBeEmpty("OpenMRS should have at least one patient identifier type configured");
            
            foreach (var identifierType in identifierTypes)
            {
                identifierType.Uuid.Should().NotBeNullOrEmpty("each identifier type should have a UUID");
                identifierType.Name.Should().NotBeNullOrEmpty("each identifier type should have a name");
            }
        }

        [Fact]
        public async Task GetLocations_ReturnsListOfLocations()
        {
            var provider = CreateProvider();
            
            var locations = await provider.GetLocationsAsync();
            foreach (BistecCare.Integration.Fhir.Providers.Location location in locations)
            {
                Console.WriteLine($"Location: {location.Name} (UUID: {location.Uuid})");
            }

            locations.Should().NotBeNull();
            locations.Should().NotBeEmpty("OpenMRS should have at least one location configured");
            
            foreach (var location in locations)
            {
                location.Uuid.Should().NotBeNullOrEmpty("each location should have a UUID");
                location.Name.Should().NotBeNullOrEmpty("each location should have a name");
            }
        }

        [Fact]
        public async Task GetIdentifierSources_ReturnsListOfIdentifierSources()
        {
            var provider = CreateProvider();
            
    
            var identifierSources = await provider.GetIdentifierSourcesAsync();
            
            Console.WriteLine("Identifier Sources:");
            foreach (BistecCare.Integration.Fhir.Providers.IdentifierSource identifierSource in identifierSources)
            {
                Console.WriteLine($"  UUID: {identifierSource.Uuid}");
                Console.WriteLine($"  Name: {identifierSource.Name}");
              //  Console.WriteLine($"  Display: {identifierSource.Display}");
                Console.WriteLine($"  Description: {identifierSource.Description}");
                Console.WriteLine($"  Base Character Set: {identifierSource.BaseCharacterSet}");
                Console.WriteLine($"  Prefix: {identifierSource.Prefix}");
                Console.WriteLine($"  Suffix: {identifierSource.Suffix}");
                Console.WriteLine($"  First Identifier Base: {identifierSource.FirstIdentifierBase}");
                Console.WriteLine($"  Min Length: {identifierSource.MinLength}");
                Console.WriteLine($"  Max Length: {identifierSource.MaxLength}");
                Console.WriteLine("---");
            }
            identifierSources.Should().NotBeNull();
            // Note: identifier sources might be empty in some OpenMRS installations
            // so we don't assert NotBeEmpty here, but if there are any, they should be valid
            
            foreach (var identifierSource in identifierSources)
            {
                identifierSource.Uuid.Should().NotBeNullOrEmpty("each identifier source should have a UUID");
                identifierSource.Name.Should().NotBeNullOrEmpty("each identifier source should have a name");
            }
        }
    }
}