# Uso del paquete MSMDotNet.DomainValidation
Este documento describe cómo utilizar el paquete NuGet `MSMDotNet.DomainValidation` para implementar reglas de validación de DTOs.

## Requisitos e instalación
- Las versiones 2.x requieren .NET 11 o posterior. La versión 1.0.0 está disponible para .NET 9.
- Instalación:

```powershell
dotnet add package MSMDotNet.DomainValidation
```

## Tipos que expone el paquete NuGet

| Tipo                                       | Espacio de nombres            | Descripción
|--------------------------------------------|-------------------------------| -----------
| `IDomainSpecification<T>`                  | DomainValidation.Interfaces   | Interfaz que deben implementar las clases que definen reglas de validación (especificaciones) para un tipo de datos `T`.
| `IDomainSpecificationsValidator<T>`        | DomainValidation.Interfaces   | Interfaz que debe ser inyectada en las clases que deben validar especificaciones para un tipo de datos `T`. 
| `DomainSpecificationBase<T>`               | DomainValidation.Core         | Implementa `IDomainSpecification<T>`. Es la clase base que deben heredar las clases (especificaciones) que definen reglas de validación.
| `PropertySpecificationsTree<T, TProperty>` | DomainValidation.Core         | Clase utilizada para agregar reglas de validación de una propiedad de tipo `TProperty` de una clase de tipo `T`.
| `ValidationResult`                         | DomainValidation.ValueObjects | Almacena el resultado de la validación de las reglas definidas en una especificación.
| `SpecificationError`                       | DomainValidation.ValueObjects | Almacena un error de validación.
| `DomainSpecificationsValidator<T>`         | DomainValidation.Core         | Implementación predeterminada de `IDomainSpecificationsValidator<T>`. Se registra con `AddDomainSpecificationsValidator()`.
| `DomainValidationGuard`                    | DomainValidation.Guards       | Valida un objeto y lanza `DomainValidationException` si la validación falla.
| `DomainValidationException`                | DomainValidation.Exceptions   | Excepción que contiene los errores de validación en la propiedad `Errors`.
| `DependencyContainer`                      | DomainValidation              | Contiene el método de extensión `AddDomainSpecificationsValidator()` de `IServiceCollection`.

> **Nota:** `ValidationResult` tiene el mismo nombre que `System.ComponentModel.DataAnnotations.ValidationResult`. Si ambos espacios de nombres están importados, utilice el nombre completo `DomainValidation.ValueObjects.ValidationResult` o un alias: `using ValidationResult = DomainValidation.ValueObjects.ValidationResult;`.

## Estructura del tipo SpecificationError

```csharp
public class SpecificationError(string propertyName, string errorMessage)
{
    public string PropertyName => propertyName;
    public string ErrorMessage => errorMessage;
}
```
## Estructura del tipo ValidationResult

```csharp
public class ValidationResult(IEnumerable<SpecificationError> errors)
{
    public bool IsValid => errors?.Any() != true;
    public IEnumerable<SpecificationError> Errors => errors;
}
```

## Proceso de implementación
Los siguientes pasos describen el proceso para implementar reglas de validación de una clase llamada `ClassName`

### Paso 1: Crear un archivo llamado `{{ClassName}}Specification.cs`
- El archivo debe definir la clase que herede de `DomainSpecificationBase<T>` donde `T` es el tipo a validar.
- La clase debe incluir un constructor donde se especificarán las reglas de validación.
- La clase se define como `internal`.

El siguiente ejemplo muestra la estructura base de una clase donde se implementarán reglas de validación para el tipo `CreateOrderDetailDto`:

```csharp
internal class CreateOrderDetailDtoSpecification :
    DomainSpecificationBase<CreateOrderDetailDto>
{
    public CreateOrderDetailDtoSpecification()
    {

    }
}

```
### El tipo `DomainSpecificationBase<T>` tiene los siguientes miembros:

