using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Helpers;
using Aliot.Models;
using Aliot.Services.Devices;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.ViewModels;



public sealed class ConnectionSetupViewModel : ViewModelBase
{
    private readonly Func<IReadOnlyList<CompoundEntry>, CancellationToken, Task> _startAnalysis;
    private readonly ICompoundFactory _compoundFactory;
    
    public CompoundTypeOption[] CompoundTypes { get; } =
        Enum.GetValues<CompoundType>()
            .Select(x => new CompoundTypeOption(
                x,
                x.GetDescription()))
            .ToArray();
    
    

    public ConnectionSetupViewModel(
        Func<IReadOnlyList<CompoundEntry>, CancellationToken, Task> startAnalysis,
        ICompoundFactory compoundFactory,
        IReadOnlyList<CompoundEntry>? initialCompounds = null)
    {
        _startAnalysis = startAnalysis;
        _compoundFactory = compoundFactory;

        this.WhenAnyValue(x => x.FirstServerIp)
            .Subscribe(ip => FirstPartnerIp = ServerAddress.GetPatner(ip) ?? string.Empty);
        this.WhenAnyValue(x => x.SecondServerIp)
            .Subscribe(ip => SecondPartnerIp = ServerAddress.GetPatner(ip) ?? string.Empty);
        
        FirstSelectedCompoundType = CompoundTypes
            .FirstOrDefault(x => x.Value == CompoundType.type7);

        SecondSelectedCompoundType = CompoundTypes
            .FirstOrDefault(x => x.Value == CompoundType.type7);

        if (initialCompounds is { Count: > 0 })
        {
            var first = initialCompounds[0];

            FirstServerIp = first.HeadServer.Ip;
            FirstPartnerIp = first.TailServer.Ip;
            FirstCompoundNumber = first.TrainNumber;

            FirstSelectedCompoundType = CompoundTypes
                .FirstOrDefault(x => x.Value == first.Type);

            if (initialCompounds.Count > 1)
            {
                var second = initialCompounds[1];

                IsCoupling = true;

                SecondServerIp = second.HeadServer.Ip;
                SecondPartnerIp = second.TailServer.Ip;
                SecondCompoundNumber = second.TrainNumber;

                SecondSelectedCompoundType = CompoundTypes
                    .FirstOrDefault(x => x.Value == second.Type);
            }
        }

        StartAnalysisCommand = ReactiveCommand.CreateFromTask(ct => StartAsync(ct));
        StartAnalysisCommand.ThrownExceptions.Subscribe(ex => ErrorMessage = ex.Message);
    }

    [Reactive] public string FirstServerIp { get; set; } = string.Empty;
    [Reactive] public string FirstPartnerIp { get; set; } = string.Empty;
    [Reactive] public bool IsCoupling { get; set; }
    [Reactive] public string SecondServerIp { get; set; } = string.Empty;
    [Reactive] public string SecondPartnerIp { get; set; } = string.Empty;
    [Reactive] public string? ErrorMessage { get; set; }

    [Reactive] public string? FirstCompoundNumber { get; set; } = string.Empty;
    [Reactive] public string? SecondCompoundNumber { get; set; } = string.Empty;
    
    [Reactive] public CompoundTypeOption? FirstSelectedCompoundType { get; set; }
    [Reactive] public CompoundTypeOption? SecondSelectedCompoundType { get; set; }
    public ReactiveCommand<System.Reactive.Unit, System.Reactive.Unit> StartAnalysisCommand { get; }

    private async Task StartAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        var addresses = new List<string> { FirstServerIp, FirstPartnerIp };

        if (IsCoupling)
        {
            addresses.Add(SecondServerIp);
            addresses.Add(SecondPartnerIp);
        }

        for (var index = 0; index < addresses.Count; index++)
        {
            if (!ServerAddress.TryParseIp(addresses[index], out var parsed))
            {
                ErrorMessage = $"Укажите корректный IPv4 адрес в поле {index + 1}.";
                return;
            }

            addresses[index] = parsed.ToString();
        }

        if (addresses.Distinct(StringComparer.OrdinalIgnoreCase).Count() != addresses.Count)
        {
            ErrorMessage = "Адреса должны отличаться друг от друга.";
            return;
        }

        
        var compounds = new List<CompoundEntry>
        {
            _compoundFactory.Create(
                FirstSelectedCompoundType?.Value ?? CompoundType.type6,
                FirstCompoundNumber,
                addresses[0],
                addresses[1])
        };

        if (IsCoupling)
        {
            compounds.Add(
                _compoundFactory.Create(
                    SecondSelectedCompoundType?.Value ?? CompoundType.type6,
                    SecondCompoundNumber,
                    addresses[2],
                    addresses[3]));
        }

        await _startAnalysis(compounds, ct);


        /*
        await _startAnalysis(compounds, ct);*/
    }
}
