using CSteroid.Nebula.Generator;
using Microsoft.CodeAnalysis;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaDetectorTests
    {
        private static readonly NebulaExplicitConfiguration Auto = new(string.Empty, string.Empty, string.Empty);

        [Fact]
        public void Empty_evidence_selects_plain_with_an_info_diagnostic()
        {
            var result = Detect();

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal(NebulaDetectionConfidence.None, result.Confidence);
            Assert.Equal("NEB001", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Info, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void A_versioned_bootstrap_cdn_reference_selects_bootstrap_five()
        {
            var result = Detect(Auto, Host(
                "<link rel=\"stylesheet\" href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css\">"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal("5.3.3", result.Version);
            Assert.Equal(NebulaDetectionConfidence.SingleMarker, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void A_versioned_local_stylesheet_is_detected_from_its_path()
        {
            var result = Detect(Auto, new EvidenceFile("wwwroot/bootstrap-5.3.8.min.css", string.Empty));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal("5.3.8", result.Version);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void An_unversioned_filename_cannot_select_an_adapter()
        {
            var result = Detect(Auto, Host("<link rel=\"stylesheet\" href=\"bootstrap.min.css\">"));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal("NEB003", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Warning, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void Package_and_filename_evidence_corroborate_each_other()
        {
            var result = Detect(
                Auto,
                Host("<link rel=\"stylesheet\" href=\"css/bootstrap.min.css\">"),
                new EvidenceFile("package.json", "{\"dependencies\":{\"bootstrap\":\"^5.3.3\"}}"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal("5", result.Version);
            Assert.Equal(NebulaDetectionConfidence.Corroborated, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void A_css_banner_can_supply_the_version()
        {
            var result = Detect(Auto, new EvidenceFile(
                "wwwroot/app.css",
                "/*! Bootstrap v5.3.8 | MIT License */"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal("5.3.8", result.Version);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Libman_and_filename_evidence_corroborate_each_other()
        {
            var result = Detect(
                Auto,
                Host("<link rel=\"stylesheet\" href=\"lib/bootstrap.min.css\">"),
                new EvidenceFile("libman.json", "{\"libraries\":[{\"library\":\"bootstrap@5.3.3\"}]}"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal(NebulaDetectionConfidence.Corroborated, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Tailwind_import_and_package_evidence_select_tailwind_four()
        {
            var result = Detect(
                Auto,
                new EvidenceFile("app.css", "@import \"tailwindcss\";"),
                new EvidenceFile("package.json", "{\"devDependencies\":{\"tailwindcss\":\"4.1.4\"}}"));

            Assert.Equal(NebulaFrameworkKind.Tailwind, result.Family);
            Assert.Equal("4.1.4", result.Version);
            Assert.Equal(NebulaDetectionConfidence.Corroborated, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Tailwind_theme_identifies_major_four_without_a_version()
        {
            var result = Detect(Auto, new EvidenceFile("app.css", "@theme { --color-primary: blue; }"));

            Assert.Equal(NebulaFrameworkKind.Tailwind, result.Family);
            Assert.Equal("4", result.Version);
            Assert.Equal(NebulaDetectionConfidence.SingleMarker, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void A_tailwind_bundler_plugin_is_supported_major_four_evidence()
        {
            var result = Detect(Auto, new EvidenceFile(
                "vite.config.js",
                "import tailwindcss from '@tailwindcss/vite';"));

            Assert.Equal(NebulaFrameworkKind.Tailwind, result.Family);
            Assert.Equal("4", result.Version);
            Assert.Empty(result.Diagnostics);
        }

        [Theory]
        [InlineData("Components/App.razor", "<link href=\"https://cdn.jsdelivr.net/npm/bulma@1.0.4/css/bulma.min.css\">")]
        [InlineData("Components/App.razor", "<link href=\"https://cdnjs.cloudflare.com/ajax/libs/bulma/1.0.4/css/bulma.css\">")]
        [InlineData("wwwroot/bulma-1.0.4.min.css", "")]
        [InlineData("wwwroot/app.css", "/*! bulma.io v1.0.4 | MIT License */")]
        public void Bulma_versioned_stylesheet_markers_select_major_one(string path, string content)
        {
            var result = Detect(Auto, new EvidenceFile(path, content));

            Assert.Equal(NebulaFrameworkKind.Bulma, result.Family);
            Assert.Equal("1.0.4", result.Version);
            Assert.Empty(result.Diagnostics);
        }

        [Theory]
        [InlineData("package.json", "{\"dependencies\":{\"bulma\":\"^1.0.4\"}}")]
        [InlineData("libman.json", "{\"libraries\":[{\"library\":\"bulma@1.0.4\"}]}")]
        public void Bulma_package_metadata_corroborates_an_unversioned_stylesheet(string path, string content)
        {
            var result = Detect(
                Auto,
                Host("<link rel=\"stylesheet\" href=\"css/bulma.min.css\">"),
                new EvidenceFile(path, content));

            Assert.Equal(NebulaFrameworkKind.Bulma, result.Family);
            Assert.Equal(NebulaDetectionConfidence.Corroborated, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Theory]
        [InlineData("app.css", "@tailwind base;")]
        [InlineData("wwwroot/index.html", "<script src=\"https://cdn.tailwindcss.com\"></script>")]
        [InlineData("package.json", "{\"dependencies\":{\"bootstrap\":\"4.6.2\"}}")]
        public void Unsupported_versions_fall_back_to_plain_with_a_warning(string path, string content)
        {
            var result = Detect(Auto, new EvidenceFile(path, content));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal("NEB003", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Warning, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void Conflicting_supported_families_never_guess()
        {
            var result = Detect(
                Auto,
                new EvidenceFile("app.css", "@import \"tailwindcss\";"),
                new EvidenceFile("package.json", "{\"dependencies\":{\"bootstrap\":\"5.3.3\"}}"));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            var diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("NEB002", diagnostic.Id);
            Assert.Contains("app.css", diagnostic.GetMessage());
            Assert.Contains("package.json", diagnostic.GetMessage());
        }

        [Fact]
        public void Explicit_plain_wins_without_stylesheet_evidence()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Plain", string.Empty, string.Empty),
                new EvidenceFile("app.css", "@import \"tailwindcss\";"));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal(NebulaDetectionConfidence.Explicit, result.Confidence);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Explicit_plain_accepts_the_legacy_zero_version()
        {
            var result = Detect(new NebulaExplicitConfiguration("Plain", "0", string.Empty));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Explicit_non_plain_selection_requires_a_stylesheet()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Bootstrap", "5", string.Empty),
                new EvidenceFile("package.json", "{\"dependencies\":{\"bootstrap\":\"5.3.3\"}}"));

            Assert.Null(result.Family);
            Assert.Equal("NEB004", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Error, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void Explicit_selection_conflicting_with_another_family_fails()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Bootstrap", "5", string.Empty),
                new EvidenceFile("app.css", "@import \"tailwindcss\";"));

            Assert.Null(result.Family);
            Assert.Equal("NEB004", Assert.Single(result.Diagnostics).Id);
        }

        [Fact]
        public void Explicit_selection_conflicting_with_another_major_fails()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Bootstrap", "5", string.Empty),
                Host("<link href=\"https://cdn.jsdelivr.net/npm/bootstrap@4.6.2/dist/css/bootstrap.min.css\">"));

            Assert.Null(result.Family);
            Assert.Equal("NEB004", Assert.Single(result.Diagnostics).Id);
        }

        [Theory]
        [InlineData("Unknown", "")]
        [InlineData("Plain", "1")]
        [InlineData("Bootstrap", "4")]
        [InlineData("Tailwind", "not-a-version")]
        [InlineData("Bulma", "0")]
        [InlineData("", "5")]
        public void Invalid_explicit_configuration_never_falls_back(string framework, string version)
        {
            var result = Detect(new NebulaExplicitConfiguration(framework, version, string.Empty));

            Assert.Null(result.Family);
            Assert.Equal("NEB004", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Error, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void An_explicit_full_version_mismatch_warns_but_keeps_the_explicit_selection()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Bootstrap", "5.3.2", string.Empty),
                Host("<link href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css\">"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Equal("5.3.2", result.Version);
            Assert.Equal("NEB005", Assert.Single(result.Diagnostics).Id);
            Assert.Equal(DiagnosticSeverity.Warning, result.Diagnostics[0].Severity);
        }

        [Fact]
        public void An_explicit_matching_full_version_has_no_diagnostic()
        {
            var result = Detect(
                new NebulaExplicitConfiguration("Bootstrap", "5.3.3", string.Empty),
                Host("<link href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css\">"));

            Assert.Equal(NebulaFrameworkKind.Bootstrap, result.Family);
            Assert.Empty(result.Diagnostics);
        }

        [Fact]
        public void Detection_is_deterministic_across_input_order_and_duplicate_paths()
        {
            var host = Host("<link href=\"css/bootstrap.min.css\">");
            var package = new EvidenceFile("package.json", "{\"dependencies\":{\"bootstrap\":\"5.3.3\"}}");

            var first = Detect(Auto, host, package, host);
            var second = Detect(Auto, package, host, host);

            Assert.Equal(first, second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.Equal("5.3.3", first.Version);
        }

        [Fact]
        public void Results_with_different_diagnostics_are_not_value_equal()
        {
            var empty = Detect();
            var insufficient = Detect(Auto, Host("<link href=\"bootstrap.min.css\">"));

            Assert.NotEqual(empty, insufficient);
        }

        [Theory]
        [InlineData("../App.razor", "<link href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css\">")]
        [InlineData("Components/App.razor", "<!-- <link href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css\"> -->")]
        [InlineData("app.css", "/* @import \"tailwindcss\"; */")]
        public void Ignored_or_outside_project_evidence_does_not_select_a_framework(string path, string content)
        {
            var result = Detect(Auto, new EvidenceFile(path, content));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal("NEB001", Assert.Single(result.Diagnostics).Id);
        }

        [Fact]
        public void Oversized_evidence_is_bounded_and_does_not_guess()
        {
            var result = Detect(Auto, new EvidenceFile("app.css", new string(' ', 2 * 1024 * 1024 + 1)));

            Assert.Equal(NebulaFrameworkKind.Plain, result.Family);
            Assert.Equal("NEB003", Assert.Single(result.Diagnostics).Id);
        }

        private static EvidenceFile Host(string content) => new("Components/App.razor", content);

        private static NebulaDetectionResult Detect(
            NebulaExplicitConfiguration configuration,
            params EvidenceFile[] evidence) =>
            NebulaDetector.Detect(configuration, evidence);

        private static NebulaDetectionResult Detect(params EvidenceFile[] evidence) => Detect(Auto, evidence);
    }
}