- **Constructor:** *public DomainSpecificationBase(bool evaluateOnlyIfNoPreviousErrors = false)*

  Un valor `true` recibido como valor del parámetro indica que la especificación solo debe evaluarse cuando no haya errores de validación en especificaciones previas del objeto evaluado.

- **Propiedad:** *public bool EvaluateOnlyIfNoPreviousErrors { get; }* 

  Un valor `true` indica que la especificación debe evaluarse solamente si no hubo errores en validaciones de especificaciones previas. 

- **Propiedad:** *public bool StopOnFirstEntitySpecificationError { get; protected set; }*

  Un valor `true` indica que, cuando las reglas de una llamada a `Property(...)` generan errores, ya no se evalúan las reglas de las llamadas a `Property(...)` siguientes. Las reglas restantes de la propiedad que falló sí se evalúan (a menos que se haya utilizado `stopOnFirstPropertySpecificationError`) y el método `ValidateSpecificationsAsync` se ejecuta de todos modos.

- **Propiedad:** *public IEnumerable<SpecificationError> Errors { get; protected set; }*
  
  Contiene la colección de errores de validación cuando la validación no fue exitosa. 

- **Método:** *public async Task<bool> ValidateAsync(T entity)*

  Utilizado para validar un objeto de tipo `T`. Devuelve `true` cuando la validación fue exitosa.

- **Método:** *protected PropertySpecificationsTree<T, TProperty> Property<TProperty>(Expression<Func<T, TProperty>> propertyExpression, bool stopOnFirstPropertySpecificationError = false)*

  Utilizado por las clases derivadas para agregar reglas de validación a una propiedad del objeto a validar, donde:

  - `Expression<Func<T, TProperty>> propertyExpression` es una expresión lambda que especifica la propiedad a validar. Recibe un objeto y retorna su propiedad.
  - `bool stopOnFirstPropertySpecificationError = false` es un valor booleano que indica si se debe continuar con la validación de las demás reglas de una propiedad después de que una regla no se haya evaluado con éxito. Un valor `false` indica que se debe continuar con la validación de las demás reglas. Un valor `true` indica que la validación de las demás reglas de una propiedad debe finalizar.
  - Devuelve `PropertySpecificationsTree<T, TProperty>` que permite encadenar las reglas de validación de una propiedad mediante métodos de extensión.

- **Método:** *protected virtual Task<List<SpecificationError>> ValidateSpecificationsAsync(T entity)*

  Puede ser sobrescrito por las clases derivadas para agregar código de validación personalizado, incluyendo validaciones asíncronas. Consulte la sección *Validaciones personalizadas y asíncronas*.

---

### Paso 2: Indicar si la evaluación de las reglas de la especificación debe detenerse ante el primer error encontrado

El siguiente código debe agregarse en el constructor cuando se quiera detener la validación de las reglas de la especificación cuando se encuentre el primer error de validación.

```csharp
StopOnFirstEntitySpecificationError = true;
```
Si no se desea interrumpir la validación no es necesario agregar el código anterior debido a que el valor predeterminado de la propiedad es `false`.

Las propiedades se evalúan en el orden en que se definen con `Property(...)`. Con el valor `true`, después de la primera llamada a `Property(...)` que genere errores ya no se evalúan las siguientes. El método `ValidateSpecificationsAsync` se ejecuta de todos modos.

### Paso 3: Agregar las reglas de validación dentro del constructor utilizando el método `Property` de la clase base.

Ejemplo: 

```csharp
Property(d => d.ProductId)
    .GreaterThan(0,
        CreateOrderMessages.ProductIdGreaterThanZero);
```

El siguiente ejemplo muestra un encadenamiento de reglas para una propiedad. La validación de las reglas continúa aunque una regla falle.

