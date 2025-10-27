using System;
using System.Linq;
using System.Text.RegularExpressions;
using BistecCare.Integration.Fhir;
using BistecCare.Integration.Fhir.Providers;
using FluentAssertions;
using Hl7.Fhir.Model;
using Xunit;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Fhir.Tests
{
    public class OpenMrsPatientTests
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

            // Avoid potential identifier collision with other tests using local generation
            await Task.Delay(1200);

            var created = await provider.CreatePatientAsync(dto);
            Console.WriteLine(created.ToString());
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
        public async Task CreatePatient_WithLocalIdGeneration_ReturnsIdentifierStartingWith99()
        {
            var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
            var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
            var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";
            var config = new OpenMrsConfig
            {
                Username = username,
                Password = password,
                IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                UseIdGenApi = false,
                IdentifierSourceUuid = null
            };
            var provider = new OpenMrsRestProvider(baseUrl, config);

            var dto = new PatientDto
            {
                GivenName = "Local",
                FamilyName = "Generator",
                Gender = "male",
                BirthDate = DateTime.UtcNow.AddYears(-25).ToString("yyyy-MM-dd"),
                Address1 = "456 Local Street",
                City = "Localtown",
                State = "LT",
                PostalCode = "67890"
            };

            var created = await provider.CreatePatientAsync(dto);
            created.Should().NotBeNull();
            created.Identifier.Should().NotBeNullOrEmpty();
            var value = created.Identifier.First().Value;
            value.Should().NotBeNullOrEmpty();
            value.StartsWith("99").Should().BeTrue("locally generated IDs start with '99' prefix");
            Regex.IsMatch(value, "^[0-9ACDEFGHJKLMNPRTUVWXY]+$").Should().BeTrue("ID must use OpenMRS character set");
        }

        [Fact]
        public async Task CreatePatient_WithIdGenApi_ReturnsIdentifierFromApi()
        {
            var baseUrl = Environment.GetEnvironmentVariable("OPENMRS_BASE_URL") ?? "http://localhost:8080/openmrs";
            var username = Environment.GetEnvironmentVariable("OPENMRS_USERNAME") ?? "admin";
            var password = Environment.GetEnvironmentVariable("OPENMRS_PASSWORD") ?? "Admin123";

            // Discover an identifier source UUID if not provided via environment
            var discoveryProvider = CreateProvider();
            var sources = await discoveryProvider.GetIdentifierSourcesAsync();
            var sourceUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_SOURCE_UUID") ?? sources.FirstOrDefault()?.Uuid;
            if (string.IsNullOrWhiteSpace(sourceUuid))
            {
                // If no identifier sources are present, skip this test
                Console.WriteLine("No identifier sources available; skipping IdGen API test.");
                return;
            }

            var config = new OpenMrsConfig
            {
                Username = username,
                Password = password,
                IdentifierTypeUuid = Environment.GetEnvironmentVariable("OPENMRS_IDENTIFIER_TYPE_UUID") ?? "05a29f94-c0ed-11e2-94be-8c13b969e334",
                LocationUuid = Environment.GetEnvironmentVariable("OPENMRS_LOCATION_UUID") ?? "58c57d25-8d39-41ab-8422-108a0c277d98",
                UseIdGenApi = true,
                IdentifierSourceUuid = sourceUuid
            };
            var provider = new OpenMrsRestProvider(baseUrl, config);

            var dto = new PatientDto
            {
                GivenName = "Api",
                FamilyName = "Generator",
                Gender = "male",
                BirthDate = DateTime.UtcNow.AddYears(-26).ToString("yyyy-MM-dd"),
                Address1 = "789 Api Street",
                City = "Apicity",
                State = "AP",
                PostalCode = "24680"
            };

            var created = await provider.CreatePatientAsync(dto);
            created.Should().NotBeNull();
            created.Identifier.Should().NotBeNullOrEmpty();
            var value = created.Identifier.First().Value;
            value.Should().NotBeNullOrEmpty();
            Regex.IsMatch(value, "^[0-9ACDEFGHJKLMNPRTUVWXY]+$").Should().BeTrue("ID must use OpenMRS character set");
            value.StartsWith("99").Should().BeFalse("IdGen API-generated IDs should not follow the local '99' prefix pattern");
        }
    }
}