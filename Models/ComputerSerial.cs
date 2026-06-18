using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCStoreManagement.Models
{
    public class ComputerSerial
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ComputerId { get; set; }

        [Required(ErrorMessage = "Số Serial không được để trống.")]
        [StringLength(100)]
        public string SerialNumber { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Sẵn có";

        [ForeignKey("ComputerId")]
        public Computer Computer { get; set; }
    }
}