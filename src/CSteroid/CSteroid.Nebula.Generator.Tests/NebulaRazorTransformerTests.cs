namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaRazorTransformerTests
    {
        [Fact]
        public void Paused_transformer_is_not_a_public_analyzer_dependency_api()
        {
            Assert.False(typeof(NebulaRazorTransformer).IsPublic);
            Assert.False(typeof(NebulaRazorTransformResult).IsPublic);
        }

        [Fact]
        public void Constant_usage_selects_cached_static_rendering()
        {
            var result = NebulaRazorTransformer.Transform(
                "<NebulaBadge Text=\"New &amp; noteworthy\" Variant=\"NebulaVariant.Info\" Class=\"constant\" />");

            Assert.Equal(1, result.StaticUsageCount);
            Assert.Equal(0, result.InlineUsageCount);
            Assert.Contains("RenderStaticBadge(__builder, 100000", result.Content, StringComparison.Ordinal);
            Assert.Contains("__nebulaGeneratedStatic0 ??=", result.Content, StringComparison.Ordinal);
            Assert.Contains("CreateStaticBadgeMarkup(__NebulaGeneratedProfile", result.Content, StringComparison.Ordinal);
            Assert.Contains("text: \"New & noteworthy\"", result.Content, StringComparison.Ordinal);
            Assert.Contains("variant: NebulaVariant.Info", result.Content, StringComparison.Ordinal);
            Assert.Contains("@class: \"constant\"", result.Content, StringComparison.Ordinal);
            Assert.Contains("private string? __nebulaGeneratedStatic0;", result.Content, StringComparison.Ordinal);
        }

        [Fact]
        public void Dynamic_usage_selects_inline_rendering()
        {
            var result = NebulaRazorTransformer.Transform(
                "<NebulaNavigationLink Href=\"@row.Href\" Text=\"@row.Text\" Variant=\"@row.Variant\" Size=\"NebulaSize.Large\" />");

            Assert.Equal(0, result.StaticUsageCount);
            Assert.Equal(1, result.InlineUsageCount);
            Assert.Contains("RenderNavigationLink(__builder, 100000, __NebulaGeneratedProfile", result.Content, StringComparison.Ordinal);
            Assert.Contains("href: row.Href", result.Content, StringComparison.Ordinal);
            Assert.Contains("text: row.Text", result.Content, StringComparison.Ordinal);
            Assert.Contains("variant: row.Variant", result.Content, StringComparison.Ordinal);
            Assert.Contains("size: NebulaSize.Large", result.Content, StringComparison.Ordinal);
            Assert.DoesNotContain("CreateStaticNavigationLinkMarkup", result.Content, StringComparison.Ordinal);
        }

        [Fact]
        public void Multiple_usages_have_distinct_sequences_and_static_fields()
        {
            var result = NebulaRazorTransformer.Transform(
                "<NebulaBadge Text=\"One\" />\n<NebulaBadge Text=\"Two\" />\n<NebulaBadge Text=\"@Text\" />");

            Assert.Equal(2, result.StaticUsageCount);
            Assert.Equal(1, result.InlineUsageCount);
            Assert.Contains("100000", result.Content, StringComparison.Ordinal);
            Assert.Contains("100001", result.Content, StringComparison.Ordinal);
            Assert.Contains("100002", result.Content, StringComparison.Ordinal);
            Assert.Contains("__nebulaGeneratedStatic0", result.Content, StringComparison.Ordinal);
            Assert.Contains("__nebulaGeneratedStatic1", result.Content, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("<NebulaBadge Text=\"Dynamic\">child</NebulaBadge>")]
        [InlineData("<NebulaBadge @ref=\"Badge\" Text=\"Dynamic\" />")]
        [InlineData("<NebulaBadge Text=\"Dynamic\" Unknown=\"value\" />")]
        [InlineData("<NebulaButton Text=\"Dynamic\" />")]
        [InlineData("@* <NebulaBadge Text=\"Comment\" /> *@")]
        [InlineData("<!-- <NebulaBadge Text=\"Comment\" /> -->")]
        [InlineData("@code { private string Text = \"<NebulaBadge Text=\\\"Code\\\" />\"; }")]
        public void Unsupported_or_ambiguous_usage_stays_a_component(string source)
        {
            var result = NebulaRazorTransformer.Transform(source);

            Assert.False(result.Changed);
            Assert.Equal(source, result.Content);
        }

        [Fact]
        public void Generated_member_name_collision_disables_transformation()
        {
            const string source = "@code { private string? __nebulaGeneratedStatic0; }\n<NebulaBadge Text=\"Fixed\" />";

            var result = NebulaRazorTransformer.Transform(source);

            Assert.False(result.Changed);
            Assert.Equal(source, result.Content);
        }

        [Fact]
        public void Transformation_is_deterministic_and_preserves_the_original_newline_style()
        {
            const string source = "<NebulaBadge Text=\"One\" />\r\n<NebulaBadge Text=\"@Text\" />\r\n";

            var first = NebulaRazorTransformer.Transform(source);
            var second = NebulaRazorTransformer.Transform(source);

            Assert.Equal(first.Content, second.Content);
            Assert.Contains("\r\n@code {\r\n", first.Content, StringComparison.Ordinal);
        }
    }
}