```csharp
Property(u => u.Password)
    .HasMinLength(6, UserRegistration.HasMinLengthErrorMessage)
    .Must(p => p.Any(c => char.IsUpper(c)),
        UserRegistration.UppercaseCharactersAreRequiredErrorMessage)
    .Must(p => p.Any(c => char.IsLower(c)),
        UserRegistration.LowercaseCharactersAreRequiredErrorMessage)
    .Must(p => p.Any(c => char.IsDigit(c)),
        UserRegistration.DigitsAreRequiredErrorMessage)
    .Must(p => p.Any(c => !char.IsLetterOrDigit(c)),
        UserRegistration.SymbolsAreRequiredErrorMessage);
```

El siguiente ejemplo muestra un encadenamiento de reglas para una propiedad. El valor `true` en el método `Property` indica que la validación de las reglas de la propiedad debe detenerse cuando se encuentre el primer error.

```csharp
Property(u => u.Password, true)
    .HasMinLength(6, UserRegistration.HasMinLengthErrorMessage)
    .Must(p => p.Any(c => char.IsUpper(c)),
        UserRegistration.UppercaseCharactersAreRequiredErrorMessage)
    .Must(p => p.Any(c => char.IsLower(c)),
        UserRegistration.LowercaseCharactersAreRequiredErrorMessage)
    .Must(p => p.Any(c => char.IsDigit(c)),
        UserRegistration.DigitsAreRequiredErrorMessage)
    .Must(p => p.Any(c => !char.IsLetterOrDigit(c)),
        UserRegistration.SymbolsAreRequiredErrorMessage);
```

Los siguientes son los métodos de extensión disponibles de `PropertySpecificationsTree<T, TProperty>` con las siguientes observaciones:
- Los métodos de extensión se encuentran en el espacio de nombres `DomainValidation.Extensions.PropertySpecificationTreeExtensions`.
- Los métodos devuelven el mismo tipo que extienden para permitir el encadenamiento de métodos.
- Cuando no se especifica un mensaje de error opcional, se utiliza un mensaje de error predeterminado.
- Cuando el parámetro de mensaje de error no es opcional, debe proporcionarse uno explícitamente.
- `Equal`, `GreaterThan` y `GreaterThanOrEqualTo` requieren que `TProperty` implemente `IComparable<TProperty>`. Por esta razón no pueden utilizarse con tipos que aceptan `null` como `int?` o `decimal?`.

####  `EmailAddress<T>`
**Uso:** validar el formato de un correo electrónico.

**Parámetros:** 
  - this PropertySpecificationsTree<T, string> tree
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, string>

**Ejemplo:**

```csharp
Property(u => u.Email)
    .EmailAddress("El formato de correo no es válido");
```
---

#### `Equal<T, TProperty>`
**Uso:** validar que el valor de una propiedad sea igual a un valor específico.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - TProperty comparisonValue
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(p => p.Tax)
    .Equal(16, "El valor de Tax debe ser 16");
```
---

#### `Equal<T, TProperty>`
**Uso:** validar que el valor de una propiedad sea igual al valor de otra propiedad.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - Expression<Func<T, TProperty>> comparisonProperty
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(u => u.ConfirmPassword)
    .Equal(u => u.Password,
       "La contraseña y su confirmación no coinciden.");
```
---
#### `GreaterThan<T, TProperty>`
**Uso:** validar que el valor de una propiedad sea mayor que un valor específico.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - TProperty comparisonValue
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(d => d.ProductId)
    .GreaterThan(0,
        "El valor del Id de producto debe ser mayor que cero.");
```
---

#### `GreaterThanOrEqualTo<T, TProperty>`
**Uso:** validar que el valor de una propiedad sea mayor o igual que un valor específico.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - TProperty comparisonValue
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(d => d.Price)
    .GreaterThanOrEqualTo(10,
        "El valor Price debe ser mayor o igual que 10.");
```
---

#### `HasFixedLength<T>`
**Uso:** verificar que la longitud de una cadena sea igual a la longitud especificada.

