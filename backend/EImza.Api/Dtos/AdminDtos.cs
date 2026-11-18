namespace EImza.Api.Dtos;

/// <summary>Süper adminin yeni yönetici oluşturması. TempPassword boşsa sunucu üretir.</summary>
public record CreateAdminRequest(string FullName, string Username, string? Identifier, string? Email, string? Role, string? TempPassword);

/// <summary>Oluşturulan yönetici + elden verilecek geçici parola (bir kez döner).</summary>
public record CreateAdminResponse(Guid Id, string Username, string Role, string TempPassword);

public record AdminResponse(
    Guid Id, string FullName, string Username, string Email,
    string Role, string Status, bool MustChangePassword, DateTimeOffset CreatedAt);

/// <summary>Bir yöneticinin rolünü değiştir (super_admin / admin / signer).</summary>
public record SetAdminRoleRequest(string Role);

/// <summary>Bir yöneticinin parolasını sıfırla. TempPassword boşsa sunucu üretir.</summary>
public record ResetAdminPasswordRequest(string? TempPassword);

public record ResetAdminPasswordResponse(string TempPassword);
