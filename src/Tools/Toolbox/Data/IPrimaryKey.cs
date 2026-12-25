namespace Toolbox.Data;

public interface IPrimaryKey
{
    // Gets the primary key value of the entity
    long? IdentityId { get; }
    string PrimaryKey { get; }
}
