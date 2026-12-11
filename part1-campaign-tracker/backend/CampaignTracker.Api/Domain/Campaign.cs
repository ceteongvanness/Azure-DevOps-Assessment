namespace CampaignTracker.Api.Domain;

public class Campaign
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<Event> Events { get; set; } = new();
}
