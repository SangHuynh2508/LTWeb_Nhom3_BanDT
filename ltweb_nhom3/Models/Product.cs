using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ltweb_nhom3.Models
{
    public class Product
    {
        public int Id { get; set; }
        [Required, StringLength(100)]
        public string Name { get; set; }
        [Range(0.01, 100000000.00)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public string Description { get; set; }
        public string? ImageUrl { get; set; }
        public List<ProductImage>? Images { get; set; }
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Phone specifications
        [StringLength(50)]
        public string? Brand { get; set; }
        [StringLength(20)]
        public string? OperatingSystem { get; set; }
        [StringLength(10)]
        public string? RAM { get; set; }
        [StringLength(10)]
        public string? Storage { get; set; }
    }
}
