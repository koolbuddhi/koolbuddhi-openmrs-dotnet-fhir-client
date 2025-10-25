using System;

namespace BistecCare.Integration.Fhir
{
    public class FhirProviderException : Exception
    {
        public FhirProviderException(string message) : base(message) { }
        public FhirProviderException(string message, Exception inner) : base(message, inner) { }
    }
}