namespace ServiceLib.Models.Entities;

public class DailyTrafficItem
{
    [PrimaryKey] public long Day { get; set; }
    public long Down { get; set; }
    public long Up { get; set; }
}
