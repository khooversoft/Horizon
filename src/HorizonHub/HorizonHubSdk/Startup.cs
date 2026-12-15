using System;
using System.Collections.Generic;
using System.Text;
using ContractCore.sdk;
using HorizonHubSdk.Application;
using Microsoft.Extensions.DependencyInjection;
using Toolbox;
using Toolbox.Security;
using Toolbox.Store;

namespace HorizonHubSdk;

public static class Startup
{
    public static IServiceCollection AddHorizonHub(this IServiceCollection services, ContractCoreOption contractOption)
    {
        services.AddMemoryCache();
        services.AddSingleton<IAuthAccess, FakeAuthAccess>();

        services.AddFileStore(StoreConfig.ImageStore, s => s.UseCurrent().WithCache().WithNamespace(StoreConfig.ImageStore));
        services.AddContractCore(contractOption);

        return services;
    }
}
