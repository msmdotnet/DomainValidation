namespace DomainValidation.Extensions.PropertySpecificationTreeExtensions;
public static class SetValidatorExtension
{
    public static PropertySpecificationsTree<T, TCollection>
        SetValidator<T, TCollection, TElement>(
        this PropertySpecificationsTree<T, TCollection> tree,
        IDomainSpecificationsValidator<TElement> validator) 
        where TCollection : IEnumerable<TElement>
    {
        tree.Specifications.Add(new Specification<T>(entity =>
        PropertySpecificationTreeHelper.Validate(entity, tree, (errors, value) =>
        {
            if (value is IEnumerable<TElement> Collection)
            {
                int Index = 0;
                foreach (var Item in Collection)
                {
                    AddValidationErrors(errors,
                        $"{tree.PropertyName}[{Index}]", Item, validator);

                    Index++;
                }
            }
        })));

        return tree;
    }

    public static PropertySpecificationsTree<T, TProperty>
        SetValidator<T, TProperty>(
        this PropertySpecificationsTree<T, TProperty> tree,
        IDomainSpecificationsValidator<TProperty> validator)
    {
        tree.Specifications.Add(new Specification<T>(entity =>
        PropertySpecificationTreeHelper.Validate(entity, tree, (errors, value) =>
        {
            if (value is TProperty Instance)
            {
                AddValidationErrors(errors, tree.PropertyName, Instance, validator);
            }
        })));

        return tree;
    }

    private static void AddValidationErrors<TItem>(
        List<SpecificationError> errors,
        string propertyPath,
        TItem item,
        IDomainSpecificationsValidator<TItem> validator)
    {
        var Result = validator.ValidateAsync(item)
            .GetAwaiter().GetResult();

        if (!Result.IsValid)
        {
            foreach (var Error in Result.Errors)
            {
                errors.Add(new SpecificationError(
                    $"{propertyPath}.{Error.PropertyName}",
                    Error.ErrorMessage));
            }
        }
    }
}

