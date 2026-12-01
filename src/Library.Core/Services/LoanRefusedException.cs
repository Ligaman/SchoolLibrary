using Library.Core.Domain;

namespace Library.Core.Services;

/// <summary>Причини за отказ при заемане и връщане (FR-14, UC-01 A1–A5, UC-02 B2).</summary>
public enum RefusalCode
{
    ReaderNotFound,
    ReaderInactive,     // BR-05
    HasOverdue,         // BR-03, A1
    LimitReached,       // BR-01, A2
    CopyNotFound,       // A3
    CopyNotAvailable,   // BR-04, A4
    ReferenceOnly,      // BR-06, A5
    NotLoaned,          // UC-02, B2
    CannotExtend        // BR-07
}

/// <summary>
/// Действието е отказано заради бизнес правило. Интерфейсът показва Message,
/// а по Code решава каква следваща стъпка да предложи
/// (напр. бутон „Приеми просрочената книга“ при HasOverdue).
/// </summary>
public sealed class LoanRefusedException : LibraryException
{
    public RefusalCode Code { get; }

    public LoanRefusedException(RefusalCode code, string details = "")
        : base((Describe(code) + " " + details).Trim())
    {
        Code = code;
    }

    private static string Describe(RefusalCode code)
    {
        switch (code)
        {
            case RefusalCode.ReaderNotFound: return "Няма такъв читател.";
            case RefusalCode.ReaderInactive: return "Читателят е деактивиран.";
            case RefusalCode.HasOverdue: return "Читателят има просрочена книга.";
            case RefusalCode.LimitReached: return "Достигнат е лимитът на заети книги.";
            case RefusalCode.CopyNotFound: return "Няма екземпляр с този номер.";
            case RefusalCode.CopyNotAvailable: return "Екземплярът не е наличен.";
            case RefusalCode.ReferenceOnly: return "Тази книга не се изнася.";
            case RefusalCode.NotLoaned: return "Този екземпляр не е зает.";
            case RefusalCode.CannotExtend: return "Заемането не може да се удължи.";
            default: return "Действието е отказано.";
        }
    }
}
