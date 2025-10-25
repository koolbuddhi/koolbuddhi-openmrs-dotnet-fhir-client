using System;
using System.Threading.Tasks;
using FluentAssertions;
using Hl7.Fhir.Model;
using OpenMrs.Fhir.Client;
using Xunit;
using Task = System.Threading.Tasks.Task;

namespace OpenMrs.Fhir.Tests
{
    public class PatientCrudTests
    {
        private OpenMrsConfig LoadConfig() => OpenMrsConfig.LoadFromEnv();

        [Fact]
        public async Task CreatePatient_ReturnsResourceWithId()
        {
            var cfg = LoadConfig();
            var client = new OpenMrsFhirClient(cfg);
            var p = await client.BuildMinimalPatientAsync();

            var created = await client.CreatePatientAsync(p);
            created.Should().NotBeNull();
            created.Id.Should().NotBeNullOrEmpty();
            created.Name.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task ReadPatientById_ReturnsExpectedFields()
        {
            var cfg = LoadConfig();
            var client = new OpenMrsFhirClient(cfg);
            var p = await client.BuildMinimalPatientAsync();
            var created = await client.CreatePatientAsync(p);

            var read = await client.ReadPatientAsync(created.Id);
            read.Should().NotBeNull();
            read.Id.Should().Be(created.Id);
            read.Name.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task UpdatePatient_ChangesPersist()
        {
            var cfg = LoadConfig();
            var client = new OpenMrsFhirClient(cfg);
            var p = await client.BuildMinimalPatientAsync(family: "Patient-Original");
            var created = await client.CreatePatientAsync(p);

            // Change the family name and update
            var name = created.Name?[0];
            if (name != null)
            {
                name.Family = "Patient-Updated";
            }

            var updated = await client.UpdatePatientAsync(created);
            updated.Name?[0].Family.Should().Be("Patient-Updated");

            var readBack = await client.ReadPatientAsync(updated.Id);
            readBack.Name?[0].Family.Should().Be("Patient-Updated");
        }

        [Fact]
        public async Task DeletePatient_RemovesResource()
        {
            var cfg = LoadConfig();
            var client = new OpenMrsFhirClient(cfg);
            var p = await client.BuildMinimalPatientAsync();
            var created = await client.CreatePatientAsync(p);

            await client.DeletePatientAsync(created.Id);

            Func<Task> act = async () => await client.ReadPatientAsync(created.Id);
            await act.Should().ThrowAsync<Hl7.Fhir.Rest.FhirOperationException>()
                .Where(e => (int?)e.Status == 404);
        }
    }
}