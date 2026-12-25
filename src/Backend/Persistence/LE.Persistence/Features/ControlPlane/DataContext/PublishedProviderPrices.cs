using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;

namespace LE.Persistence.Features.ControlPlane.DataContext;

/// <summary>
/// The providers' published prices, seeded into every deployment. Never edit one that has been released: recorded costs
/// point to it. Add a row with a later start date instead.
/// </summary>
public static class PublishedProviderPrices
{
    private const string AwsBedrock = "AWS price list, AmazonBedrock us-east-1, published 2026-12-23";
    private const string AwsTextract = "AWS price list, AmazonTextract us-east-1, first million pages a month, published 2026-11-18";
    private const string AzureRead = "Azure Retail Prices API, S0 Read Pages, first million pages a month, read 2026-12-25";
    private const string Claude = "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25";
    private const string ClaudeGlobal = Claude + ". Global endpoint; regional endpoints cost 10% more. Check against the AWS bill";
    private const string ClaudeRegional = Claude + ". Regional endpoint: global price plus 10%";

    public static IReadOnlyList<ProviderPrice> All { get; } =
    [
        Tokens(0x111, "AnthropicApi", "claude-opus-5-5", 4m, 20m, Claude),
        Tokens(0x112, "AnthropicApi", "claude-sonnet-5-5", 2m, 10m, Claude),
        Tokens(0x113, "FoundryClaude", "claude-opus-5-5", 4m, 20m, Claude),
        Tokens(0x114, "FoundryClaude", "claude-sonnet-5-5", 2m, 10m, Claude),
        Tokens(0x115, "BedrockClaude", "anthropic.claude-opus-5-5", 4m, 20m, ClaudeGlobal),
        Tokens(0x116, "BedrockClaude", "anthropic.claude-sonnet-5-5", 2m, 10m, ClaudeGlobal),
        Tokens(0x117, "BedrockClaude", "us.anthropic.claude-opus-5-5", 4.4m, 22m, ClaudeRegional),
        Tokens(0x118, "BedrockClaude", "us.anthropic.claude-sonnet-5-5", 2.2m, 11m, ClaudeRegional),
        Tokens(0x119, "BedrockClaude", "eu.anthropic.claude-opus-5-5", 4.4m, 22m, ClaudeRegional),
        Tokens(0x11a, "BedrockClaude", "eu.anthropic.claude-sonnet-5-5", 2.2m, 11m, ClaudeRegional),
        Tokens(0x11b, "BedrockNova", "amazon.nova-2-lite-v1", 0.33m, 2.75m, AwsBedrock),
        Tokens(0x11c, "BedrockNova", "global.amazon.nova-2-lite-v1", 0.30m, 2.50m, AwsBedrock),
        Pages(0x11d, "AwsTextract", "detect-document-text", 1.50m, AwsTextract),
        Pages(0x11e, "AzureDocumentIntelligence", "prebuilt-read", 1.50m, AzureRead)
    ];

    private static ProviderPrice Tokens(int id, string provider, string model, decimal input, decimal output, string source)
    {
        return Price(id, provider, model, UsageUnits.Token, input, output, 1_000_000, source);
    }

    private static ProviderPrice Pages(int id, string provider, string model, decimal price, string source)
    {
        return Price(id, provider, model, UsageUnits.Page, price, 0m, 1_000, source);
    }

    private static ProviderPrice Price(int id, string provider, string model, string unit, decimal input, decimal output, int per, string source)
    {
        return new ProviderPrice
        {
            Id = Guid.Parse($"0194f700-0000-7000-8000-{id:x12}"),
            Provider = provider,
            Model = model,
            Unit = unit,
            InputPrice = input,
            OutputPrice = output,
            PerQuantity = per,
            Currency = "USD",
            EffectiveFrom = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            Source = source
        };
    }
}
