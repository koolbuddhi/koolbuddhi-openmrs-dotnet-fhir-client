using System;

namespace BistecCare.Integration.Fhir
{
    public class SearchParameters
    {
        public string Name { get; set; }
        public string Identifier { get; set; }
        public string BirthDate { get; set; }
        public string Gender { get; set; }
        public DateTime? LastUpdatedAfter { get; set; }
        public int? Count { get; set; }
    }
}