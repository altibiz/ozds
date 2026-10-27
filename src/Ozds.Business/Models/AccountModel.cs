using System.ComponentModel.DataAnnotations;

namespace Ozds.Business.Models;

public class AccountModel : Base.AccountModel
{
  public required string Id { get; set; }

  [Required]
  [EmailAddress]
  public required string Email { get; set; }
}
