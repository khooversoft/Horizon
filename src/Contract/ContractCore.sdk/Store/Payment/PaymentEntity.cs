using System.Data;
using ContractCore.sdk.Application;
using Microsoft.Extensions.Logging;
using Toolbox.Data;
using Toolbox.Security;
using Toolbox.Tools;
using Toolbox.Types;

namespace ContractCore.sdk;

public class PaymentEntity
{
    private readonly ISqlClient _client;
    private readonly ILogger<PaymentEntity> _logger;
    private readonly IAuthAccess? _authAccess;
    private readonly IStoreNotify? _storeNotify;

    public PaymentEntity(ISqlClient client, ILogger<PaymentEntity> logger, IAuthAccess? authAccess = null, IStoreNotify? storeNotify = null)
    {
        _client = client.NotNull();
        _logger = logger.NotNull();

        _authAccess = authAccess;
        _storeNotify = storeNotify;
    }

    /// <summary>
    /// Create (PaymentId is null) or update a payment for an order, returns the PaymentId
    /// </summary>
    public async Task<Option<long>> Save(PaymentRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await _client.Query()
            .SetCommand("[App].[payment-save]", CommandType.StoredProcedure)
            .AddParameter("@PaymentId", record.PaymentId)
            .AddParameter("@OrderId", record.OrderId)
            .AddParameter("@Provider", record.Provider)
            .AddParameter("@ProviderRef", record.ProviderRef)
            .AddParameter("@Status", record.Status)
            .AddParameter("@AmountCents", record.AmountCents)
            .AddParameter("@CurrencyCode", record.CurrencyCode)
            .AddParameter("@JsonData", record.JsonData)
            .ExecuteSingle<IdReturnRecord, long>(x => x.Id);

        _storeNotify?.Notify(result, $"Saved payment for order {record.OrderId}", $"Failed to save payment for order {record.OrderId}");
        return result;
    }

    public async Task<Option<PaymentRecord>> Get(long paymentId)
    {
        return await _client.Query()
            .SetCommand("[App].[payment-get]", CommandType.StoredProcedure)
            .AddParameter("@PaymentId", paymentId)
            .Execute<PaymentRecord>()
            .ToSingleAsync();
    }

    public async Task<Option<IReadOnlyList<PaymentRecord>>> List(long orderId)
    {
        return await _client.Query()
            .SetCommand("[App].[payment-list]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .Execute<PaymentRecord>();
    }

    public async Task<Option> Delete(long paymentId)
    {
        var result = await _client.Query()
            .SetCommand("[App].[payment-delete]", CommandType.StoredProcedure)
            .AddParameter("@PaymentId", paymentId)
            .ExecuteNonQuery();

        _storeNotify?.Notify(result, $"Deleted payment {paymentId}", $"Failed to delete payment {paymentId}");
        return result.ToOptionStatus();
    }
}
