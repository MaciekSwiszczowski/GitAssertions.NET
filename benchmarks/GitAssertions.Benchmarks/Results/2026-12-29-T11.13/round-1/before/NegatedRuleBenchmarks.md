```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Mean     | Error    | StdDev  | Median   | Gen0      | Allocated |
|---------------------- |---------:|---------:|--------:|---------:|----------:|----------:|
| NoUntrackedFiles      | 140.1 ms |  7.61 ms | 0.42 ms | 140.2 ms | 1000.0000 |   4.85 MB |
| NoTrackedIgnoredFiles | 154.0 ms | 60.86 ms | 3.34 ms | 152.4 ms | 1000.0000 |   5.52 MB |