**Parámetros:** 
  - this PropertySpecificationsTree<T, string> tree
  - int length
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, string>

**Ejemplo:**

```csharp
Property(d => d.Id)
    .HasFixedLength(10,
        "La longitud de Id debe ser de 10 caracteres.");
```
---

#### `HasMaxLength<T>`
**Uso:** verificar que la longitud de una cadena no sea mayor a la longitud especificada.

**Parámetros:** 
  - this PropertySpecificationsTree<T, string> tree
  - int maxLength
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, string>

**Ejemplo:**

```csharp
Property(d => d.Id)
    .HasMaxLength(10,
        "La longitud de Id no debe ser mayor a 10 caracteres.");
```
---

#### `HasMinLength<T>`
**Uso:** verificar que la longitud de una cadena sea mayor o igual a la longitud especificada.

**Parámetros:** 
  - this PropertySpecificationsTree<T, string> tree
  - int minLength
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, string>

**Ejemplo:**

```csharp
Property(d => d.Id)
    .HasMinLength(5,
        "La longitud de Id debe ser mayor o igual a 5 caracteres.");
```
---

#### `IsRequired<T, TProperty>`
**Uso:** verificar que el valor de una propiedad sea especificado explícitamente.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(d => d.Id)
    .IsRequired("El valor de Id es requerido.");
```

**Nota:** la regla falla cuando el valor es `null` o cuando es una cadena vacía o formada solo por espacios. En tipos de valor (`int`, `decimal`, etc.) nunca falla porque no pueden ser `null`; para exigir un valor mayor que cero utilice `GreaterThan`.
---

#### `Matches<T>`
**Uso:** verificar que el valor de una propiedad cumpla con la especificación de la expresión regular especificada.

**Parámetros:** 
  - this PropertySpecificationsTree<T, string> tree
  - string regularExpression
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, string>

**Ejemplo:**

```csharp
Property(d => d.Id)
    .Matches("^([0-9]{5})$", "El valor proporcionado debe contener exactamente 5 dígitos.");
```
---

#### `Must<T, TProperty>`
**Uso:** validar una instancia con lógica personalizada. El parámetro `predicate` recibe la instancia a validar y devuelve el resultado `false` o `true` de la evaluación. 

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - Func<T, bool> predicate
  - string errorMessage (obligatorio)

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(u => u.Password)
    .Must((UserRegistration u) =>
       u.Email == "Admin@name.com" && u.Password == "Password",
       "Las credenciales proporcionadas son incorrectas.");
```

Se recomienda declarar el tipo del parámetro de la expresión lambda para indicar claramente que se recibe la instancia completa y no el valor de la propiedad.

---

#### `Must<T, TProperty>`
**Uso:** validar una propiedad con lógica personalizada. El parámetro `predicate` recibe el valor de la propiedad a validar y devuelve el resultado `false` o `true` de la evaluación. 

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - Func<TProperty, bool> predicate
  - string errorMessage (obligatorio)

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(u => u.Password)
    .Must(p => p.Any(c => char.IsUpper(c)),
       "El password debe incluir al menos un caracter mayúscula.");
```
---

#### `NotEmpty<T, TProperty>`
**Uso:** validar que una propiedad no sea `null` o que una colección tenga al menos un elemento. Una cadena vacía (`""`) también se considera vacía.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TProperty> tree
  - string errorMessage = default

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Ejemplo:**

```csharp
Property(o => o.Items)
    .NotEmpty("La orden debe contener al menos un producto.");
