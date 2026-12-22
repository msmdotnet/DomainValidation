# Clean Architecture: DomainValidation

Una biblioteca .NET para validación de reglas de negocio en aplicaciones que implementan Clean Architecture, desarrollada durante el entrenamiento "Introducción a Clean Architecture en aplicaciones .NET".
https://ticapacitacion.com/curso/introca/

## Descripción

Esta biblioteca proporciona una base sólida y reutilizable para implementar y validar reglas de negocio siguiendo los principios de Clean Architecture. Facilita la separación de responsabilidades y mantiene las reglas de negocio independientes de frameworks externos y detalles de implementación.


## Requisitos

- .NET 11 o posterior (versión 2.x). La versión 1.0.0 está disponible para .NET 9.

## Instalación

```powershell
dotnet add package MSMDotNet.DomainValidation
```

## Ejemplo rápido

```csharp
internal class CreateOrderDtoSpecification :
    DomainSpecificationBase<CreateOrderDto>
{
    public CreateOrderDtoSpecification(
        IDomainSpecificationsValidator<CreateOrderDetailDto> detailValidator,
        IDomainSpecificationsValidator<AddressDto> addressValidator)
    {
        Property(o => o.CustomerId)
            .IsRequired("El cliente es requerido.")
            .HasFixedLength(5, "El Id del cliente debe tener 5 caracteres.");

        // Validar cada elemento de una colección
        Property(o => o.OrderDetails)
            .NotEmpty("La orden debe tener al menos un producto.")
            .SetValidator(detailValidator);

        // Validar un objeto anidado
        Property(o => o.DeliveryAddress)
            .IsRequired("La dirección de entrega es requerida.")
            .SetValidator(addressValidator);
    }
}
```

Registro en el contenedor de dependencias:

```csharp
services.AddScoped<IDomainSpecification<CreateOrderDto>, CreateOrderDtoSpecification>();
services.AddScoped<IDomainSpecification<CreateOrderDetailDto>, CreateOrderDetailDtoSpecification>();
services.AddScoped<IDomainSpecification<AddressDto>, AddressDtoSpecification>();
services.AddDomainSpecificationsValidator();
```

Uso:

```csharp
// validator es IDomainSpecificationsValidator<CreateOrderDto>, obtenido por inyección de dependencias
var result = await validator.ValidateAsync(orderDto);

if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        // Por ejemplo: OrderDetails[1].ProductId, DeliveryAddress.Street
        Console.WriteLine($"{error.PropertyName}: {error.ErrorMessage}");
    }
}
```

## Documentación

- 📘 [Guía de uso del paquete](https://github.com/msmdotnet/DomainValidation/blob/main/docs/MSMDotNet.DomainValidation.md): referencia completa de la API, reglas disponibles, ejemplos y recomendaciones. Está diseñada también para ser utilizada por agentes de IA.
- 📚 [Laboratorio del curso (PDF)](https://github.com/msmdotnet/DomainValidation/blob/main/docs/DomainValidation.pdf): instrucciones paso a paso del entrenamiento "Introducción a Clean Architecture en aplicaciones .NET" para crear y entender esta biblioteca.
