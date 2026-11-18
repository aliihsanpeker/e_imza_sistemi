namespace EImza.Api.Dtos;

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, bool MustChangePassword, string Role);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
