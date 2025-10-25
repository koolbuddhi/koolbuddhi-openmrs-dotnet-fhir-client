namespace BistecCare.Integration.Fhir
{
    public interface IFhirProviderFactory
    {
        IFhirProvider CreateProvider(FhirProviderType providerType);
        IFhirProvider CreateProvider(string profileName);
    }
}