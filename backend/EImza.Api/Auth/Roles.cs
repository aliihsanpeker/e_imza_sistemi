namespace EImza.Api.Auth;

/// <summary>Sistemdeki rol adları ve yetki grupları. Tek kaynak: yazım hatasını önler.</summary>
public static class Roles
{
    public const string SuperAdmin = "super_admin";
    public const string Admin = "admin";
    public const string Signer = "signer";

    /// <summary>Normal yönetim uçları: hem admin hem süper admin erişir.</summary>
    public const string AdminOrSuperAdmin = Admin + "," + SuperAdmin;
}
