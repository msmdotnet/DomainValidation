namespace DomainValidation.Tests.SetValidatorTests;

internal class CollectionTypesOrderSpecification : DomainSpecificationBase<CollectionTypesOrder>
{
    public CollectionTypesOrderSpecification(
        IDomainSpecificationsValidator<CreateOrderDetail> orderDetailsValidator)
    {
        Property(o => o.EnumerableDetails)
            .SetValidator(orderDetailsValidator);

        Property(o => o.ListDetails)
            .SetValidator(orderDetailsValidator);

        Property(o => o.ArrayDetails)
            .SetValidator(orderDetailsValidator);
    }
}
