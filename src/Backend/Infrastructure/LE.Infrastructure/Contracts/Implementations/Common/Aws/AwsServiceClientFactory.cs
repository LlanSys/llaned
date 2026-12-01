using Amazon;
using Amazon.BedrockRuntime;
using Amazon.Textract;

namespace LE.Infrastructure.Contracts.Implementations.Common.Aws;

internal sealed class AwsServiceClientFactory : IAwsServiceClientFactory
{
    public IAmazonBedrockRuntime CreateBedrockRuntime(string region)
    {
        return new AmazonBedrockRuntimeClient(new AmazonBedrockRuntimeConfig
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region),
            Timeout = TimeSpan.FromMinutes(10)
        });
    }

    public IAmazonTextract CreateTextract(string region)
    {
        return new AmazonTextractClient(new AmazonTextractConfig { RegionEndpoint = RegionEndpoint.GetBySystemName(region) });
    }
}
