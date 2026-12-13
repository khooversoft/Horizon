using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class CustomerEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<CustomerEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public CustomerEntity(ISqlClient client, ILogger<CustomerEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (CustomerId is null) or update a customer, returns the CustomerId
    /// </summary>
    public async Task<Option<long>> Save(CustomerRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[customer-save]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", record.CustomerId)
            .AddParameter("@Email", record.Email)
            .AddParameter("@FirstName", record.FirstName)
            .AddParameter("@LastName", record.LastName)
            .AddParameter("@Phone", record.Phone)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved customer {record.Email}", $"Failed to save customer {record.Email}");
        return result;
    }

    public Task<Option<CustomerRecord>> Get(long customerId) => Get(customerId, null);

    public Task<Option<CustomerRecord>> Get(string email) => Get(null, email.NotEmpty());

    private async Task<Option<CustomerRecord>> Get(long? customerId, string? email)
    {
        return await _client.Query()
            .SetCommand("[App].[customer-get]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@Email", email)
            .Execute<CustomerRecord>()
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<CustomerRecord>>> List(int offset = 0, int pageSize = 100)
    {
        return await _client.Query()
            .SetCommand("[App].[customer-list]", CommandType.StoredProcedure)
            .AddParameter("@Offset", offset)
            .AddParameter("@PageSize", pageSize)
            .Execute<CustomerRecord>();
    }

    /// <summary>
    /// Delete a customer, the customer's orders are retained as guest orders
    /// </summary>
    public Task<Option> Delete(long customerId) => Delete(customerId, null);

    public Task<Option> Delete(string email) => Delete(null, email.NotEmpty());

    private async Task<Option> Delete(long? customerId, string? email)
    {
        var result = await _client.Query()
            .SetCommand("[App].[customer-delete]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@Email", email)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted customer {customerId?.ToString() ?? email}", $"Failed to delete customer {customerId?.ToString() ?? email}");
        return result.ToOptionStatus();
    }
}
