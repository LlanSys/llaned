using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Shared.Notifications.Contracts.Implementations.Services;
using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace LE.Tests.Unit.Infrastructure.Notifications;

/// <summary>Attachments in the form each provider's API documents. Mailpit is covered by the invoice integration tests.</summary>
public sealed class EmailAttachmentTests
{
    private static readonly byte[] File = [1, 2, 3];

    [Theory]
    [InlineData("SendGrid", "type")]
    [InlineData("Resend", "content_type")]
    public async Task AProviderReceivesTheFileInBase64(string provider, string typeName)
    {
        var payload = await SendAsync(provider, [new EmailAttachment("INV-1.pdf", "application/pdf", File)]);

        var attachment = Assert.Single(payload.GetProperty("attachments").EnumerateArray());
        Assert.Equal("INV-1.pdf", attachment.GetProperty("filename").GetString());
        Assert.Equal("application/pdf", attachment.GetProperty(typeName).GetString());
        Assert.Equal(File, attachment.GetProperty("content").GetBytesFromBase64());
    }

    [Fact]
    public async Task AnEmailWithoutFilesIsSentAsBefore()
    {
        var payload = await SendAsync("SendGrid", []);

        Assert.False(payload.TryGetProperty("attachments", out _));
        Assert.Equal("Body", payload.GetProperty("content")[0].GetProperty("value").GetString());
        Assert.Equal("Hi", payload.GetProperty("personalizations")[0].GetProperty("subject").GetString());
    }

    private static async Task<JsonElement> SendAsync(string provider, IReadOnlyList<EmailAttachment> attachments)
    {
        using var handler = new RecordingHandler();
        var clients = Substitute.For<IHttpClientFactory>();
        clients.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://mail.example.test/") });
        var settings = new EmailSettings { Provider = provider, FromAddress = "from@example.test", DisplayName = "Test" };
        settings.SendGrid.ApiKey = "test";
        settings.Resend.ApiKey = "test";
        var service = new EmailDeliveryService(Options.Create(settings), clients, Substitute.For<IHostEnvironment>(), Substitute.For<IServiceProvider>(),
            NullLogger<EmailDeliveryService>.Instance, TimeProvider.System);

        var result = await service.SendEmailAsync(new SendEmailRequest { To = "to@example.test", Subject = "Hi", Body = "Body", Attachments = attachments }, CancellationToken.None);

        Assert.True(result.IsSuccess, result.Message);
        return handler.Payload;
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public JsonElement Payload
        {
            get; private set;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Payload = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "1" }) };
        }
    }
}
