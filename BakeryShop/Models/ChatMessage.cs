using BakeryShop.Models;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

public class ChatMessage
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int SenderId { get; set; }

    [Required]
    public string SenderName { get; set; }

    [Required]
    public string Message { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; } = false;

    [Required]
    public string SessionId { get; set; }

    [ForeignKey("SenderId")]
    public virtual ApplicationUser Sender { get; set; }

    public int? ReplyToMessageId { get; set; }

    [ForeignKey("ReplyToMessageId")]
    public virtual ChatMessage ReplyToMessage { get; set; }
}
