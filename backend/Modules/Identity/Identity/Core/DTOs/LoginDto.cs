namespace Identity.Core.DTOs;

public sealed record LoginDto(string UsernameOrEmail, string Password);
