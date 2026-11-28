using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EquipmentBorrowing.Desktop.ViewModels;
using EquipmentBorrowing.Desktop.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EquipmentBorrowing.Desktop;

public partial class App : Avalonia.Application
{
    private IServiceProvider? _serviceProvider;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            var configuredBaseUrl = configuration["Api:BaseUrl"] ?? "http://localhost:5080/";
            if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var baseAddress))
            {
                throw new InvalidOperationException("Api:BaseUrl must be an absolute HTTP or HTTPS URL.");
            }

            if (baseAddress.Scheme is not ("http" or "https"))
            {
                throw new InvalidOperationException("Api:BaseUrl must use HTTP or HTTPS.");
            }

            if (!baseAddress.AbsoluteUri.EndsWith("/", StringComparison.Ordinal))
            {
                baseAddress = new Uri(baseAddress.AbsoluteUri + "/", UriKind.Absolute);
            }

            services.AddSingleton(new HttpClient { BaseAddress = baseAddress });
            services.AddSingleton<EquipmentBorrowingApiClient>();
            services.AddSingleton<MainViewModel>();

            _serviceProvider = services.BuildServiceProvider();
            var viewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            var window = new Views.MainWindow { DataContext = viewModel };
            window.Opened += async (_, _) => await viewModel.InitializeAsync();
            desktop.MainWindow = window;
            desktop.Exit += (_, _) => (_serviceProvider as IDisposable)?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
