namespace DomainValidation.Tests.SetValidatorTests;

public class SetValidatorTests
{
    [Theory]
    [MemberData(nameof(SetValidatorTestData.GetTestData),
    MemberType = typeof(SetValidatorTestData))]
    public async Task ValidateAsync_ShouldReturnExpectedResult_WhenValidateDomainSpecifications(
        CreateOrder order,
        ValidationResult expectedResult)
    {
        // Arrange
        IDomainSpecificationsValidator<CreateOrderDetail> OrderDetailValidator =
            new DomainSpecificationsValidator<CreateOrderDetail>([
                new CreateOrderDetailSpecification()
                ]);

        IDomainSpecificationsValidator<CreateOrder> Validator =
            new DomainSpecificationsValidator<CreateOrder>([
                new CreateOrderSpecification(OrderDetailValidator)
                ]);

        // Act
        var Result = await Validator.ValidateAsync(order);

        // Assert
        AssertValidationResult(expectedResult, Result);
    }

    [Fact]
    public async Task ValidateAsync_ShouldValidateItems_WhenPropertyIsEnumerableListOrArray()
    {
        // Arrange
        IDomainSpecificationsValidator<CreateOrderDetail> OrderDetailValidator =
            new DomainSpecificationsValidator<CreateOrderDetail>([
                new CreateOrderDetailSpecification()
                ]);

        IDomainSpecificationsValidator<CollectionTypesOrder> Validator =
            new DomainSpecificationsValidator<CollectionTypesOrder>([
                new CollectionTypesOrderSpecification(OrderDetailValidator)
                ]);

        var Valid = new CreateOrderDetail { ProductId = 1, Quantity = 2, UnitPrice = 3 };
        var Invalid = new CreateOrderDetail { ProductId = 0, Quantity = 2, UnitPrice = 3 };

        var Order = new CollectionTypesOrder
        {
            EnumerableDetails = [Valid, Invalid],
            ListDetails = [Valid, Invalid],
            ArrayDetails = [Valid, Invalid]
        };

        // Act
        var Result = await Validator.ValidateAsync(Order);

        // Assert
        Assert.False(Result.IsValid);
        Assert.Collection(Result.Errors.OrderBy(e => e.PropertyName),
            e => Assert.Equal("ArrayDetails[1].ProductId", e.PropertyName),
            e => Assert.Equal("EnumerableDetails[1].ProductId", e.PropertyName),
            e => Assert.Equal("ListDetails[1].ProductId", e.PropertyName));
        Assert.All(Result.Errors,
            e => Assert.Equal(CreateOrderDetail.ProductIdMessage, e.ErrorMessage));
    }

    [Theory]
    [MemberData(nameof(OrderTestData.GetTestData),
    MemberType = typeof(OrderTestData))]
    public async Task ValidateAsync_ShouldValidateNestedObjectsAndCollections_WhenUsingSetValidator(
        Order order,
        ValidationResult expectedResult)
    {
        // Arrange
        IDomainSpecificationsValidator<Address> AddressValidator =
            new DomainSpecificationsValidator<Address>([
                new AddressSpecification()
                ]);

        IDomainSpecificationsValidator<Order> Validator =
            new DomainSpecificationsValidator<Order>([
                new OrderSpecification(AddressValidator)
                ]);

        // Act
        var Result = await Validator.ValidateAsync(order);

        // Assert
        AssertValidationResult(expectedResult, Result);
    }

    private static void AssertValidationResult(
        ValidationResult expected,
        ValidationResult actual)
    {
        Assert.Equal(expected.IsValid, actual.IsValid);

        if (actual.IsValid == false)
        {
            var ExpectedErrorsOrdered =
                expected.Errors.OrderBy(e => e.PropertyName)
                .ThenBy(e => e.ErrorMessage);
            var ActualErrorsOrdered =
                actual.Errors.OrderBy(e => e.PropertyName)
                .ThenBy(e => e.ErrorMessage);

            Assert.Collection(
                ActualErrorsOrdered,
                ExpectedErrorsOrdered
                .Select(expectedError => (Action<SpecificationError>)(actualError =>
                {
                    Assert.Equal(expectedError.PropertyName, actualError.PropertyName);
                    Assert.Equal(expectedError.ErrorMessage, actualError.ErrorMessage);
                })
                ).ToArray()
            );
        }
        else
        {
            Assert.True(actual.Errors == null || !actual.Errors.Any());
        }
    }
}

