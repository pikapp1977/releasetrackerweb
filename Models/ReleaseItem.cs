namespace ReleaseTrackerWeb.Models
{
    public class ReleaseItem
    {
        public int Id { get; set; }
        public int? SprintNumber { get; set; }
        public string WorkItemId { get; set; } = string.Empty;
        public string WorkItemUrl { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int? DeveloperId { get; set; }
        public int? TesterId { get; set; }
        public int? StatusId { get; set; }
        public int? ApplicationId { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string About { get; set; } = string.Empty;
        public DateTime? ReleaseDate { get; set; }

        public Developer? Developer { get; set; }
        public Tester? Tester { get; set; }
        public ReleaseStatus? Status { get; set; }
        public Application? Application { get; set; }

        public string DeveloperName => Developer?.Name ?? string.Empty;
        public string TesterName => Tester?.Name ?? string.Empty;
        public string StatusName => Status?.Name ?? string.Empty;
        public string ApplicationName => Application?.Name ?? string.Empty;
        public bool IsGo => Status?.IsGo ?? false;
    }
}
