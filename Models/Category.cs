using System.ComponentModel.DataAnnotations;

namespace PCStoreManagement.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục không được để trống.")]
        [StringLength(100)]
        public string Name { get; set; }

        public ICollection<Computer> Computers { get; set; } = new List<Computer>();
    }
}