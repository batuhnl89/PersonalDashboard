namespace PersonalDashboard.Models
{
    public class MilestoneProgressRequest
    {
        public int MilestoneId { get; set; }
        public int Amount { get; set; }
        public string? Note { get; set; }
    }

    public class MilestoneCorrectionRequest
    {
        public int MilestoneId { get; set; }
        public int NewValue { get; set; }
        public string? Note { get; set; }
    }
}
