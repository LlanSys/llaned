namespace LE.Domain.Features.IAM.Users.Enums;

public enum AccountKind
{
    Human = 0,
    SupportProxy = 1,
    DemoProxy = 2,

    /// <summary>A roster student's sign-in account: email code only, submissions only, no staff seat.</summary>
    Student = 3
}
