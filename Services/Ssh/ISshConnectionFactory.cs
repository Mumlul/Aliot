using System;
using Microsoft.Extensions.DependencyInjection;

namespace Aliot.Services.Ssh;

public interface ISshConnectionFactory
{
    ISshConnectionService Create();
}

public sealed class SshConnectionFactory : ISshConnectionFactory
{
    private readonly IServiceProvider _provider;

    public SshConnectionFactory(IServiceProvider provider) => _provider = provider;

    public ISshConnectionService Create() =>
        ActivatorUtilities.CreateInstance<SshConnectionService>(_provider);

}