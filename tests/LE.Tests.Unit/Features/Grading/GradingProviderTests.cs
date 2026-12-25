using System.Net;
using System.Text;
using System.Text.Json;
using Amazon;
using Amazon.BedrockRuntime;
using Amazon.Runtime;
using Amazon.Textract;
using Anthropic;
using Anthropic.Bedrock;
using Anthropic.Foundry;
using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Features.ControlPlane.Billing;
using LE.Tests.Unit.ControlPlane.Billing;
using LE.Application.Features.Grading.Scoring;
using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Aws;
using LE.Infrastructure.Features.Grading.Models;
using LE.Infrastructure.Features.Intake.Extraction;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using Microsoft.Extensions.Options;

namespace LE.Tests.Unit.Features.Grading;

/// <summary>Provider selection and every vendor adapter against recorded responses. No vendor is called.</summary>
public sealed class GradingProviderTests
{
    [Fact]
    public void AutoPicksTheFirstConfiguredProviderInTheDocumentedOrder()
    {
        Assert.Equal(GradingProvider.Auto, GradingModelRouter.Resolve(new GradingSettings()));
        Assert.Equal(GradingProvider.AnthropicApi, GradingModelRouter.Resolve(new GradingSettings { AnthropicApi = new() { Enabled = true, ApiKey = "k" } }));
        Assert.Equal(GradingProvider.FoundryClaude, GradingModelRouter.Resolve(new GradingSettings
        {
            AnthropicApi = new() { Enabled = true, ApiKey = "k" },
            FoundryClaude = new() { Enabled = true, Resource = "r", ApiKey = "k" }
        }));

        Assert.Equal(GradingProvider.BedrockNova, GradingModelRouter.Resolve(new GradingSettings
        {
            BedrockNova = new() { Enabled = true },
            FoundryClaude = new() { Enabled = true, Resource = "r", ApiKey = "k" }
        }));

        Assert.Equal(GradingProvider.BedrockClaude, GradingModelRouter.Resolve(new GradingSettings
        {
            BedrockClaude = new() { Enabled = true },
            BedrockNova = new() { Enabled = true }
        }));

        Assert.Equal(GradingProvider.Fake, GradingModelRouter.Resolve(new GradingSettings { Provider = "fake" }));
        Assert.Throws<InvalidOperationException>(() => GradingModelRouter.Resolve(new GradingSettings { Provider = "OpenAi" }));
        Assert.Throws<InvalidOperationException>(() => GradingModelRouter.Resolve(new GradingSettings { Provider = "4" }));
    }

    [Fact]
    public void ModelDefaultsComeFromTheProviderUnlessOverridden()
    {
        var settings = new GradingSettings { Provider = "BedrockClaude" };
        Assert.Equal("anthropic.claude-opus-5-5", GradingModelRouter.ModelFor(settings, GradingProvider.BedrockClaude));
        Assert.Equal("us.amazon.nova-2-lite-v1:0", GradingModelRouter.ModelFor(settings, GradingProvider.BedrockNova));
        Assert.Equal("claude-opus-5-5", GradingModelRouter.ModelFor(settings, GradingProvider.AnthropicApi));

        var overridden = new GradingSettings { Provider = "BedrockClaude", Model = "anthropic.claude-sonnet-5-5" };
        Assert.Equal("anthropic.claude-sonnet-5-5", GradingModelRouter.ModelFor(overridden, GradingProvider.BedrockClaude));
        Assert.Equal("claude-opus-5-5", GradingModelRouter.ModelFor(overridden, GradingProvider.FoundryClaude));
    }

    [Fact]
    public async Task AnUnconfiguredSetupFailsFastWithoutRetrying()
    {
        using var unused = new RecordingHandler(_ => Json("{}"));
        var router = Router(new GradingSettings(), unused);
        Assert.Equal("None", router.Provider);
        var exception = await Assert.ThrowsAsync<GradingModelException>(() => router.GradeAsync(Request(), CancellationToken.None));
        Assert.Equal(GradingFailureKind.Configuration, exception.Kind);

        var bedrock = new BedrockClaudeGradingModel(Options(new GradingSettings()), new ClaudeClientFactory());
        Assert.Equal(GradingFailureKind.Configuration,
            (await Assert.ThrowsAsync<GradingModelException>(() => bedrock.GradeAsync(Request(), CancellationToken.None))).Kind);
    }

