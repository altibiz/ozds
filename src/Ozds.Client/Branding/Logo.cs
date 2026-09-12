namespace Ozds.Client.Branding;

public static class Logo
{
  private const string Root = "/logo/helb-koncar-main-logo";

  public const string FullWhite =
    $"{Root}/KONCAR%20Helb%20bijela-cropped.png";

  public const string FullBlue =
    $"{Root}/KONCAR%20Helb%20plava-cropped.png";

  public const string FullBlack =
    $"{Root}/KONCAR%20Helb%20crna-cropped.png";

  public const string CompactWhite =
    $"{Root}/KONCAR%20bijela-compact-cropped.png";

  public const string CompactBlue =
    $"{Root}/KONCAR%20plava-compact-cropped.png";

  public const string Mark = $"{Root}/KONCAR%20mark-cropped.png";

  public static string Full(bool isDarkMode)
  {
    return isDarkMode ? FullWhite : FullBlue;
  }

  public static string Compact(bool isDarkMode)
  {
    return isDarkMode ? CompactWhite : CompactBlue;
  }
}
