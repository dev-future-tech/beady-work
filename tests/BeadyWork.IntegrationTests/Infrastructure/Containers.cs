using Amazon.S3;
using Amazon.S3.Model;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.PostgreSql;

namespace BeadyWork.IntegrationTests.Infrastructure;

/// <summary>One PostgreSQL and one SeaweedFS shared by all tests. Each test uses its own users.</summary>
public sealed class Containers : IAsyncLifetime
{
    public const string AccessKey = "test-access";
    public const string SecretKey = "test-secret-key";
    public const string Bucket = "photos";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    private readonly IContainer _seaweed = new ContainerBuilder("chrislusf/seaweedfs:4.52")
        .WithEntrypoint("/bin/sh", "-c")
        .WithCommand(
            $$"""
            echo '{"identities":[{"name":"test","credentials":[{"accessKey":"{{AccessKey}}","secretKey":"{{SecretKey}}"}],"actions":["Admin","Read","Write","List","Tagging"]}]}' > /tmp/s3.json
            exec weed server -dir=/data -master.volumeSizeLimitMB=64 -volume.max=20 -filer -s3 -s3.port=8333 -s3.config=/tmp/s3.json
            """)
        .WithPortBinding(8333, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(
            "wget -q -O /dev/null http://127.0.0.1:9333/cluster/status && wget -q -O /dev/null http://127.0.0.1:8888/"))
        .Build();

    public string Database => _postgres.GetConnectionString();

    public string StorageUrl => $"http://{_seaweed.Hostname}:{_seaweed.GetMappedPublicPort(8333)}";

    public AmazonS3Client CreateS3() => new(
        AccessKey, SecretKey, new AmazonS3Config { ServiceURL = StorageUrl, ForcePathStyle = true });

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _seaweed.StartAsync());

        using var s3 = CreateS3();
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await s3.PutBucketAsync(new PutBucketRequest { BucketName = Bucket });
                return;
            }
            catch (Exception) when (attempt < 30)
            {
                await Task.Delay(1000);
            }
        }
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _seaweed.DisposeAsync();
    }
}

[CollectionDefinition("app")]
public sealed class AppCollection : ICollectionFixture<Containers>;
