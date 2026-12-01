using System.Globalization;
using System.Text.RegularExpressions;

namespace Library.Core.Domain;

/// <summary>
/// Правилата за валидност на данните – на едно място.
/// Всеки метод връща почистената стойност или хвърля ValidationException
/// със съобщение, което може да се покаже на потребителя.
/// </summary>
public static class Validate
{
    public const int MaxText = 200;
    public const int MinYear = 1450; // преди това няма печатни книги

    private static readonly Regex InventoryPattern = new("^INV-[0-9]{4,6}$");
    private static readonly Regex CardPattern = new("^R-[0-9]{4,6}$");
    private static readonly Regex ClassPattern = new(@"^(1[0-2]|[1-9])\s*([А-Яа-я])$");
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    /// <summary>Маха излишните интервали в началото, края и между думите.</summary>
    private static string Clean(string? value)
    {
        var parts = (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", parts);
    }

    private static bool IsDigit(char c)
    {
        return c >= '0' && c <= '9';
    }

    public static string Title(string? value)
    {
        var text = Clean(value);
        if (text.Length == 0)
        {
            throw new ValidationException(Fields.Title, "Заглавието е задължително.");
        }
        if (text.Length > MaxText)
        {
            throw new ValidationException(Fields.Title, $"Заглавието е твърде дълго (до {MaxText} знака).");
        }
        return text;
    }

    public static string Author(string? value)
    {
        var text = Clean(value);
        if (text.Length == 0)
        {
            throw new ValidationException(Fields.Author, "Авторът е задължителен.");
        }
        if (text.Length > MaxText)
        {
            throw new ValidationException(Fields.Author, $"Името на автора е твърде дълго (до {MaxText} знака).");
        }
        return text;
    }

    public static string Optional(string? value, string field, string label, int maxLength)
    {
        var text = Clean(value);
        if (text.Length > maxLength)
        {
            throw new ValidationException(field, $"{label}: най-много {maxLength} знака.");
        }
        return text;
    }

    /// <summary>Проверява година, която вече е число. Празна (null) е позволена.</summary>
    public static int? Year(int? value)
    {
        if (value == null)
        {
            return null;
        }
        var thisYear = DateTime.Today.Year;
        if (value < MinYear || value > thisYear)
        {
            throw new ValidationException(Fields.Year, $"Годината трябва да е между {MinYear} и {thisYear}.");
        }
        return value;
    }

    /// <summary>Превръща въведен текст в година. Празен текст = няма година.</summary>
    public static int? ParseYear(string? text)
    {
        var cleaned = Clean(text);
        if (cleaned.Length == 0)
        {
            return null;
        }
        if (!int.TryParse(cleaned, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            throw new ValidationException(Fields.Year, "Годината трябва да е число, напр. 1998.");
        }
        return Year(year);
    }

    /// <summary>Приема ISBN-10 или ISBN-13, с или без тирета. Връща само цифрите.</summary>
    public static string Isbn(string? value)
    {
        var raw = Clean(value);
        if (raw.Length == 0)
        {
            return "";
        }

        var digits = raw.Replace("-", "").Replace(" ", "").ToUpperInvariant();
        bool valid;
        if (digits.Length == 10 && digits.Substring(0, 9).All(IsDigit) && (IsDigit(digits[9]) || digits[9] == 'X'))
        {
            var total = 0;
            for (var i = 0; i < 10; i++)
            {
                var digit = digits[i] == 'X' ? 10 : digits[i] - '0';
                total += (10 - i) * digit;
            }
            valid = total % 11 == 0;
        }
        else if (digits.Length == 13 && digits.All(IsDigit))
        {
            var total = 0;
            for (var i = 0; i < 13; i++)
            {
                total += (digits[i] - '0') * (i % 2 == 0 ? 1 : 3);
            }
            valid = total % 10 == 0;
        }
        else
        {
            throw new ValidationException(Fields.Isbn, "ISBN трябва да има 10 или 13 цифри.");
        }

        if (!valid)
        {
            throw new ValidationException(Fields.Isbn, "ISBN е невалиден – проверете дали цифрите са въведени правилно.");
        }
        return digits;
    }

    public static string InventoryNumber(string? value)
    {
        var text = Clean(value).ToUpperInvariant();
        if (text.Length == 0)
        {
            throw new ValidationException(Fields.InventoryNumber, "Инвентарният номер е задължителен.");
        }
        if (!InventoryPattern.IsMatch(text))
        {
            throw new ValidationException(Fields.InventoryNumber,
                "Инвентарният номер трябва да е във формат INV-0001 (INV-, после 4 до 6 цифри).");
        }
        return text;
    }

    /// <summary>Празен номер е позволен – тогава системата издава следващия свободен.</summary>
    public static string CardNumber(string? value)
    {
        var text = Clean(value).ToUpperInvariant();
        if (text.Length == 0)
        {
            return "";
        }
        if (!CardPattern.IsMatch(text))
        {
            throw new ValidationException(Fields.CardNumber,
                "Читателският номер трябва да е във формат R-0001 (R-, после 4 до 6 цифри).");
        }
        return text;
    }

    public static string FullName(string? value)
    {
        var text = Clean(value);
        if (text.Length == 0)
        {
            throw new ValidationException(Fields.FullName, "Името е задължително.");
        }
        if (text.Length > MaxText)
        {
            throw new ValidationException(Fields.FullName, $"Името е твърде дълго (до {MaxText} знака).");
        }
        if (!text.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\''))
        {
            throw new ValidationException(Fields.FullName, "Името може да съдържа само букви, интервал и тире.");
        }
        if (!text.Contains(' '))
        {
            throw new ValidationException(Fields.FullName, "Въведете име и фамилия.");
        }
        return text;
    }

    /// <summary>„8а“ → „8А“. Клас от 1 до 12 и една буква на кирилица. Празно е позволено.</summary>
    public static string ClassName(string? value)
    {
        var text = Clean(value);
        if (text.Length == 0)
        {
            return "";
        }
        var match = ClassPattern.Match(text);
        if (!match.Success)
        {
            throw new ValidationException(Fields.ClassName,
                "Класът трябва да е като 8А – число от 1 до 12 и буква на кирилица.");
        }
        return match.Groups[1].Value + match.Groups[2].Value.ToUpperInvariant();
    }

    public static string Email(string? value)
    {
        var text = Clean(value).ToLowerInvariant();
        if (text.Length == 0)
        {
            return "";
        }
        if (text.Length > MaxText || !EmailPattern.IsMatch(text))
        {
            throw new ValidationException(Fields.Email, "Имейлът е невалиден. Пример: ime@uchilishte.bg");
        }
        return text;
    }
}
