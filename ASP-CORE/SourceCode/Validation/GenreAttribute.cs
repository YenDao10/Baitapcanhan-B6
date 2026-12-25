using System.ComponentModel.DataAnnotations;
using _89244020117_DaoNgocHoangYen.Data;

namespace _89244020117_DaoNgocHoangYen.Validation;

public sealed class GenreAttribute : ValidationAttribute
{
    public GenreAttribute()
    {
        ErrorMessage = "Hãy nhập ID số của một thể loại đã tồn tại.";
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        if (value is not string text || !int.TryParse(text, out var genreId) || genreId <= 0)
        {
            return new ValidationResult(ErrorMessageString);
        }

        if (validationContext.GetService(typeof(ApplicationDbContext)) is not ApplicationDbContext dbContext)
        {
            throw new InvalidOperationException(
                "ApplicationDbContext must be available to validate a genre ID.");
        }

        if (!dbContext.Genres.Any(genre => genre.ID == genreId))
        {
            return new ValidationResult("ID thể loại không tồn tại.");
        }

        return ValidationResult.Success;
    }
}
