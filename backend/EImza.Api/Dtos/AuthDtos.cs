namespace EImza.Api.Dtos;

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, bool MustChangePassword);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
