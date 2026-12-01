namespace Library.Core.Domain;

/// <summary>
/// Читател – ученик или учител (FR-10).
/// CardNumber (напр. R-0001) е уникалният идентификатор, който хората виждат и въвеждат.
/// Пазят се само нужните лични данни (NFR-08).
/// </summary>
public sealed class Reader
{
    public int Id { get; }
    public string CardNumber { get; }
    public string FullName { get; }
    public ReaderRole Role { get; }

    /// <summary>Задължителен за ученици; празен за учители.</summary>
    public string ClassName { get; }
    public string Email { get; }

    /// <summary>Деактивиран читател не може да заема (BR-05).</summary>
    public bool Active { get; }

    public Reader(int id, string? fullName, ReaderRole role, string? className = null, string? email = null,
        bool active = true, string? cardNumber = null)
    {
        if (!Enum.IsDefined(typeof(ReaderRole), role))
        {
            throw new ValidationException(Fields.Role, "Изберете роля: ученик или учител.");
        }

        Id = id;
        FullName = Validate.FullName(fullName);
        Role = role;
        Email = Validate.Email(email);
        CardNumber = Validate.CardNumber(cardNumber);
        Active = active;

        if (role == ReaderRole.Student)
        {
            ClassName = Validate.ClassName(className);
            if (ClassName.Length == 0)
            {
                throw new ValidationException(Fields.ClassName, "Ученикът трябва да има клас, напр. 8А.");
            }
        }
        else
        {
            ClassName = ""; // учителите нямат клас
        }
    }

    public Reader WithId(int id)
    {
        return new Reader(id, FullName, Role, ClassName, Email, Active, CardNumber);
    }

    public Reader WithCardNumber(string cardNumber)
    {
        return new Reader(Id, FullName, Role, ClassName, Email, Active, cardNumber);
    }

    public Reader WithActive(bool active)
    {
        return new Reader(Id, FullName, Role, ClassName, Email, active, CardNumber);
    }
}
