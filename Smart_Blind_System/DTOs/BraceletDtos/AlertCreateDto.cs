using System.ComponentModel.DataAnnotations;

namespace Smart_Blind_System.API.DTOs.BraceletDtos
{
    public class AlertCreateDto
    {
        [Required]
        public Guid? DeviceId { get; set; }
        [Required]
        public string Description { get; set; }
        [Required]
        [Range(-90, 90)]
        public double? Latitude { get; set; }
        [Required]
        [Range(-180, 180)]
        public double? Longitude { get; set; }
        public double Distance { get; set; }
        public string AlertType { get; set; } // "SOS" or "Obstacle"
    }
}
