using Amazon.BedrockRuntime;
using Amazon.Textract;

namespace LE.Infrastructure.Contracts.Implementations.Common.Aws;

/// <summary>
/// Creates AWS service clients for a region with the default credential chain (an IAM role when deployed on AWS, or
/// the standard AWS environment variables locally). Tests substitute clients that talk to a fake HTTP handler.
/// </summary>
internal interface IAwsServiceClientFactory
{
    IAmazonBedrockRuntime CreateBedrockRuntime(string region);

    IAmazonTextract CreateTextract(string region);
}
