namespace FootballApi.DTOs
{
    public class PersonNationalityDto
    {
        public string FullName { get; set; } = string.Empty;
        public string? Country { get; set; }
        public string? CountryCode { get; set; }
    }
}
