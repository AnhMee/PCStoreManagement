using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PCStoreManagement.Models
{
    public class Computer
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm không được để trống")]
        [StringLength(250)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }

        [Required(ErrorMessage = "Giá bán không được để trống")]
        [Range(1000, 1000000000, ErrorMessage = "Giá bán phải là số dương hợp lệ")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Thời hạn bảo hành không được để trống")]
        [Range(0, 120, ErrorMessage = "Thời hạn bảo hành từ 0 đến 120 tháng")]
        public int WarrantyMonths { get; set; }

        // Thêm dấu ? để hệ thống hiểu trường này cho phép rỗng, không bắt bẻ Validation
        public string? Image_URL { get; set; }

        public string? Description { get; set; }

        public bool IsDeleted { get; set; } = false;
    }
}