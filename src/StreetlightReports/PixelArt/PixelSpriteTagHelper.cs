using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StreetlightReports.PixelArt;

/// <summary>
/// Draws a sprite as inline SVG: <c>&lt;pixel-sprite name="lamp-out" scale="3" /&gt;</c>.
/// </summary>
/// <remarks>
/// A tag helper is ASP.NET Core's version of a Blade component: a C# class that turns a
/// custom tag into HTML on the server. Inline SVG (rather than an &lt;img&gt;) lets the
/// stylesheet reach inside the picture, which is how the flicker animation works.
/// </remarks>
[HtmlTargetElement("pixel-sprite", TagStructure = TagStructure.WithoutEndTag)]
public sealed class PixelSpriteTagHelper : TagHelper
{
    /// <summary>Which sprite to draw, for example "lamp-out".</summary>
    public string Name { get; set; } = "";

    /// <summary>How many screen pixels each art pixel takes up.</summary>
    public int Scale { get; set; } = 3;

    /// <summary>
    /// A text alternative for screen readers. Leave it out when the picture is decorative,
    /// for example when a visible label next to it already says the same thing.
    /// </summary>
    public string? Label { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!SpriteLibrary.All.TryGetValue(Name, out var sprite))
        {
            throw new InvalidOperationException($"There is no sprite called '{Name}'.");
        }

        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("xmlns", "http://www.w3.org/2000/svg");
        output.Attributes.SetAttribute("viewBox", $"0 0 {sprite.Width} {sprite.Height}");
        output.Attributes.SetAttribute("width", sprite.Width * Scale);
        output.Attributes.SetAttribute("height", sprite.Height * Scale);
        output.Attributes.SetAttribute("shape-rendering", "crispEdges");
        output.AddClass("sprite", HtmlEncoder.Default);
        output.AddClass($"sprite--{sprite.Name}", HtmlEncoder.Default);

        if (string.IsNullOrWhiteSpace(Label))
        {
            output.Attributes.SetAttribute("aria-hidden", "true");
            output.Attributes.SetAttribute("focusable", "false");
        }
        else
        {
            output.Attributes.SetAttribute("role", "img");
            output.Attributes.SetAttribute("aria-label", Label);
        }

        output.Content.SetHtmlContent(sprite.Markup);
    }
}
