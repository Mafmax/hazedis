using System.Linq;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Running;
using Hazelcast;
using Hazelcast.DistributedObjects;
using StackExchange.Redis;

try
{
    var cliSettings = BenchmarkSettings.FromArgs(args);
    var settings = cliSettings with { FilePath = Path.GetFullPath(cliSettings.FilePath) };
    var payloadSample = await PayloadLoader.LoadAsync(settings.FilePath);
    settings.PersistToEnvironment();

    Console.WriteLine("=== Benchmark configuration ===");
    Console.WriteLine($"Payload path      : {settings.FilePath}");
    Console.WriteLine($"Payload size      : {Encoding.UTF8.GetByteCount(payloadSample) / 1024.0:F2} KB");
    Console.WriteLine($"Redis endpoint    : {settings.RedisConnection}");
    Console.WriteLine($"Hazelcast cluster : {settings.HazelcastClusterName}");
    Console.WriteLine($"Hazelcast members : {string.Join(", ", settings.HazelcastAddresses)}");
    Console.WriteLine();

    var config = BenchmarkConfigFactory.Create();
    BenchmarkRunner.Run<CacheBenchmarks>(config);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Бенчмарк завершился с ошибкой:");
    Console.Error.WriteLine(ex);
    return 1;
}

internal static class BenchmarkConfigFactory
{
    public static IConfig Create()
    {
        var job = Job.ShortRun
            .WithRuntime(CoreRuntime.Core90)
            .WithWarmupCount(5)
            .WithIterationCount(15)
            .WithId("RedisHazelcast");

        return ManualConfig
            .Create(DefaultConfig.Instance)
            .AddJob(job)
            .AddColumn(RankColumn.Arabic, StatisticColumn.Mean, StatisticColumn.Min, StatisticColumn.Max, StatisticColumn.StdDev)
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddExporter(MarkdownExporter.GitHub, HtmlExporter.Default, JsonExporter.Full)
            .AddLogger(ConsoleLogger.Default)
            .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.FastestToSlowest))
            .WithOptions(ConfigOptions.DisableOptimizationsValidator);
    }
}

internal sealed record BenchmarkSettings(
    string FilePath,
    string RedisConnection,
    string RedisKey,
    string HazelcastClusterName,
    IReadOnlyList<string> HazelcastAddresses,
    string HazelcastMapName,
    string HazelcastKey)
{
    private const string FileEnv = "HAZEDIS_BENCH_FILE";
    private const string RedisEnv = "HAZEDIS_BENCH_REDIS";
    private const string RedisKeyEnv = "HAZEDIS_BENCH_REDIS_KEY";
    private const string HazelcastClusterEnv = "HAZEDIS_BENCH_HZ_CLUSTER";
    private const string HazelcastAddressesEnv = "HAZEDIS_BENCH_HZ_ADDRS";
    private const string HazelcastMapEnv = "HAZEDIS_BENCH_HZ_MAP";
    private const string HazelcastKeyEnv = "HAZEDIS_BENCH_HZ_KEY";
    private static readonly char[] AddressSeparators = [',', ';'];

    public static BenchmarkSettings FromArgs(string[] args)
    {
        var filePath = "load.json";
        var redisConnection = "localhost:6379";
        var redisKey = "hazedis:payload";
        var hazelcastCluster = "hazedis-cluster";
        var hazelcastAddresses = new List<string> { "localhost:5701" };
        var hazelcastMap = "hazedis-map";
        var hazelcastKey = "payload";

        for (var i = 0; i < args.Length; i++)
        {
            var option = args[i];
            switch (option)
            {
                case "--file":
                case "-f":
                    filePath = RequireValue(args, ++i, option);
                    break;
                case "--redis":
                    redisConnection = RequireValue(args, ++i, option);
                    break;
                case "--redis-key":
                    redisKey = RequireValue(args, ++i, option);
                    break;
                case "--hazelcast-cluster":
                    hazelcastCluster = RequireValue(args, ++i, option);
                    break;
                case "--hazelcast-addresses":
                    hazelcastAddresses = ParseAddresses(RequireValue(args, ++i, option));
                    break;
                case "--hazelcast-map":
                    hazelcastMap = RequireValue(args, ++i, option);
                    break;
                case "--hazelcast-key":
                    hazelcastKey = RequireValue(args, ++i, option);
                    break;
                default:
                    throw new ArgumentException($"Неизвестный аргумент: {option}");
            }
        }

        return new BenchmarkSettings(
            filePath,
            redisConnection,
            redisKey,
            hazelcastCluster,
            hazelcastAddresses,
            hazelcastMap,
            hazelcastKey);
    }

    public void PersistToEnvironment()
    {
        Environment.SetEnvironmentVariable(FileEnv, FilePath);
        Environment.SetEnvironmentVariable(RedisEnv, RedisConnection);
        Environment.SetEnvironmentVariable(RedisKeyEnv, RedisKey);
        Environment.SetEnvironmentVariable(HazelcastClusterEnv, HazelcastClusterName);
        Environment.SetEnvironmentVariable(HazelcastAddressesEnv, string.Join(";", HazelcastAddresses));
        Environment.SetEnvironmentVariable(HazelcastMapEnv, HazelcastMapName);
        Environment.SetEnvironmentVariable(HazelcastKeyEnv, HazelcastKey);
    }

    public static BenchmarkSettings FromEnvironment()
    {
        var filePath = RequireEnv(FileEnv);
        var redisConnection = RequireEnv(RedisEnv);
        var redisKey = RequireEnv(RedisKeyEnv);
        var hazelcastCluster = RequireEnv(HazelcastClusterEnv);
        var hazelcastAddresses = ParseAddresses(RequireEnv(HazelcastAddressesEnv));
        var hazelcastMap = RequireEnv(HazelcastMapEnv);
        var hazelcastKey = RequireEnv(HazelcastKeyEnv);

        return new BenchmarkSettings(
            filePath,
            redisConnection,
            redisKey,
            hazelcastCluster,
            hazelcastAddresses,
            hazelcastMap,
            hazelcastKey);
    }

    private static string RequireValue(IReadOnlyList<string> args, int index, string option)
    {
        if (index >= args.Count)
        {
            throw new ArgumentException($"Для опции {option} требуется значение.");
        }

        return args[index];
    }

    private static List<string> ParseAddresses(string value)
    {
        var parts = value.Split(AddressSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            throw new ArgumentException("Не указаны адреса Hazelcast.");
        }

        return parts.ToList();
    }

    private static string RequireEnv(string key)
    {
        var value = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Не задана переменная окружения {key}")
            : value;
    }
}

