using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Application.Common;

public static class DtoValidationHelper
{
    public static void Validate(object dto)
    {
        if (dto == null)
            throw new ValidationException("Request body cannot be null");

        // If it's a collection (but not string)
        if (dto is IEnumerable enumerable && dto is not string)
        {
            ValidateCollection(enumerable);
            return;
        }

        ValidateSingle(dto);
    }

    private static void ValidateSingle(object dto)
    {
        var validationResults = new List<ValidationResult>();
        var context = new ValidationContext(dto);

        bool isValid = Validator.TryValidateObject(dto, context, validationResults, validateAllProperties: true);

        if (!isValid)
        {
            var errorMessage = string.Join(" | ", validationResults.Select(v => v.ErrorMessage));
            throw new ValidationException(errorMessage);
        }
    }

    private static void ValidateCollection(IEnumerable collection)
    {
        var errors = new List<string>();
        int index = 0;

        foreach (var item in collection)
        {
            try
            {
                ValidateSingle(item);
            }
            catch (ValidationException ex)
            {
                errors.Add($"Item[{index}]: {ex.Message}");
            }

            index++;
        }

        if (errors.Any())
            throw new ValidationException(string.Join(" || ", errors));
    }
}