```
---

#### `SetValidator<T, TCollection, TElement>`
**Uso:** validar cada elemento de una colección con el validador de su tipo. Acepta cualquier colección: `IEnumerable<T>`, `List<T>`, arreglos, `IReadOnlyCollection<T>`, etc. El validador debe obtenerse mediante inyección de dependencias.

**Parámetros:** 
  - this PropertySpecificationsTree<T, TCollection> tree
  - `IDomainSpecificationsValidator<TElement>` validator
  - Restricción: `TCollection : IEnumerable<TElement>`

**Retorna:** PropertySpecificationsTree<T, TCollection>

**Formato de errores:** `{Propiedad}[{índice}].{PropiedadDelElemento}`, por ejemplo `OrderDetails[1].ProductId`.

---

#### `SetValidator<T, TProperty>`
**Uso:** validar una propiedad que es un objeto (no una colección) con el validador de su tipo. El validador debe obtenerse mediante inyección de dependencias.

**Parámetros:**
  - this PropertySpecificationsTree<T, TProperty> tree
  - `IDomainSpecificationsValidator<TProperty>` validator

**Retorna:** PropertySpecificationsTree<T, TProperty>

**Formato de errores:** `{Propiedad}.{PropiedadDelObjeto}`, por ejemplo `DeliveryAddress.Street`.

**Observaciones (ambas sobrecargas de `SetValidator`):**
- El compilador elige la sobrecarga automáticamente según el tipo de la propiedad. No es necesario especificar argumentos de tipo.
- Si la propiedad es `null`, `SetValidator` no genera errores. Para que sea obligatoria, combínelo con `IsRequired()` (objetos) o `NotEmpty()` (colecciones).
- Los objetos anidados en varios niveles generan rutas completas, por ejemplo `DeliveryAddress.Geo.Latitude`.
- El mismo validador puede utilizarse para una propiedad de tipo objeto y para una colección de ese tipo.

**Ejemplo:**

```csharp
// El constructor recibe los validadores mediante inyección de dependencias
public CreateOrderDtoSpecification(
    IDomainSpecificationsValidator<CreateOrderDetailDto> detailValidator,
    IDomainSpecificationsValidator<AddressDto> addressValidator)
{
    // Validar cada elemento de la colección
    Property(c => c.OrderDetails)
        .NotEmpty("Debe especificarse al menos un elemento de la orden.")
        .SetValidator(detailValidator);

    // Validar un objeto anidado
    Property(c => c.DeliveryAddress)
        .IsRequired("La dirección de entrega es requerida.")
        .SetValidator(addressValidator);
}
```
---

### Ejemplo de especificaciones
A continuación se presentan dos ejemplos de archivos de especificaciones. Los mensajes de error se encuentran declarados en archivos de recursos `.resx`

```csharp
internal class CreateOrderDetailDtoSpecification :
    DomainSpecificationBase<CreateOrderDetailDto>
{
    public CreateOrderDetailDtoSpecification()
    {
        Property(d => d.ProductId)
            .GreaterThan(0,
                CreateOrderMessages.ProductIdGreaterThanZero);

        Property(d => d.Quantity)
            .GreaterThan((short)0,
                CreateOrderMessages.QuantityGreaterThanZero);

        Property(d => d.UnitPrice)
            .GreaterThan(0,
                CreateOrderMessages.UnitPriceGreaterThanZero);
    }
}
```

```csharp
internal class CreateOrderDtoSpecification :
    DomainSpecificationBase<CreateOrderDto>
{
    public CreateOrderDtoSpecification(
        IDomainSpecificationsValidator<CreateOrderDetailDto> detailValidator)
    {
        Property(c => c.CustomerId)
            .NotEmpty(CreateOrderMessages.CustomerIdRequired)
            .HasFixedLength(5, CreateOrderMessages.CustomerIdRequiredLength);

        Property(c => c.ShipAddress)
            .NotEmpty(CreateOrderMessages.ShipAddressRequired)
            .HasMaxLength(60, CreateOrderMessages.ShipAddressMaximumLength);

        Property(c => c.ShipCity)
            .NotEmpty(CreateOrderMessages.ShipCityRequired)
            .HasMinLength(3, CreateOrderMessages.ShipCityMinimumLength)
            .HasMaxLength(15, CreateOrderMessages.ShipCityMaximumLength);

        Property(c => c.ShipCountry)
            .NotEmpty(CreateOrderMessages.ShipCountryRequired)
            .HasMinLength(3, CreateOrderMessages.ShipCountryMinimumLength)
            .HasMaxLength(15, CreateOrderMessages.ShipCountryMaximumLength);

        Property(c => c.ShipPostalCode)
            .HasMaxLength(10, CreateOrderMessages.ShipPostalCodeMaximumLength);

        Property(c => c.OrderDetails)
            .NotEmpty(CreateOrderMessages.OrderDetailsNotEmpty)
            .SetValidator(detailValidator);
    }
}
```
---

### Validaciones personalizadas y asíncronas
Las reglas agregadas con `Property(...)` se evalúan de forma síncrona. Para validaciones que requieren operaciones asíncronas (por ejemplo, consultar una base de datos) o lógica que involucra varias propiedades, sobrescriba el método `ValidateSpecificationsAsync`.

- El método se ejecuta siempre, aun cuando las reglas de `Property(...)` hayan generado errores o `StopOnFirstEntitySpecificationError` sea `true`.
- Debe devolver una lista vacía cuando no hay errores.
- El valor de `PropertyName` de cada `SpecificationError` lo asigna el desarrollador.
- Las dependencias necesarias (por ejemplo, un repositorio) se reciben en el constructor de la especificación mediante inyección de dependencias.

```csharp
internal class UniqueEmailSpecification :
    DomainSpecificationBase<UserRegistrationDto>
{
    readonly IUserRepository Repository;

    public UniqueEmailSpecification(IUserRepository repository) : base(true)
    {
        Repository = repository;
    }

    protected override async Task<List<SpecificationError>>
        ValidateSpecificationsAsync(UserRegistrationDto entity)
    {
        List<SpecificationError> Errors = [];

        if (await Repository.EmailExistsAsync(entity.Email))
            Errors.Add(new SpecificationError(nameof(entity.Email),
                "El correo electrónico ya está registrado."));

        return Errors;
    }
}
```

### Especificaciones condicionales y orden de evaluación
Cuando un tipo tiene varias especificaciones registradas, `IDomainSpecificationsValidator<T>.ValidateAsync` las evalúa de la siguiente manera:

1. Primero evalúa todas las especificaciones creadas con `evaluateOnlyIfNoPreviousErrors = false` (valor predeterminado) y acumula todos sus errores.
2. Si no hubo errores, evalúa las especificaciones creadas con `evaluateOnlyIfNoPreviousErrors = true`, en el orden en que fueron registradas, y se detiene en la primera que falle.

Utilice especificaciones condicionales para validaciones costosas (por ejemplo, consultas a una base de datos) que solo tienen sentido cuando los datos ya son válidos. En el ejemplo anterior, `UniqueEmailSpecification` solo consulta el repositorio si las demás especificaciones de `UserRegistrationDto` no generaron errores.

---

## Hacer disponibles las especificaciones
Para que las clases que requieran validar reglas definidas en las especificaciones, estas deben ser registradas en el contenedor de inyección de dependencias.
Los siguientes pasos describen el proceso para registrar una especificación en el contenedor de inyección de dependencias.

### 1. Registrar la especificación utilizando el método IServiceCollection.AddScoped

El siguiente ejemplo muestra el registro de 2 especificaciones dentro de un método de extensión de `IServiceCollection`:

```csharp
// Registrar la especificación para CreateOrderDetailDto
services.AddScoped<IDomainSpecification<CreateOrderDetailDto>,
    CreateOrderDetailDtoSpecification>();

