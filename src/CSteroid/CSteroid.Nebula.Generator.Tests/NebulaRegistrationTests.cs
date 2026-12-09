using CSteroid.Nebula;
using Microsoft.Extensions.DependencyInjection;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaRegistrationTests
    {
        [Fact]
        public void Registration_executes_options_once_and_resolves_the_selected_profile()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties("Tailwind", "4"),
                out var diagnostics,
                SelectionEvidence("Tailwind", "4"),
                """
                using System;
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static int ConfigureCalls;
                    public static IServiceProvider Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula(options => { ConfigureCalls++; options.Css.UseTailwind(); });
                        return services.BuildServiceProvider();
                    }
                }
                """));
            Assert.Empty(diagnostics);

            using var provider = (ServiceProvider)Invoke(assembly, "Register")!;
            var profile = provider.GetRequiredService<INebulaProfile>();

            Assert.Equal(1, assembly.GetType("Host")!.GetField("ConfigureCalls")!.GetValue(null));
            Assert.Equal(NebulaFramework.Tailwind, profile.Framework);
            Assert.Equal("_content/CSteroid.Nebula/css/nebula.tailwind4.css", profile.StylesheetPath);
        }

        [Fact]
        public void Parameterless_registration_resolves_the_selected_profile()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties("Tailwind", "4"),
                out var diagnostics,
                SelectionEvidence("Tailwind", "4"),
                """
                using System;
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static IServiceProvider Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula();
                        return services.BuildServiceProvider();
                    }
                }
                """));
            Assert.Empty(diagnostics);

            using var provider = (ServiceProvider)Invoke(assembly, "Register")!;
            var profile = provider.GetRequiredService<INebulaProfile>();

            Assert.Equal(NebulaFramework.Tailwind, profile.Framework);
            Assert.Equal("_content/CSteroid.Nebula/css/nebula.tailwind4.css", profile.StylesheetPath);
        }

        [Fact]
        public void Repeating_the_parameterless_registration_adds_no_second_profile()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static int Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula();
                        services.AddNebula();
                        var count = 0;
                        foreach (var descriptor in services)
                        {
                            if (descriptor.ServiceType == typeof(INebulaProfile)) count++;
                        }
                        return count;
                    }
                }
                """));
            Assert.Empty(diagnostics);

            Assert.Equal(1, Invoke(assembly, "Register"));
        }

        [Fact]
        public void A_manual_registration_conflicts_with_the_parameterless_registration()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using System;
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register()
                    {
                        var services = new ServiceCollection();
                        services.AddSingleton<INebulaProfile>(_ => throw new InvalidOperationException("The factory must not run."));
                        services.AddNebula();
                    }
                }
                """));
            Assert.Empty(diagnostics);

            var exception = Assert.Throws<InvalidOperationException>(() => Invoke(assembly, "Register"));
            Assert.Contains("conflicts", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Repeating_the_same_registration_adds_no_second_profile()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static int ConfigureCalls;
                    public static int Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula(options => { ConfigureCalls++; options.Css.UsePlain(); });
                        services.AddNebula(options => { ConfigureCalls++; options.Css.UsePlain(); });
                        var count = 0;
                        foreach (var descriptor in services)
                        {
                            if (descriptor.ServiceType == typeof(INebulaProfile)) count++;
                        }
                        return count;
                    }
                }
                """));
            Assert.Empty(diagnostics);

            Assert.Equal(1, Invoke(assembly, "Register"));
            Assert.Equal(2, assembly.GetType("Host")!.GetField("ConfigureCalls")!.GetValue(null));
        }

        [Fact]
        public void A_fluent_generated_mismatch_fails_registration()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula(options => options.Css.UseBootstrap());
                    }
                }
                """));
            Assert.Empty(diagnostics);

            Assert.Throws<InvalidOperationException>(() => Invoke(assembly, "Register"));
        }

        [Fact]
        public void A_missing_final_family_fails_registration()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register()
                    {
                        var services = new ServiceCollection();
                        services.AddNebula(options => { });
                    }
                }
                """));
            Assert.Empty(diagnostics);

            Assert.Throws<InvalidOperationException>(() => Invoke(assembly, "Register"));
        }

        [Fact]
        public void A_preexisting_manual_registration_is_rejected_without_running_its_factory()
        {
            var assembly = EmitAndLoad(RunGenerator(
                HostProperties(),
                out var diagnostics,
                """
                using System;
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register()
                    {
                        var services = new ServiceCollection();
                        services.AddSingleton<INebulaProfile>(_ => throw new InvalidOperationException("The factory must not run."));
                        services.AddNebula(options => options.Css.UsePlain());
                    }
                }
                """));
            Assert.Empty(diagnostics);

            var exception = Assert.Throws<InvalidOperationException>(() => Invoke(assembly, "Register"));
            Assert.Contains("conflicts", exception.Message, StringComparison.Ordinal);
        }
    }
}