    [Fact]
    public void ClientFactoryBuildsTheRightClientForEachSurface()
    {
        var factory = new ClaudeClientFactory();
        Assert.IsType<AnthropicClient>(factory.CreateAnthropicApi(new AnthropicApiGradingSettings { ApiKey = "k" }));
        Assert.IsType<AnthropicBedrockMantleClient>(factory.CreateBedrockMantle(new BedrockClaudeGradingSettings { Region = "us-east-1" }));
        Assert.IsType<AnthropicFoundryClient>(factory.CreateFoundry(new FoundryClaudeGradingSettings { Resource = "r", ApiKey = "k" }));
    }

    [Fact]
    public async Task ClaudeSendsImagesStructuredOutputAndEffortAndReadsTheReply()
    {
        using var handler = new RecordingHandler(_ => Json(Message("end_turn", "{\\\"answers\\\":[]}")));
        var settings = ApiSettings();
        var model = new AnthropicApiGradingModel(Options(settings), new FixedClaudeClients(handler));

        var result = await model.GradeAsync(Request(), CancellationToken.None);

        Assert.Equal(GradingModelOutcome.Completed, result.Outcome);
        Assert.Equal("{\"answers\":[]}", result.Json);
        Assert.Equal("msg_01", result.RequestId);
        Assert.Equal(1_234, result.InputTokens);
        Assert.Equal(56, result.OutputTokens);

        using var body = JsonDocument.Parse(handler.Bodies.Single());
        var root = body.RootElement;
        Assert.Equal("claude-opus-5-5", root.GetProperty("model").GetString());
        Assert.Equal(16_000, root.GetProperty("max_tokens").GetInt32());
        Assert.Equal(GradingPrompt.SystemText, root.GetProperty("system").GetString());
        Assert.False(root.TryGetProperty("thinking", out _));
        Assert.Equal("high", root.GetProperty("output_config").GetProperty("effort").GetString());
        var format = root.GetProperty("output_config").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.Equal("object", format.GetProperty("schema").GetProperty("type").GetString());

        var messages = root.GetProperty("messages");
        Assert.Equal(1, messages.GetArrayLength());
        Assert.Equal("user", messages[0].GetProperty("role").GetString());
        var content = messages[0].GetProperty("content").EnumerateArray().ToList();
        Assert.Equal(["text", "text", "image", "text", "image"], content.Select(block => block.GetProperty("type").GetString()));
        Assert.Equal("Page 1", content[1].GetProperty("text").GetString());
        var source = content[2].GetProperty("source");
        Assert.Equal("base64", source.GetProperty("type").GetString());
        Assert.Equal("image/png", source.GetProperty("media_type").GetString());
        Assert.Equal(Convert.ToBase64String([1, 2, 3]), source.GetProperty("data").GetString());
    }

