namespace EImza.Api.Dtos;

public record CreateAppVersionRequest(string Version, string FilePath, string? Notes, bool IsMandatory);

public record AppVersionResponse(string Version, string DownloadUrl, string? Notes, bool Mandatory);
