namespace Nathanget.Api.Rules;

/// <summary>
/// Ålder räknad bara på kalenderdatum. <see cref="DateOnly"/> har varken klockslag
/// eller tidszon, så en födelsedag kan inte hamna på fel dag.
/// </summary>
public static class Age
{
    /// <summary>
    /// Hela år vid <paramref name="today"/>. Den som är född 29 februari fyller år
    /// 1 mars när det inte är skottår.
    /// </summary>
    public static int Calculate(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        var hadBirthday = (today.Month, today.Day).CompareTo((birthDate.Month, birthDate.Day)) >= 0;
        return hadBirthday ? age : age - 1;
    }

    public static bool IsOldEnough(DateOnly birthDate, DateOnly today) =>
        Calculate(birthDate, today) >= UserLimits.MinAge;
}
