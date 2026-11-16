namespace ApiServer.Core;

public class ApiLogSectionSettings
{
    public bool IdentityData { get; set; } = true;
    public bool MetaData { get; set; } = true;
    public bool ProcessData { get; set; } = true;
    public bool ResponseData { get; set; } = true;
    public bool End { get; set; } = true;
}
