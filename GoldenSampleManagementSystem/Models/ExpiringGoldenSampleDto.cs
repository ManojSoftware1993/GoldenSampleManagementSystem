namespace GoldenSampleManagementSystem.Models
{
    public class ExpiringGoldenSampleDto
    {
        public int Id { get; set; }
        public string Project { get; set; }
        public string Line { get; set; }
        public string StationName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string GoldenSampleNumber { get; set; }
        public string GoldenSampleName { get; set; }
        public string SerialNumber { get; set; }
        public int ShelfLifeDays { get; set; }
        public DateTime ExpiringSoonAt { get; set; }
        public DateTime ExpiryAt { get; set; }
        public string Dri { get; set; }
        public string Status { get; set; }
    }
}
