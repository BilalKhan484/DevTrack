namespace DevTrack.Models.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }

        // ✅ Audit Trail — automatically tracked
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public string? UpdatedBy { get; set; }

        // ✅ Soft Delete — never permanently delete data
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
        public string? DeletedBy { get; set; }
    }
}