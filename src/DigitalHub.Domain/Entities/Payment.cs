namespace DigitalHub.Domain.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime PaidAtUtc { get; set; }
    public string? Reference { get; set; }

    public ApplicationUser? User { get; set; }
    public Course? Course { get; set; }
}
