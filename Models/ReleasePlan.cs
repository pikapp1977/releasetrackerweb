namespace ReleaseTrackerWeb.Models
{
    public class ReleasePlan
    {
        public int Id { get; set; }
        public int? SprintNumber { get; set; }
        public string RollbackPlan { get; set; } = string.Empty;
        public string AdditionalNotes { get; set; } = string.Empty;
        public bool IsHardened { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }

        public List<ReleasePlanApplication> Applications { get; set; } = new();
    }

    public class ReleasePlanApplication
    {
        public int Id { get; set; }
        public int ReleasePlanId { get; set; }
        public int ApplicationId { get; set; }
        public TimeOnly? PlannedStartTime { get; set; }
        public int? DeploymentDurationMinutes { get; set; }
        public string SupportPersonnel { get; set; } = string.Empty;
        public string Downtime { get; set; } = string.Empty;
        public string RollbackPlan { get; set; } = string.Empty;

        public Application? Application { get; set; }
        public string ApplicationName => Application?.Name ?? string.Empty;
    }
}