    [Fact]
    public async Task ClaudeRefusalsAndTruncationAreReportedNotParsed()
    {
        var refusal = Message("refusal", "", "\"stop_details\":{\"type\":\"refusal\",\"category\":\"cyber\",\"explanation\":\"Declined.\"},");
        using var refusing = new RecordingHandler(_ => Json(refusal));
        var refused = await new AnthropicApiGradingModel(Options(ApiSettings()), new FixedClaudeClients(refusing)).GradeAsync(Request(), CancellationToken.None);

        Assert.Equal(GradingModelOutcome.Refused, refused.Outcome);
        Assert.Equal("cyber", refused.Detail);
        Assert.Null(refused.Json);

        using var cut = new RecordingHandler(_ => Json(Message("max_tokens", "{\\\"ans")));
        var truncated = await new AnthropicApiGradingModel(Options(ApiSettings()), new FixedClaudeClients(cut)).GradeAsync(Request(), CancellationToken.None);

        Assert.Equal(GradingModelOutcome.Truncated, truncated.Outcome);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, GradingFailureKind.Access)]
    [InlineData(HttpStatusCode.Forbidden, GradingFailureKind.Access)]
    [InlineData(HttpStatusCode.NotFound, GradingFailureKind.Configuration)]
    [InlineData(HttpStatusCode.BadRequest, GradingFailureKind.Configuration)]
    [InlineData(HttpStatusCode.TooManyRequests, GradingFailureKind.Transient)]
    [InlineData(HttpStatusCode.InternalServerError, GradingFailureKind.Transient)]
    public async Task ClaudeErrorsMapToRetryableOrNot(HttpStatusCode status, GradingFailureKind kind)
    {
        using var handler = new RecordingHandler(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent("{\"type\":\"error\",\"error\":{\"type\":\"error\",\"message\":\"no\"}}", Encoding.UTF8, "application/json")
        });

        var model = new AnthropicApiGradingModel(Options(ApiSettings()), new FixedClaudeClients(handler));
        var exception = await Assert.ThrowsAsync<GradingModelException>(() => model.GradeAsync(Request(), CancellationToken.None));

        Assert.Equal(kind, exception.Kind);
    }

    [Fact]
    public async Task NovaForcesTheGradingToolAndReadsItsInput()
    {
        const string reply = """
            {"output":{"message":{"role":"assistant","content":[{"toolUse":{"toolUseId":"tooluse_1","name":"record_grades","input":{"answers":[{"label":"1","confidence":0.9,"chosen_options":["B"]}]}}}]}},
             "stopReason":"tool_use","usage":{"inputTokens":900,"outputTokens":120,"totalTokens":1020},"metrics":{"latencyMs":12}}
            """;

        using var handler = new RecordingHandler(_ => Json(reply, "x-amzn-RequestId", "aws-req-1"));
        var settings = new GradingSettings { Provider = "BedrockNova", BedrockNova = new() { Enabled = true, Region = "us-east-1" } };
        var model = new NovaGradingModel(Options(settings), new FakeAwsClients(handler));

        var result = await model.GradeAsync(Request(), CancellationToken.None);

        Assert.Equal(GradingModelOutcome.Completed, result.Outcome);
        Assert.Equal("aws-req-1", result.RequestId);
        Assert.Equal(900, result.InputTokens);
        Assert.Equal("B", GradingResponseParser.Parse(result.Json).Answers!.Single().ChosenOptions.Single());

        Assert.EndsWith("/model/us.amazon.nova-2-lite-v1%3A0/converse", handler.Uris.Single().AbsolutePath, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(handler.Bodies.Single());
        var root = body.RootElement;
        Assert.Equal(NovaGradingModel.ToolName, root.GetProperty("toolConfig").GetProperty("toolChoice").GetProperty("tool").GetProperty("name").GetString());
        var schema = root.GetProperty("toolConfig").GetProperty("tools")[0].GetProperty("toolSpec").GetProperty("inputSchema").GetProperty("json");
        Assert.Equal("object", schema.GetProperty("type").GetString());
        var content = root.GetProperty("messages")[0].GetProperty("content").EnumerateArray().ToList();
        Assert.Equal("png", content[2].GetProperty("image").GetProperty("format").GetString());
        Assert.Equal(Convert.ToBase64String([1, 2, 3]), content[2].GetProperty("image").GetProperty("source").GetProperty("bytes").GetString());
    }

    [Fact]
    public async Task NovaAccessDeniedFailsFastAndFiltersAreRefusals()
    {
        using var denied = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("{\"message\":\"no access\"}", Encoding.UTF8, "application/json"),
            Headers = { { "x-amzn-ErrorType", "AccessDeniedException" } }
        });

        var settings = new GradingSettings { Provider = "BedrockNova", BedrockNova = new() { Enabled = true } };
        var exception = await Assert.ThrowsAsync<GradingModelException>(() =>
            new NovaGradingModel(Options(settings), new FakeAwsClients(denied)).GradeAsync(Request(), CancellationToken.None));

        Assert.Equal(GradingFailureKind.Access, exception.Kind);

        using var filtered = new RecordingHandler(_ => Json("""{"output":{"message":{"role":"assistant","content":[{"text":"x"}]}},"stopReason":"content_filtered","usage":{"inputTokens":1,"outputTokens":1,"totalTokens":2},"metrics":{"latencyMs":1}}"""));
        var result = await new NovaGradingModel(Options(settings), new FakeAwsClients(filtered)).GradeAsync(Request(), CancellationToken.None);
        Assert.Equal(GradingModelOutcome.Refused, result.Outcome);
    }

    [Fact]
    public async Task TextractReadsEachPageImageAsLinesWithConfidence()
    {
        const string reply = """{"DocumentMetadata":{"Pages":1},"Blocks":[{"BlockType":"PAGE","Id":"p"},{"BlockType":"LINE","Id":"l1","Text":"1 Which structure is LIFO?","Confidence":99.1},{"BlockType":"LINE","Id":"l2","Text":"A stack","Confidence":81.5}]}""";
        using var handler = new RecordingHandler(_ => Json(reply, contentType: "application/x-amz-json-1.1"));
        var intake = Microsoft.Extensions.Options.Options.Create(new IntakeSettings
        {
            Extraction = new IntakeExtractionSettings { AwsTextract = new AwsTextractSettings { Enabled = true, Region = "eu-west-1" } }
        });

        var anchors = new List<ExamAnchorResponse>
        {
            new(Guid.CreateVersion7(), null, "1", "1", "Which structure is LIFO?", "ShortText", true, 0, [])
        };

        var recorder = new RecordingUsageRecorder();
        var input = new ScriptExtractionInput(new byte[] { 9 }, [new ScriptPageContent(1, null, new byte[] { 1, 2, 3 })], anchors);
        var result = await new TextractExtractor(intake, new FakeAwsClients(handler), Meter(recorder)).ExtractAsync(input, CancellationToken.None);

        Assert.Equal("AwsTextract", result.Extractor);
        var answer = Assert.Single(result.Answers);
        Assert.Contains("A stack", answer.Text, StringComparison.Ordinal);
        Assert.InRange(answer.Confidence, 0.81m, 0.992m);
        Assert.Contains("eu-west-1", handler.Uris.Single().Host, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(handler.Bodies.Single());
        Assert.Equal(Convert.ToBase64String([1, 2, 3]), body.RootElement.GetProperty("Document").GetProperty("Bytes").GetString());
        var call = Assert.Single(recorder.Calls);
        Assert.Equal(new UsageCall("AwsTextract", "detect-document-text", "page", 1), call.Call);
        Assert.Equal(1, call.Reading?.Input);
    }

    [Fact]
    public async Task PagesTextractReadBeforeAFailureAreStillRecorded()
    {
        const string reply = """{"DocumentMetadata":{"Pages":1},"Blocks":[]}""";
        var sent = 0;
        using var handler = new RecordingHandler(_ => ++sent < 3
            ? Json(reply, contentType: "application/x-amz-json-1.1")
            : new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("""{"__type":"BadDocumentException","message":"no"}""", Encoding.UTF8, "application/x-amz-json-1.1")
            });

        var intake = Microsoft.Extensions.Options.Options.Create(new IntakeSettings
        {
            Extraction = new IntakeExtractionSettings { AwsTextract = new AwsTextractSettings { Enabled = true, Region = "eu-west-1" } }
        });

        var recorder = new RecordingUsageRecorder();
        var pages = Enumerable.Range(1, 4).Select(number => new ScriptPageContent(number, null, new byte[] { 1 })).ToList();

        await Assert.ThrowsAnyAsync<Exception>(() => new TextractExtractor(intake, new FakeAwsClients(handler), Meter(recorder))
            .ExtractAsync(new ScriptExtractionInput(new byte[] { 9 }, pages, []), CancellationToken.None));

        // Two pages were read and paid for, the third was refused free of charge, and the fourth was never sent.
        Assert.Equal([1L, 1L, 0L], recorder.Calls.Select(call => call.Reading!.Input));
    }

    private static UsageMeter Meter(RecordingUsageRecorder recorder)
    {
        var meter = new UsageMeter(recorder, Microsoft.Extensions.Logging.Abstractions.NullLogger<UsageMeter>.Instance);
        meter.Begin(new UsageSource(Guid.CreateVersion7(), UsageSources.IntakeScript, Guid.CreateVersion7(), Guid.CreateVersion7()));
        return meter;
    }

    private static GradingSettings ApiSettings()
    {
        return new GradingSettings { Provider = "AnthropicApi", AnthropicApi = new() { Enabled = true, ApiKey = "test-key" } };
    }

    private static IOptions<GradingSettings> Options(GradingSettings settings)
    {
        return Microsoft.Extensions.Options.Options.Create(settings);
    }

    private static GradingModelRouter Router(GradingSettings settings, RecordingHandler handler)
    {
        var options = Options(settings);
        var claude = new FixedClaudeClients(handler);
        return new GradingModelRouter(options, new FakeGradingModel(options), new AnthropicApiGradingModel(options, claude),
            new BedrockClaudeGradingModel(options, claude), new NovaGradingModel(options, new FakeAwsClients(handler)),
            new FoundryClaudeGradingModel(options, claude));
    }

    private static GradingModelRequest Request()
    {
        var scheme = GradingTestData.Scheme();
        var targets = GradingTargets.Build(scheme);
        return new GradingModelRequest(GradingPrompt.Build(scheme, targets, 2),
            [new GradingPageImage(2, new byte[] { 4 }, 1, 1), new GradingPageImage(1, new byte[] { 1, 2, 3 }, 1, 1)], targets);
    }

    private static string Message(string stopReason, string text, string extra = "")
    {
        return "{\"id\":\"msg_01\",\"type\":\"message\",\"role\":\"assistant\",\"model\":\"claude-opus-5-5\",\"content\":[{\"type\":\"text\",\"text\":\""
            + text + "\"}],\"stop_reason\":\"" + stopReason + "\",\"stop_sequence\":null," + extra
            + "\"usage\":{\"input_tokens\":1234,\"output_tokens\":56,\"cache_creation_input_tokens\":0,\"cache_read_input_tokens\":0}}";
    }

    private static HttpResponseMessage Json(string body, string? header = null, string? value = null, string contentType = "application/json")
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, contentType) };

        if (header is not null)
        {
            response.Headers.Add(header, value);
        }

        return response;
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        public List<Uri> Uris { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri!);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            return respond(request);
        }
    }

    private sealed class FixedClaudeClients(HttpMessageHandler handler) : IClaudeClientFactory
    {
        public IAnthropicClient CreateAnthropicApi(AnthropicApiGradingSettings settings)
        {
            return Client(settings.ApiKey);
        }

        public IAnthropicClient CreateBedrockMantle(BedrockClaudeGradingSettings settings)
        {
            return Client("bedrock");
        }

        public IAnthropicClient CreateFoundry(FoundryClaudeGradingSettings settings)
        {
            return Client(settings.ApiKey);
        }

        private AnthropicClient Client(string key)
        {
            return new AnthropicClient
            {
                ApiKey = key,
                BaseUrl = "https://api.anthropic.test",
                HttpClient = new HttpClient(handler, disposeHandler: false),
                MaxRetries = 0
            };
        }
    }

    private sealed class FakeAwsClients(HttpMessageHandler handler) : IAwsServiceClientFactory
    {
        public IAmazonBedrockRuntime CreateBedrockRuntime(string region)
        {
            return new AmazonBedrockRuntimeClient(new BasicAWSCredentials("AKIDEXAMPLE", "secret"), new AmazonBedrockRuntimeConfig
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(region),
                HttpClientFactory = new HandlerFactory(handler),
                MaxErrorRetry = 0
            });
        }

        public IAmazonTextract CreateTextract(string region)
        {
            return new AmazonTextractClient(new BasicAWSCredentials("AKIDEXAMPLE", "secret"), new AmazonTextractConfig
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(region),
                HttpClientFactory = new HandlerFactory(handler),
                MaxErrorRetry = 0
            });
        }
    }

    private sealed class HandlerFactory(HttpMessageHandler handler) : HttpClientFactory
    {
        public override HttpClient CreateHttpClient(IClientConfig clientConfig)
        {
            return new HttpClient(handler, disposeHandler: false);
        }

        public override bool UseSDKHttpClientCaching(IClientConfig clientConfig)
        {
            return false;
        }

        public override bool DisposeHttpClientsAfterUse(IClientConfig clientConfig)
        {
            return false;
        }
    }
}
