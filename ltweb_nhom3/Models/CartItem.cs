using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int ProductId { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; }

        // Navigation properties
        public Product? Product { get; set; }
        public ApplicationUser? User { get; set; }
    }
}
