using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Aliot.ViewModels;
using Aliot.ViewModels.Pages;
using Aliot.Views.Pages;

namespace Aliot;


[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        return param switch
        {
            ServersViewModel => new ServerPageView(),
            TsnViewModel => new TsnPageView(),
            MonitorsViewModel => new MonitorPageView(),
            KpuViewModel => new KpuPageView(),
            VideoRecordingViewModel => new VideoRecordingPageView(),

            _ => new TextBlock
            {
                Text = $"View не найдена: {param?.GetType().Name}"
            }
        };
    }

    public bool Match(object? data)
    {
        return data is ServersViewModel
            or TsnViewModel
            or MonitorsViewModel
            or KpuViewModel
            or VideoRecordingViewModel;
    }
}

    