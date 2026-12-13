using System;
using System.Collections.Generic;
using System.Text;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record CustomerFavoriteRecord
{
    public long CustomerFavoriteId { get; set; }
    public long CustomerId { get; set; }
    public string ProductKey { get; set; } = null!;

    public static IValidator<CustomerFavoriteRecord> Validator { get; } = new Validator<CustomerFavoriteRecord>()
        .RuleFor(x => x.CustomerId).Must(x => x > 0, x => $"CustomerId {x} must be greater than 0")
        .RuleFor(x => x.ProductKey).NotEmpty()
        .Build();
}


public static class CustomerFavoriteRecordTool
{
    public static Option Validate(this CustomerFavoriteRecord record) => CustomerFavoriteRecord.Validator.Validate(record).ToOptionStatus();
}