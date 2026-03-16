namespace ReleaseTrackerWeb.Models
{
    public class ReleaseStatus
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsGo { get; set; }
        public bool Active { get; set; } = true;
    }
}
