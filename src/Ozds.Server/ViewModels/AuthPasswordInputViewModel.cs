namespace Ozds.Server.ViewModels;

public record AuthPasswordInputViewModel(
  string Name,
  string Placeholder,
  string Autocomplete,
  bool Autofocus = false
);
