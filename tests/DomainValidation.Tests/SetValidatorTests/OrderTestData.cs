namespace DomainValidation.Tests.SetValidatorTests;
internal class OrderTestData
{
    private static Address ValidAddress() =>
        new Address { Street = "Main 1", City = "CDMX" };

    public static IEnumerable<object[]> GetTestData()
    {
        // 1. Todo válido
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = ValidAddress(),
                AlternateAddresses = [ValidAddress()]
            },
            new ValidationResult([])
        };

        // 2. DeliveryAddress sin Street
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = new Address { Street = "", City = "CDMX" },
                AlternateAddresses = [ValidAddress()]
            },
            new ValidationResult([
                new SpecificationError("DeliveryAddress.Street",
                    Address.StreetIsRequired)
                ])
        };

        // 3. DeliveryAddress sin Street ni City
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = new Address { Street = "", City = "" },
                AlternateAddresses = [ValidAddress()]
            },
            new ValidationResult([
                new SpecificationError("DeliveryAddress.Street",
                    Address.StreetIsRequired),
                new SpecificationError("DeliveryAddress.City",
                    Address.CityIsRequired)
                ])
        };

        // 4. DeliveryAddress null: solo IsRequired, SetValidator no se ejecuta
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = null,
                AlternateAddresses = [ValidAddress()]
            },
            new ValidationResult([
                new SpecificationError("DeliveryAddress",
                    Order.DeliveryAddressRequired)
                ])
        };

        // 5. Segunda dirección alterna sin City
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = ValidAddress(),
                AlternateAddresses = [
                    ValidAddress(),
                    new Address { Street = "Main 2", City = "" }
                    ]
            },
            new ValidationResult([
                new SpecificationError("AlternateAddresses[1].City",
                    Address.CityIsRequired)
                ])
        };

        // 6. AlternateAddresses vacía
        yield return new object[]
        {
            new Order
            {
                DeliveryAddress = ValidAddress(),
                AlternateAddresses = []
            },
            new ValidationResult([
                new SpecificationError("AlternateAddresses",
                    Order.AlternateAddressesRequired)
                ])
        };
    }
}

