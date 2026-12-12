using System.Data;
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

    public async Task<Option<PaymentRecord>> Save(PaymentRecord record)
    {
        record.NotNull().Validate().ThrowOnError();

        var result = await SqlStoreTool.Run(async () =>
        {
            var list = await _client.Query()
                .SetCommand("[App].[payment-save]", CommandType.StoredProcedure)
                .AddParameter("@PaymentId", record.PaymentId)
                .AddParameter("@OrderId", record.OrderId)
                .AddParameter("@Provider", record.Provider)
                .AddParameter("@ProviderRef", record.ProviderRef)
                .AddParameter("@Status", record.Status)
                .AddParameter("@AmountCents", record.AmountCents)
                .AddParameter("@CurrencyCode", record.CurrencyCode)
                .AddParameter("@JsonData", record.JsonData)
                .Execute<PaymentRecord>();

            return list.ToSingle();
        });

        _storeNotify?.Notify(result, $"Saved payment for order {record.OrderId}", $"Failed to save payment for order {record.OrderId}");
        return result;
    }

    public Task<Option<PaymentRecord>> Get(long paymentId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[payment-get]", CommandType.StoredProcedure)
            .AddParameter("@PaymentId", paymentId)
            .Execute<PaymentRecord>();

        return list.ToSingle();
    });

    public Task<Option<IReadOnlyList<PaymentRecord>>> List(long orderId) => SqlStoreTool.Run(async () =>
    {
        var list = await _client.Query()
            .SetCommand("[App].[payment-list]", CommandType.StoredProcedure)
            .AddParameter("@OrderId", orderId)
            .Execute<PaymentRecord>();

        return list.ToListOption();
    });
}
