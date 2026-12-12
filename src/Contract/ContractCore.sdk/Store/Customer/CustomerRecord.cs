using System.ComponentModel.DataAnnotations.Schema;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record CustomerRecord
{
    public long? CustomerId { get; set; }
    public string Email { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string? JsonData { get; set; }

    public static IValidator<CustomerRecord> Validator { get; } = new Validator<CustomerRecord>()
        .RuleFor(x => x.Email).ValidEmail()
        .Build();
}

public static class CustomerRecordExtensions
{
    public static Option Validate(this CustomerRecord record) => CustomerRecord.Validator.Validate(record).ToOptionStatus();
}
