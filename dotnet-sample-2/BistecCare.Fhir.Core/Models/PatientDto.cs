namespace BistecCare.Integration.Fhir
{
    public class PatientDto
    {
        public string GivenName { get; set; }
        public string FamilyName { get; set; }
        public string Gender { get; set; }
        public string BirthDate { get; set; }
        public string Identifier { get; set; }
        public string Address1 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
    }
}