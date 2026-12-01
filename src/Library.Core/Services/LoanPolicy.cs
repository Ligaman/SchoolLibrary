using Library.Core.Domain;

namespace Library.Core.Services;

/// <summary>
/// Числата от бизнес правилата на едно място.
/// Задача #19 от backlog-а ще позволи да се променят от настройките.
/// </summary>
public sealed class LoanPolicy
{
    public int StudentMaxLoans { get; init; } = 3;   // BR-01
    public int TeacherMaxLoans { get; init; } = 10;  // BR-01
    public int StudentLoanDays { get; init; } = 14;  // BR-02
    public int TeacherLoanDays { get; init; } = 30;  // BR-02
    public int ExtensionDays { get; init; } = 7;     // BR-07
    public int ReviewAfterDays { get; init; } = 30;  // BR-12

    public int MaxLoans(ReaderRole role)
    {
        return role == ReaderRole.Teacher ? TeacherMaxLoans : StudentMaxLoans;
    }

    public int LoanDays(ReaderRole role)
    {
        return role == ReaderRole.Teacher ? TeacherLoanDays : StudentLoanDays;
    }
}
