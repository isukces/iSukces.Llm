namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Zgodność deklaracji profilu hosta z nagraniem. Jest to sygnał niezależny od wieku
///     nagrania - wiek mówi, kiedy powstał dowód, a zgodność deklaracji mówi, czy profil
///     hosta został potwierdzony i czy opisuje tę samą wersję.
/// </summary>
public enum LlmRecordingDeclarationStatus
{
    /// <summary>
    ///     Profil hosta ma potwierdzoną wersję i możliwości, a nagranie powstało wobec tej wersji.
    /// </summary>
    Confirmed = 0,

    /// <summary>
    ///     Profil hosta ma potwierdzoną wersję, ale nagranie powstało wobec innej wersji.
    /// </summary>
    VersionMismatch = 1,

    /// <summary>
    ///     Profil hosta nie ma potwierdzonej wersji ani możliwości, więc nagrania nie da się
    ///     porównać z potwierdzoną deklaracją.
    /// </summary>
    Unconfirmed = 2
}
