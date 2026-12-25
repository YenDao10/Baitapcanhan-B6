using System.ComponentModel.DataAnnotations;

namespace _89244020117_DaoNgocHoangYen.Validation;

public sealed class CheckDateGreaterThanTodayAttribute : ValidationAttribute
{
    public CheckDateGreaterThanTodayAttribute()
    {
        ErrorMessage = "Ngày phát hành phải từ hôm nay trở đi.";
    }

    public override bool IsValid(object value)
    {
        return value is DateTime date && date.Date >= DateTime.Today;
    }
}
