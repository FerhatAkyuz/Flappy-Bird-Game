namespace FlappyBird.Core;

/// <summary>
/// El ile çizilmiş piksel-art haritaları.
/// K = kontur, W = beyaz, L = açık ton, Y = ana renk, O = koyu ton, R = gaga.
/// </summary>
internal static class SpriteData
{
    public static readonly string[] BirdUp =
    {
        "......KKKKKK.....",
        "....KKLLLKWWK....",
        "...KLLYYKWWWWK...",
        ".KKKKYYYKWWWKWK..",
        "KWWWWKYYKWWWKWK..",
        "KWWWWWKYYKWWWWK..",
        ".KKWWKYYYYKKKKKK.",
        "..KKKYYYYKRRRRRRK",
        "..KYYYYYKRKKKKKK.",
        "..KKKOOOOKRRRRRK.",
        "...KKOOOOOKKKKK..",
        ".....KKKKK.......",
    };

    public static readonly string[] BirdMid =
    {
        "......KKKKKK.....",
        "....KKLLLKWWK....",
        "...KLLYYKWWWWK...",
        "..KLYYYYKWWWKWK..",
        ".KKKKYYYKWWWKWK..",
        "KWWWWKYYYKWWWWK..",
        "KWWWWWKYYYKKKKKK.",
        "KYWWWYKYYKRRRRRRK",
        ".KYYYKYYKRKKKKKK.",
        "..KKKOOOOKRRRRRK.",
        "...KKOOOOOKKKKK..",
        ".....KKKKK.......",
    };

    public static readonly string[] BirdDown =
    {
        "......KKKKKK.....",
        "....KKLLLKWWK....",
        "...KLLYYKWWWWK...",
        "..KLYYYYKWWWKWK..",
        "..KYYYYYKWWWKWK..",
        ".KYYYYYYYKWWWWK..",
        "KKKKKKYYYYKKKKKK.",
        "KWWWWWKYYKRRRRRRK",
        "KWWWWKYYKRKKKKKK.",
        ".KWWKOOOOKRRRRRK.",
        "..KKKOOOOOKKKKK..",
        ".....KKKKK.......",
    };

    /// <summary>Duraklatma düğmesi simgesi.</summary>
    public static readonly string[] PauseIcon =
    {
        "KKKKKKKKKKKKK",
        "KWWWWWWWWWWWK",
        "KWWKKKWKKKWWK",
        "KWWKOKWKOKWWK",
        "KWWKOKWKOKWWK",
        "KWWKOKWKOKWWK",
        "KWWKOKWKOKWWK",
        "KWWKOKWKOKWWK",
        "KWWKOKWKOKWWK",
        "KWWKKKWKKKWWK",
        "KWWWWWWWWWWWK",
        "KKKKKKKKKKKKK",
    };

    /// <summary>"Dokun" ipucu oku.</summary>
    public static readonly string[] TapArrow =
    {
        "......K......",
        ".....KWK.....",
        "....KWWWK....",
        "...KWWWWWK...",
        "..KWWWWWWWK..",
        ".KWWWWWWWWWK.",
        "KKKKWWWWWKKKK",
        "...KWWWWWK...",
        "...KWWWWWK...",
        "...KWWWWWK...",
        "...KKKKKKK...",
    };

    /// <summary>Madalya parıltısı (5 kare animasyon, 5x5).</summary>
    public static readonly string[][] Sparkle =
    {
        new[] { ".....", ".....", "..W..", ".....", "....." },
        new[] { ".....", "..W..", ".WWW.", "..W..", "....." },
        new[] { "..W..", "..W..", "WWWWW", "..W..", "..W.." },
        new[] { ".....", "..W..", ".WWW.", "..W..", "....." },
        new[] { ".....", ".....", "..W..", ".....", "....." },
    };

    /// <summary>Hoparlör simgeleri (ses açık/kapalı).</summary>
    public static readonly string[] SoundOn =
    {
        "....K......",
        "...KK...K..",
        "KKKWK.K..K.",
        "KWWWK..K.K.",
        "KWWWK..K.K.",
        "KKKWK.K..K.",
        "...KK...K..",
        "....K......",
    };

    public static readonly string[] SoundOff =
    {
        "....K......",
        "...KK......",
        "KKKWK.K...K",
        "KWWWK..K.K.",
        "KWWWK...K..",
        "KKKWK..K.K.",
        "...KK.K...K",
        "....K......",
    };
}
