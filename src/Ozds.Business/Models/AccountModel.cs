using System.ComponentModel.DataAnnotations;

namespace Ozds.Business.Models;

public class AccountModel : Base.AccountModel
{
  public const int MaxEmailLength = 256;

  public required string Id { get; set; }

  [Required]
  [EmailAddress]
  [MaxLength(MaxEmailLength)]
  public required string Email { get; set; }
}
