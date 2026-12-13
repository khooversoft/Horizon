using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class CustomerFavoriteEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<CustomerFavoriteEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public CustomerFavoriteEntity(ISqlClient client, ILogger<CustomerFavoriteEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Add a product to a customer's favorites, returns the new CustomerFavoriteId (NotFound if the favorite already exists)
    /// </summary>
    public async Task<Option<long>> Save(CustomerFavoriteRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[customerFavorite-save]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", record.CustomerId)
            .AddParameter("@ProductKey", record.ProductKey)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved customer favorite {record.CustomerId}-{record.ProductKey}", $"Failed to save customer favorite {record.CustomerId}-{record.ProductKey}");
        return result;
    }

    public async Task<Option<CustomerFavoriteRecord>> Get(long customerId, string productKey)
    {
        productKey.NotEmpty();

        return await _client.Query()
            .SetCommand("[App].[customerFavorite-get]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@ProductKey", productKey)
            .Execute<CustomerFavoriteRecord>()
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<CustomerFavoriteRecord>>> List(long customerId, int offset = 0, int pageSize = 100)
    {
        return await _client.Query()
            .SetCommand("[App].[customerFavorite-list]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@Offset", offset)
            .AddParameter("@PageSize", pageSize)
            .Execute<CustomerFavoriteRecord>();
    }

    /// <summary>
    /// Remove a product from a customer's favorites, OK even if the favorite does not exist
    /// </summary>
    public async Task<Option> Delete(long customerId, string productKey)
    {
        productKey.NotEmpty();

        var result = await _client.Query()
            .SetCommand("[App].[customerFavorite-delete]", CommandType.StoredProcedure)
            .AddParameter("@CustomerId", customerId)
            .AddParameter("@ProductKey", productKey)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted customer favorite {customerId}-{productKey}", $"Failed to delete customer favorite {customerId}-{productKey}");
        return result.ToOptionStatus();
    }
}
