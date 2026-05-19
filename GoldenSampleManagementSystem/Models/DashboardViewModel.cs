namespace GoldenSampleManagementSystem.Models
{
    public class DashboardViewModel
    {
        public int TotalSamples { get; set; }
        public int ActiveSamples { get; set; }
        public int ExpiringSoonSamples { get; set; }
        public int ExpiredSamples { get; set; }
        public List<GoldenSample> ExpiredSamplesList { get; set; } = new();
        public List<GoldenSample> ExpiringSoonSamplesList { get; set; } = new();
    }
}