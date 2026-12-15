using System.ComponentModel.DataAnnotations.Schema;
using Toolbox.Data;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public record CustomerRecord : IPrimaryKey
{
    public long? IdentityId => CustomerId;
    public string PrimaryKey => Email;

    public long? CustomerId { get; set; }

    //[Model(IsIdentity = true, Editor = ModelEditor.Email, IsRequired = true, Description = "The email address of the customer", HeaderNum = 0)]
    public string Email { get; set; } = null!;

    //[Model(Editor = ModelEditor.Text, HeaderNum = 1, Description = "The first name of the customer")]
    public string? FirstName { get; set; }

    //[Model(Editor = ModelEditor.Text, HeaderNum = 2, Description = "The last name of the customer")]
    public string? LastName { get; set; }

    //[Model(Editor = ModelEditor.Phone, Description = "The phone number of the customer")]
    public string? Phone { get; set; }

    //[Model(Editor = ModelEditor.DisplayOnly, Description = "The date and time when the customer was created")]
    public DateTime CreatedUtc { get; set; }

    //[Model(Editor = ModelEditor.DisplayOnly, Description = "The date and time when the customer was last modified")]
    public DateTime ModifiedUtc { get; set; }

    //[Model(Editor = ModelEditor.DisplayOnly, Description = "The JSON representation of the customer data")]
    public string? JsonData { get; set; }

    public static IValidator<CustomerRecord> Validator { get; } = new Validator<CustomerRecord>()
        .RuleFor(x => x.Email).ValidEmail()
        .Build();
}

public static class CustomerRecordExtensions
{
    public static Option Validate(this CustomerRecord record) => CustomerRecord.Validator.Validate(record).ToOptionStatus();
}
