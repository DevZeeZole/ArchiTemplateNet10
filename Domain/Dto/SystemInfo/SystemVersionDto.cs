namespace Domain.Dto.SystemInfo;

public class SystemVersionRequestDto
{
    // Version of the calling frontend, returned in the response so both sides appear in one check.
    public string? ClientVersion { get; set; }
}

public class SystemVersionDto
{
    public string Application { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string? ClientVersion { get; set; }
    public DateTime ServerTimeUtc { get; set; }
}
