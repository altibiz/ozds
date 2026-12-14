using System.ComponentModel.DataAnnotations;

namespace Ozds.Business.Models.Base;

public abstract class AccountModel : IValidatableObject
{
  public virtual IEnumerable<ValidationResult> Validate(
    ValidationContext validationContext
  )
  {
    return Enumerable.Empty<ValidationResult>();
  }
}