// Registrar la especificación para CreateOrderDto
services.AddScoped<IDomainSpecification<CreateOrderDto>,
    CreateOrderDtoSpecification>();
```

Observaciones:
- Un tipo puede tener varias especificaciones registradas. El validador las evalúa todas.
- Si una especificación recibe un `IDomainSpecificationsValidator<TOtroTipo>` (por ejemplo, para utilizar `SetValidator`), también deben registrarse las especificaciones de `TOtroTipo`.
- El orden de registro determina el orden de evaluación de las especificaciones condicionales.

### 2. Registrar la implementación predeterminada de `IDomainSpecificationsValidator<T>`
Invocar el método de extensión `AddDomainSpecificationsValidator` de `IServiceCollection`. El método se encuentra en el espacio de nombres `DomainValidation`. 
Solo se requiere la invocación del método en cualquier parte de la aplicación. No se requiere la invocación del método en cada proyecto que implemente especificaciones. 
Si el método se invoca desde distintas partes de la aplicación no tiene efectos secundarios y no es causa de errores.

El siguiente ejemplo muestra el registro de la implementación predeterminada de `IDomainSpecificationsValidator<T>` dentro de un método de extensión de `IServiceCollection`:

```csharp
services.AddDomainSpecificationsValidator();
```

## Uso de las especificaciones
Los siguientes pasos describen el proceso para utilizar las especificaciones para realizar las validaciones.

### 1. Inyectar una instancia de `IDomainSpecificationsValidator<T>` en el constructor de la clase que requiere validar.

El siguiente ejemplo muestra la inyección del validador de especificaciones en el constructor de la clase que requiere validar el objeto de tipo `CreateOrderDto`:

```csharp
internal sealed class CreateOrderInteractor(
    ICreateOrderRepository repository,
    IDomainSpecificationsValidator<CreateOrderDto> validator
    ) : ICreateOrderInputPort
{
```

`IDomainSpecificationsValidator<CreateOrderDto> validator` recibe todas las especificaciones registradas del tipo `CreateOrderDto`.

### 2. Invocar el método `ValidateAsync(T entity)` de `IDomainSpecificationsValidator<T>`. 
Cuando el método `ValidateAsync(T entity)` es invocado, todas las especificaciones del tipo evaluado son validadas.

- El método devuelve una instancia de `ValidationResult`. 
- La propiedad `IsValid` de `ValidationResult` devuelve `true` cuando la validación fue exitosa.
- En caso de error, la propiedad `IEnumerable<SpecificationError> Errors` de `ValidationResult` contiene la colección de errores de validación. 
- La clase `SpecificationError` tiene las siguientes propiedades: 
  - `PropertyName` con el nombre de la propiedad que causó el error.
  - `ErrorMessage` con el mensaje de error. 

El siguiente ejemplo muestra un extracto de código que valida el objeto y procesa los errores encontrados.

```csharp
DomainValidation.ValueObjects.ValidationResult result = 
    await validator.ValidateAsync(orderDto);

if(result.IsValid)
{
    // La validación fue exitosa, proceder con la operación
    // ...
}
else
{
    // La operación NO fue exitosa. Obtener los errores.

    IEnumerable<SpecificationError> errors = result.Errors;
}
```

### Alternativa: validar y lanzar una excepción con `DomainValidationGuard`
El método `DomainValidationGuard.AgainstInvalidSpecification` (espacio de nombres `DomainValidation.Guards`) valida el objeto y, si la validación falla, lanza una `DomainValidationException` (espacio de nombres `DomainValidation.Exceptions`). La propiedad `Errors` (`IReadOnlyList<SpecificationError>`) de la excepción contiene los errores de validación.

```csharp
await DomainValidationGuard.AgainstInvalidSpecification(
    validator, orderDto, "Los datos de la orden no son válidos.");

// Si la ejecución llega aquí, la validación fue exitosa.
```

El código que invoca la operación puede capturar la excepción para procesar los errores:

```csharp
try
{
    // Invocar la operación que utiliza DomainValidationGuard
}
catch (DomainValidationException ex)
{
    foreach (SpecificationError error in ex.Errors)
    {
        // error.PropertyName, error.ErrorMessage
    }
}
```
