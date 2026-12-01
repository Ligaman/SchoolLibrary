namespace Library.Core.Domain;

/// <summary>Статус на физически екземпляр (FR-08).</summary>
public enum CopyStatus
{
    Available,
    Loaned,
    Lost,
    WrittenOff
}

/// <summary>Роля на потребителя (FR-02).</summary>
public enum ReaderRole
{
    Student,
    Teacher,
    Librarian
}

/// <summary>Надписи на български за стойностите по-горе.</summary>
public static class DisplayText
{
    public static string ToBulgarian(this CopyStatus status)
    {
        switch (status)
        {
            case CopyStatus.Available: return "налично";
            case CopyStatus.Loaned: return "заето";
            case CopyStatus.Lost: return "изгубено";
            case CopyStatus.WrittenOff: return "отписано";
            default: return status.ToString();
        }
    }

    public static string ToBulgarian(this ReaderRole role)
    {
        switch (role)
        {
            case ReaderRole.Student: return "ученик";
            case ReaderRole.Teacher: return "учител";
            case ReaderRole.Librarian: return "библиотекар";
            default: return role.ToString();
        }
    }
}
