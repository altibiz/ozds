namespace Ozds.Data.Entities.Composite;

public class RepresentingUserEntity
{
  public RepresentativeEntity Representative { get; set; } = default!;

  public OzdsAccount Account { get; set; } = default!;
}
