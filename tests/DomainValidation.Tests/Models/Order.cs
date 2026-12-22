namespace DomainValidation.Tests.Models;

public class Order
{
    public const string AlternateAddressesRequired =
        "At least one alternate address is required.";
    public const string DeliveryAddressRequired =
        "Deliver address is required.";

    public IReadOnlyCollection<Address> AlternateAddresses { get; set; }
    public Address DeliveryAddress { get; set; }
}
