using Automate.NET.Binding;
using Automate.NET.Core;
using Automate.NET.Runtime;
using Automate.NET.Standard;
using Automate.NET.Standard.DateTime;
using Automate.NET.Standard.Http;
using Automate.NET.Standard.Text;
using Automate.NET.Syntax;
using Automate.NET.Tooling;
using Microsoft.Extensions.DependencyInjection;

namespace Automate.NET.Hosting;

public sealed class AutomateOptions
{
    public IList<ILanguageModule> Modules { get; } = StandardModules.Create().ToList();
    public ISet<string>? AllowedCapabilities
    {
        get; set;
    }
    public ICapabilityPolicy? CapabilityPolicy
    {
        get; set;
    }
    public Action<ValueResolverRegistry>? ConfigureResolvers
    {
        get; set;
    }
    public Action<ValueConversionRegistry>? ConfigureConverters
    {
        get; set;
    }
    public Action<PredicateRegistry>? ConfigurePredicates
    {
        get; set;
    }
    public Action<OperatorEvaluatorRegistry>? ConfigureOperatorEvaluators
    {
        get; set;
    }
    public Action<ExecutionPolicy>? ConfigureExecution
    {
        get; set;
    }
    public IExecutionObserver? ExecutionObserver
    {
        get; set;
    }
}

public static class AutomateHostingExtensions
{
    public static IServiceCollection AddAutomate(this IServiceCollection services, AutomateOptions? options = null)
    {
        options ??= new AutomateOptions();
        ILanguageModule[] modules = options.Modules.ToArray();
        IReadOnlyList<LanguageDiagnostic> moduleDiagnostics = ModuleGraphValidator.Validate(modules);
        if (moduleDiagnostics.Any(x => x.Severity == LanguageDiagnosticSeverity.Error))
            throw new LanguageCompilationException(moduleDiagnostics);

        services.AddSingleton(options);
        services.AddSingleton(modules);
        services.AddSingleton<LanguageCompiler>();
        services.AddSingleton(sp => sp.GetRequiredService<LanguageCompiler>().Build(modules: modules));
        services.AddSingleton(sp => sp.GetRequiredService<LanguageBuildResult>().ThrowIfFailed());
        services.AddSingleton<LanguageIntrospectionService>();
        services.AddSingleton<AutomateLanguageService>();
        services.AddSingleton(sp => { var registry = new ValueResolverRegistry(); options.ConfigureResolvers?.Invoke(registry); return registry; });
        services.AddSingleton(sp => { var registry = new ValueConversionRegistry(); options.ConfigureConverters?.Invoke(registry); return registry; });
        services.AddSingleton(sp => { var registry = new PredicateRegistry(); options.ConfigurePredicates?.Invoke(registry); return registry; });
        services.AddSingleton(sp => { var registry = new OperatorEvaluatorRegistry(); options.ConfigureOperatorEvaluators?.Invoke(registry); return registry; });
        services.AddSingleton(sp => { var policy = new ExecutionPolicy(); options.ConfigureExecution?.Invoke(policy); policy.Validate(); return policy; });
        services.AddSingleton<IExecutionObserver>(_ => options.ExecutionObserver ?? NullExecutionObserver.Instance);
        services.AddSingleton<ICapabilityPolicy>(_ => options.CapabilityPolicy ?? (options.AllowedCapabilities is null ? new AllowAllCapabilityPolicy() : new CapabilitySetPolicy(options.AllowedCapabilities)));
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(new HttpClient());
        services.AddSingleton<IOutputWriter, ConsoleOutputWriter>();
        services.AddSingleton<IEmailSender, MissingEmailSender>();
        services.AddSingleton<AutomateLexer>();
        services.AddSingleton<AutomateFormatter>();
        services.AddSingleton<ExecutionPlanner>();
        services.AddTransient(sp => new AutomateParser(sp.GetRequiredService<LanguageSnapshot>(), sp.GetRequiredService<AutomateLexer>()));
        services.AddTransient(sp => new SemanticBinder(sp.GetRequiredService<LanguageSnapshot>(), sp.GetRequiredService<ValueResolverRegistry>(), sp.GetRequiredService<ValueConversionRegistry>(), sp.GetRequiredService<PredicateRegistry>(), sp));
        services.AddTransient(sp => new BoundExecutor(sp.GetRequiredService<ValueConversionRegistry>(), sp.GetRequiredService<PredicateRegistry>(), sp.GetRequiredService<ICapabilityPolicy>(), sp, sp.GetRequiredService<ExecutionPolicy>(), sp.GetRequiredService<OperatorEvaluatorRegistry>(), sp.GetRequiredService<IExecutionObserver>()));
        services.AddSingleton<OperationExecutor>();
        services.AddTransient<AutomateEngine>();
        services.AddTransient<AutomateDocumentService>();
        return services;
    }
}

public static class AutomateHost
{
    public static ServiceProvider Create(AutomateOptions? options = null, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddAutomate(options);
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }
}

public sealed class ConsoleOutputWriter : IOutputWriter
{
    public ValueTask WriteLineAsync(string text, CancellationToken cancellationToken = default)
    {
        Console.WriteLine(text);
        return ValueTask.CompletedTask;
    }
}

public sealed class MissingEmailSender : IEmailSender
{
    public ValueTask SendAsync(string to, string message, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("No IEmailSender is registered. Configure one in the host before using SEND.");
}
