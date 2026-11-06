using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Novolis.Avalonia.Agent;
using Novolis.Avalonia.GraphicalProfile;
using Microsoft.Extensions.DependencyInjection;

namespace VoiceStudio;

public class App : Application
{
    public const string AgentEndpoint = "novolis-avalonia-agent-voice";

    static AgentHost? s_agentHost;

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        GraphicalProfile.Install(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = Program.ApplicationHost.Services.GetRequiredService<MainWindow>();
            if (AgentHost.IsEnabledByEnvironment())
                s_agentHost = AgentHost.Attach(desktop.MainWindow, AgentEndpoint);
        }

        base.OnFrameworkInitializationCompleted();
    }
}