internal static class PayloadLoader
{
    public static async Task<string> LoadAsync(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Файл {path} не найден.");
        }

        var content = await File.ReadAllTextAsync(path, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidDataException("Файл не должен быть пустым.");
        }

        return content;
    }
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class CacheBenchmarks
{
    private ConnectionMultiplexer? _redis;
    private IDatabase? _redisDatabase;
    private IHazelcastClient? _hazelcastClient;
    private IHMap<string, string>? _hazelcastMap;
    private BenchmarkSettings _settings = null!;
    private string _payload = string.Empty;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _settings = BenchmarkSettings.FromEnvironment();
        _payload = await File.ReadAllTextAsync(_settings.FilePath, Encoding.UTF8);

        _redis = await ConnectionMultiplexer.ConnectAsync(_settings.RedisConnection);
        _redisDatabase = _redis.GetDatabase();

        var optionsBuilder = new HazelcastOptionsBuilder()
            .With(o =>
            {
                o.ClusterName = _settings.HazelcastClusterName;
                o.Networking.Addresses.Clear();
                foreach (var address in _settings.HazelcastAddresses)
                {
                    o.Networking.Addresses.Add(address);
                }
            });

        _hazelcastClient = await HazelcastClientFactory.StartNewClientAsync(optionsBuilder.Build());
        _hazelcastMap = await _hazelcastClient.GetMapAsync<string, string>(_settings.HazelcastMapName);
    }

    [Benchmark(Description = "Redis SET+GET")]
    public async Task RedisWriteReadAsync()
    {
        await _redisDatabase!.StringSetAsync(_settings!.RedisKey, _payload);
        await _redisDatabase.StringGetAsync(_settings.RedisKey);
    }

    [Benchmark(Description = "Hazelcast PUT+GET")]
    public async Task HazelcastWriteReadAsync()
    {
        await _hazelcastMap!.SetAsync(_settings!.HazelcastKey, _payload);
        await _hazelcastMap.GetAsync(_settings.HazelcastKey);
    }

    [GlobalCleanup]
    public async Task CleanupAsync()
    {
        if (_hazelcastMap is not null)
        {
            await _hazelcastMap.DestroyAsync();
        }

        if (_hazelcastClient is not null)
        {
            await _hazelcastClient.DisposeAsync();
        }

        if (_redis is not null)
        {
            await _redis.DisposeAsync();
        }
    }
}
