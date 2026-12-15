using System;
using System.Collections.Generic;
using System.Text;

namespace Toolbox.Data;

public interface IPrimaryKey
{
    // Gets the primary key value of the entity
    long? IdentityId { get; }
    string PrimaryKey { get; }
}
