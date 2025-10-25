using System;
using System.Linq;
using BistecCare.Integration.Fhir.Providers;
using FluentAssertions;
using Xunit;
using Task = System.Threading.Tasks.Task;

namespace BistecCare.Fhir.Tests
{
    public class OpenMrsMasterDataTests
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
        public async Task GetPatientIdentifierTypes_ReturnsConfiguredTypes()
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
        public async Task GetLocations_ReturnsConfiguredLocations()
        {
            var provider = CreateProvider();
            var locations = await provider.GetLocationsAsync();

            locations.Should().NotBeNull();
            locations.Should().NotBeEmpty("OpenMRS should have at least one location configured");

            foreach (var location in locations)
            {
                location.Uuid.Should().NotBeNullOrEmpty("each location should have a UUID");
                location.Name.Should().NotBeNullOrEmpty("each location should have a name");
            }
        }

        [Fact]
        public async Task GetIdentifierSources_ReturnsListOfSourcesIfAny()
        {
            var provider = CreateProvider();
            var identifierSources = await provider.GetIdentifierSourcesAsync();

            identifierSources.Should().NotBeNull();
            // May be empty depending on installation, so only validate entries if present
            foreach (var identifierSource in identifierSources)
            {
                identifierSource.Uuid.Should().NotBeNullOrEmpty("each identifier source should have a UUID");
                identifierSource.Name.Should().NotBeNullOrEmpty("each identifier source should have a name");
            }
        }
    }
}