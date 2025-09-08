using System.ComponentModel.DataAnnotations;

namespace BakeryShop.ViewModels
{
    public class CommentViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nội dung bình luận không được để trống")]
        public string Content { get; set; }

        public int ProductId { get; set; }

        public int? ParentCommentId { get; set; }

        public string UserName { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}