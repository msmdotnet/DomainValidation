namespace DomainValidation.Tests.SetValidatorTests;

internal class AddressSpecification : DomainSpecificationBase<Address>
{
    public AddressSpecification()
    {
        Property(a => a.Street)
            .IsRequired(Address.StreetIsRequired);

        Property(a => a.City)
            .IsRequired(Address.CityIsRequired);
    }
}
