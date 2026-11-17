namespace EImza.Api.Dtos;

public record CreateUserRequest(string FullName, string Identifier, string Email);

public record UserResponse(
    Guid Id, string FullName, string Identifier, string Email,
    string Role, string Status, DateTimeOffset CreatedAt);

public record UpdateUserStatusRequest(string Status);
