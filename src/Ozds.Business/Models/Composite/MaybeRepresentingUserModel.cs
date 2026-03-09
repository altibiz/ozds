using System.ComponentModel.DataAnnotations;
using Ozds.Business.Models.Abstractions;

namespace Ozds.Business.Models.Composite;

public class MaybeRepresentingUserModel : IComposite, IValidatableObject
{
  public UserModel User { get; set; } = default!;

  public RepresentativeModel? Representative { get; set; } = default!;

  public NewPasswordModel? NewPassword { get; set; }

  public IEnumerable<ValidationResult> Validate(
    ValidationContext validationContext
  )
  {
    var userContext = new ValidationContext(
      User,
      validationContext,
      validationContext.Items
    );
    foreach (var result in User.Validate(userContext))
    {
      yield return result;
    }

    if (Representative is { }) {
      var representativeContext = new ValidationContext(
        Representative,
        validationContext,
        validationContext.Items
      );
      foreach (var result in Representative.Validate(representativeContext))
      {
        yield return result;
      }
    }

    if (NewPassword is { })
    {
      var passwordContext = new ValidationContext(
        NewPassword,
        validationContext,
        validationContext.Items
      );
      foreach (var result in NewPassword.Validate(passwordContext))
      {
        yield return result;
      }
    }
  }
}
