namespace Rdg.Bl;

public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
    public void MarkUpdated()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
