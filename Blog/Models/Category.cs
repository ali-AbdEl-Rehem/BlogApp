using System.ComponentModel.DataAnnotations;

namespace Blog.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "The Name is required")]
        [MaxLength(100, ErrorMessage = "The Category Name cannot exceed 100 character")]
        public string Name { get; set; }

        public string? Description { get; set; }
        IEnumerable<Post> Posts { get; set; }
    }
}
