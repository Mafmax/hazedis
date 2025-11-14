```

BenchmarkDotNet v0.15.6, Linux Ubuntu 24.04.1 LTS (Noble Numbat)
AMD Ryzen 9 5900X 3.69GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 9.0.111
  [Host]         : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3
  RedisHazelcast : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3

Job=RedisHazelcast  Runtime=.NET 9.0  IterationCount=15  
LaunchCount=1  WarmupCount=5  

```
| Method          | PayloadFile          | Mean        | Error       | StdDev      | Min         | Max         | Rank | Gen0     | Gen1     | Gen2     | Allocated |
|---------------- |--------------------- |------------:|------------:|------------:|------------:|------------:|-----:|---------:|---------:|---------:|----------:|
| &#39;Hazelcast GET&#39; | /mnt/(...).json [52] |          NA |          NA |          NA |          NA |          NA |    ? |       NA |       NA |       NA |        NA |
| &#39;Redis GET&#39;     | /mnt/(...).json [52] |    246.1 μs |     9.39 μs |     8.79 μs |    234.2 μs |    264.1 μs |    1 |   0.9766 |        - |        - |   23104 B |
| &#39;Redis GET&#39;     | /mnt/(...).json [34] |    318.5 μs |    13.27 μs |    12.41 μs |    298.1 μs |    335.4 μs |    2 |   4.8828 |   0.4883 |        - |   84544 B |
| &#39;Redis SET&#39;     | /mnt/(...).json [52] |    329.1 μs |    24.87 μs |    22.04 μs |    283.9 μs |    365.8 μs |    2 |        - |        - |        - |     329 B |
| &#39;Hazelcast PUT&#39; | /mnt/(...).json [34] |    385.0 μs |    14.97 μs |    12.50 μs |    361.6 μs |    406.9 μs |    3 |  27.3438 |  27.3438 |  27.3438 |  183199 B |
| &#39;Hazelcast PUT&#39; | /mnt/(...).json [53] |    431.3 μs |    50.27 μs |    44.56 μs |    369.8 μs |    510.5 μs |    3 |  82.0313 |  82.0313 |  82.0313 |  290600 B |
| &#39;Hazelcast GET&#39; | /mnt/(...).json [53] |    438.3 μs |   210.22 μs |   186.36 μs |    229.4 μs |    629.0 μs |    3 |        - |        - |        - |    6800 B |
| &#39;Hazelcast GET&#39; | /mnt/(...).json [34] |    438.5 μs |    22.13 μs |    20.70 μs |    401.4 μs |    482.6 μs |    3 |  51.7578 |  51.7578 |  51.7578 |  260409 B |
| &#39;Redis SET&#39;     | /mnt/(...).json [34] |    445.7 μs |    19.08 μs |    16.92 μs |    420.8 μs |    478.1 μs |    3 |        - |        - |        - |     640 B |
| &#39;Redis GET&#39;     | /mnt/(...).json [53] |    460.2 μs |    25.27 μs |    23.64 μs |    429.6 μs |    509.4 μs |    3 |  43.4570 |  43.4570 |  43.4570 |  137949 B |
| &#39;Redis SET&#39;     | /mnt/(...).json [53] |    539.4 μs |    25.94 μs |    23.00 μs |    514.8 μs |    586.3 μs |    4 |        - |        - |        - |     784 B |
| &#39;Redis GET&#39;     | /mnt/(...).json [52] |    734.0 μs |    63.00 μs |    58.93 μs |    639.6 μs |    825.2 μs |    5 | 141.6016 | 141.6016 | 141.6016 |  577837 B |
| &#39;Hazelcast PUT&#39; | /mnt/(...).json [52] |    908.7 μs |   195.46 μs |   173.27 μs |    713.7 μs |  1,316.3 μs |    5 | 248.0469 | 247.0703 | 247.0703 | 1170463 B |
| &#39;Hazelcast GET&#39; | /mnt/(...).json [52] |  1,131.5 μs |   325.16 μs |   271.53 μs |    240.9 μs |  1,278.3 μs |    6 |        - |        - |        - |    6800 B |
| &#39;Redis SET&#39;     | /mnt/(...).json [52] |  1,340.7 μs |   128.57 μs |   113.98 μs |  1,201.1 μs |  1,592.0 μs |    6 |        - |        - |        - |    2528 B |
| &#39;Hazelcast PUT&#39; | /mnt/(...).json [52] | 51,973.5 μs | 1,621.55 μs | 1,437.46 μs | 49,746.1 μs | 54,792.9 μs |    7 |        - |        - |        - |   60248 B |

Benchmarks with issues:
  CacheBenchmarks.'Hazelcast GET': RedisHazelcast(Runtime=.NET 9.0, IterationCount=15, LaunchCount=1, WarmupCount=5) [PayloadFile=/mnt/(...).json [52]]
