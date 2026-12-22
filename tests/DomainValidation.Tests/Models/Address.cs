namespace DomainValidation.Tests.Models;

public class Address
{
    public const string StreetIsRequired =
        "Street is required";
    public const string CityIsRequired =
        "City is required";

    public string Street { get; set; }
    public string City { get; set; }
}
