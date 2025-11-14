using System.Linq;
using System.Text;
using System.Security.Cryptography;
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
    var payloads = cliSettings.ResolveTargetFiles()
        .Select(Path.GetFullPath)
        .Distinct()
        .ToList();

    var previewFile = payloads.FirstOrDefault()
        ?? throw new InvalidOperationException("Не указаны входные файлы для бенчмарка.");
    var payloadSample = await PayloadLoader.LoadAsync(previewFile);

    cliSettings.PersistToEnvironment(payloads);

    Console.WriteLine("=== Benchmark configuration ===");
    Console.WriteLine($"Payloads          : {string.Join(", ", payloads)}");
    Console.WriteLine($"Preview size      : {Encoding.UTF8.GetByteCount(payloadSample) / 1024.0:F2} KB ({Path.GetFileName(previewFile)})");
    Console.WriteLine($"Redis endpoint    : {cliSettings.RedisConnection}");
    Console.WriteLine($"Hazelcast cluster : {cliSettings.HazelcastClusterName}");
    Console.WriteLine($"Hazelcast members : {string.Join(", ", cliSettings.HazelcastAddresses)}");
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
    IReadOnlyList<string> AdditionalFilePaths,
    string RedisConnection,
    string RedisKey,
    string HazelcastClusterName,
    IReadOnlyList<string> HazelcastAddresses,
    string HazelcastMapName,
    string HazelcastKey)
{
    private const string FileEnv = "HAZEDIS_BENCH_FILE";
    private const string PayloadsEnv = "HAZEDIS_BENCH_FILES";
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
        var additionalFiles = new List<string>();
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
                case "--files":
                    additionalFiles = ParseFileList(RequireValue(args, ++i, option));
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
            additionalFiles,
            redisConnection,
            redisKey,
            hazelcastCluster,
            hazelcastAddresses,
            hazelcastMap,
            hazelcastKey);
    }

    public IEnumerable<string> ResolveTargetFiles()
    {
        if (AdditionalFilePaths.Count == 0)
        {
            yield return FilePath;
            yield break;
        }

        yield return FilePath;
        foreach (var candidate in AdditionalFilePaths)
        {
            yield return candidate;
        }
    }

    public void PersistToEnvironment(IReadOnlyList<string> payloads)
    {
        if (payloads.Count == 0)
        {
            throw new InvalidOperationException("Список файлов для бенчмарка не должен быть пустым.");
        }

        Environment.SetEnvironmentVariable(FileEnv, payloads[0]);
        Environment.SetEnvironmentVariable(PayloadsEnv, string.Join(";", payloads));
        Environment.SetEnvironmentVariable(RedisEnv, RedisConnection);
        Environment.SetEnvironmentVariable(RedisKeyEnv, RedisKey);
        Environment.SetEnvironmentVariable(HazelcastClusterEnv, HazelcastClusterName);
        Environment.SetEnvironmentVariable(HazelcastAddressesEnv, string.Join(";", HazelcastAddresses));
        Environment.SetEnvironmentVariable(HazelcastMapEnv, HazelcastMapName);
        Environment.SetEnvironmentVariable(HazelcastKeyEnv, HazelcastKey);
    }

    public static BenchmarkSettings FromEnvironment()
    {
        var payloads = ParseFileList(RequireEnv(PayloadsEnv));
        if (payloads.Count == 0)
        {
            throw new InvalidOperationException("Переменная окружения с payload-файлами пуста.");
        }

        var filePath = payloads[0];
        var redisConnection = RequireEnv(RedisEnv);
        var redisKey = RequireEnv(RedisKeyEnv);
        var hazelcastCluster = RequireEnv(HazelcastClusterEnv);
        var hazelcastAddresses = ParseAddresses(RequireEnv(HazelcastAddressesEnv));
        var hazelcastMap = RequireEnv(HazelcastMapEnv);
        var hazelcastKey = RequireEnv(HazelcastKeyEnv);

        return new BenchmarkSettings(
            filePath,
            payloads.Skip(1).ToArray(),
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

    private static List<string> ParseFileList(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var parts = value.Split(AddressSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Distinct().ToList();
    }

    public static IReadOnlyList<string> GetPayloadsFromEnvironment()
    {
        var raw = Environment.GetEnvironmentVariable(PayloadsEnv);
        var list = ParseFileList(raw ?? string.Empty);
        if (list.Count == 0)
        {
            throw new InvalidOperationException("Переменная окружения с payload-файлами не задана или пуста.");
        }

        return list.Select(Path.GetFullPath).ToArray();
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
    private string _redisWriteKey = string.Empty;
    private string _redisReadKey = string.Empty;
    private string _hazelcastWriteKey = string.Empty;
    private string _hazelcastReadKey = string.Empty;
    private string _payloadPath = string.Empty;

    [ParamsSource(nameof(PayloadFiles))]
    public string PayloadFile { get; set; } = string.Empty;

    public static IEnumerable<string> PayloadFiles => BenchmarkSettings.GetPayloadsFromEnvironment();

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _settings = BenchmarkSettings.FromEnvironment();
        _payloadPath = string.IsNullOrWhiteSpace(PayloadFile)
            ? _settings.FilePath
            : PayloadFile;
        _payload = await File.ReadAllTextAsync(_payloadPath, Encoding.UTF8);
        var suffix = DeriveKeySuffix(_payloadPath);

        _redis = await ConnectionMultiplexer.ConnectAsync(_settings.RedisConnection);
        _redisDatabase = _redis.GetDatabase();
        _redisWriteKey = $"{_settings.RedisKey}:{suffix}:write";
        _redisReadKey = $"{_settings.RedisKey}:{suffix}:read";
        await _redisDatabase.StringSetAsync(_redisReadKey, _payload);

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
        _hazelcastWriteKey = $"{_settings.HazelcastKey}:{suffix}:write";
        _hazelcastReadKey = $"{_settings.HazelcastKey}:{suffix}:read";
        await _hazelcastMap.SetAsync(_hazelcastReadKey, _payload);
    }

    [Benchmark(Description = "Redis SET")]
    public Task RedisWriteAsync() => _redisDatabase!.StringSetAsync(_redisWriteKey, _payload);

    [Benchmark(Description = "Redis GET")]
    public Task RedisReadAsync() => _redisDatabase!.StringGetAsync(_redisReadKey);

    [Benchmark(Description = "Hazelcast PUT")]
    public Task HazelcastWriteAsync() => _hazelcastMap!.SetAsync(_hazelcastWriteKey, _payload);

    [Benchmark(Description = "Hazelcast GET")]
    public Task HazelcastReadAsync() => _hazelcastMap!.GetAsync(_hazelcastReadKey);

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

    private static string DeriveKeySuffix(string path)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(path));
        return Convert.ToHexString(hash, 0, 8);
    }
}
