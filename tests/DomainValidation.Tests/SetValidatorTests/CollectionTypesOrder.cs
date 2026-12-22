namespace DomainValidation.Tests.SetValidatorTests;

internal class CollectionTypesOrder
{
    public IEnumerable<CreateOrderDetail> EnumerableDetails { get; set; }
    public List<CreateOrderDetail> ListDetails { get; set; }
    public CreateOrderDetail[] ArrayDetails { get; set; }
}
