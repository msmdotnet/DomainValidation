namespace DomainValidation.Tests.SetValidatorTests;

internal class OrderSpecification : DomainSpecificationBase<Order>
{
    public OrderSpecification(IDomainSpecificationsValidator<Address> addressValidator)
    {
        Property(o => o.AlternateAddresses)
            .NotEmpty(Order.AlternateAddressesRequired)
            .SetValidator(addressValidator);

        Property(o => o.DeliveryAddress)
            .IsRequired(Order.DeliveryAddressRequired)
            .SetValidator(addressValidator);
    }
}
