namespace Nathanget.Api.Rules;

/// <summary>Gränser och fasta val för profiler – det enda stället i C# där de står.</summary>
public static class ProfileLimits
{
    public const int MaxInterests = 15;
    public const int MaxInterestLength = 30;
    public const int MaxBioLength = 500;
    public const int MaxCityLength = 60;
    public const int MaxFavoriteLength = 120;

    /// <summary>Nycklar för de färdiga profilbilderna (inga egna bilder laddas upp).</summary>
    public static readonly IReadOnlyList<string> AvatarKeys =
        ["profil1", "profil2", "profil3", "profil4", "profil6"];

    /// <summary>Sveriges 21 län.</summary>
    public static readonly IReadOnlyList<string> SwedishCounties =
    [
        "Blekinge län",
        "Dalarnas län",
        "Gotlands län",
        "Gävleborgs län",
        "Hallands län",
        "Jämtlands län",
        "Jönköpings län",
        "Kalmar län",
        "Kronobergs län",
        "Norrbottens län",
        "Skåne län",
        "Stockholms län",
        "Södermanlands län",
        "Uppsala län",
        "Värmlands län",
        "Västerbottens län",
        "Västernorrlands län",
        "Västmanlands län",
        "Västra Götalands län",
        "Örebro län",
        "Östergötlands län",
    ];
}
