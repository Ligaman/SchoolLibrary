namespace Library.Core.Domain;

/// <summary>
/// Основа за всички очаквани грешки. Съобщението (Message) е на български
/// и може да се покаже директно на потребителя.
/// </summary>
public class LibraryException : Exception
{
    public LibraryException(string message) : base(message)
    {
    }
}

/// <summary>Невалидни данни в поле (напр. празно заглавие, грешен ISBN).</summary>
public sealed class ValidationException : LibraryException
{
    /// <summary>Името на полето с грешка – виж <see cref="Fields"/>.</summary>
    public string Field { get; }

    public ValidationException(string field, string message) : base(message)
    {
        Field = field;
    }
}

/// <summary>Стойност, която трябва да е уникална, вече съществува.</summary>
public sealed class DuplicateException : LibraryException
{
    public string Field { get; }

    public DuplicateException(string field, string message) : base(message)
    {
        Field = field;
    }
}

/// <summary>Търсеният запис не съществува.</summary>
public sealed class NotFoundException : LibraryException
{
    public NotFoundException(string message) : base(message)
    {
    }
}

/// <summary>Имена на полетата – по тях интерфейсът знае кое поле да маркира.</summary>
public static class Fields
{
    public const string Title = "Title";
    public const string Author = "Author";
    public const string Isbn = "Isbn";
    public const string Year = "Year";
    public const string Genre = "Genre";
    public const string InventoryNumber = "InventoryNumber";
    public const string Shelf = "Shelf";
    public const string Status = "Status";
    public const string FullName = "FullName";
    public const string Role = "Role";
    public const string ClassName = "ClassName";
    public const string Email = "Email";
    public const string CardNumber = "CardNumber";
}
