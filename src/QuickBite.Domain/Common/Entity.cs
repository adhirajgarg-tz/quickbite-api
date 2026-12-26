namespace QuickBite.Domain.Common;

/// <summary>Something with an identity. Its id never changes after creation.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; }

    protected static Guid NewId() => Guid.CreateVersion7();
}
