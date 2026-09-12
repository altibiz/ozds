using Ozds.Business.Models.Enums;

namespace Ozds.Business.Models;

public record AccountErrorModel(
  AccountErrorKindModel Kind,
  string Code,
  string Description
);

public record AccountResultModel(
  bool Succeeded,
  string? Id,
  IReadOnlyList<AccountErrorModel> Errors
);
