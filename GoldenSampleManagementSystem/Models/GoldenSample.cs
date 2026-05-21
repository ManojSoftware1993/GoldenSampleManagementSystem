using System.ComponentModel.DataAnnotations;

namespace GoldenSampleManagementSystem.Models
{
    public class GoldenSample
    {
        public int Id { get; set; }

        [Required]
        public string Project { get; set; } = "";

        [Required]
        public string Line { get; set; } = "";
        [Required]
        public string StationName { get; set; } = "";

        [Required]
        public string GoldenSampleNumber { get; set; } = "";

        [Required]
        public string GoldenSampleName { get; set; } = "";

        [Required]
        public string SerialNumber { get; set; } = "";

        [Required]
        public string DRI { get; set; } = "";

        public DateTime CreatedAt { get; set; }

        public int ShelfLifeDays { get; set; }

        public DateTime ExpiringSoonAt { get; set; }

        public DateTime ExpiryAt { get; set; }

        public string Status { get; set; } = "Active";
        public bool IsCurrent { get; set; } = true;
        public string? TrackingStatus { get; set; }
    }
}