```

BenchmarkDotNet v0.15.6, Linux Ubuntu 24.04.1 LTS (Noble Numbat)
AMD Ryzen 9 5900X 3.69GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 9.0.111
  [Host]         : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3
  RedisHazelcast : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3

Job=RedisHazelcast  Runtime=.NET 9.0  IterationCount=15  
LaunchCount=1  WarmupCount=5  

```
| Method              | Mean     | Error    | StdDev   | Min      | Max      | Rank | Gen0    | Gen1    | Gen2    | Allocated |
|-------------------- |---------:|---------:|---------:|---------:|---------:|-----:|--------:|--------:|--------:|----------:|
| &#39;Redis SET+GET&#39;     | 716.0 μs | 17.55 μs | 16.42 μs | 688.9 μs | 736.7 μs |    1 |  4.8828 |       - |       - |  83.23 KB |
| &#39;Hazelcast PUT+GET&#39; | 756.2 μs | 32.89 μs | 29.16 μs | 716.3 μs | 797.1 μs |    1 | 79.1016 | 79.1016 | 79.1016 | 433.24 KB |
