```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Mean     | Error     | StdDev   | Median   | Gen0      | Allocated |
|---------------------- |---------:|----------:|---------:|---------:|----------:|----------:|
| NoUntrackedFiles      | 141.1 ms |  51.75 ms |  2.84 ms | 140.5 ms | 1000.0000 |   4.85 MB |
| NoTrackedIgnoredFiles | 170.7 ms | 579.86 ms | 31.78 ms | 152.4 ms | 1000.0000 |   5.76 MB |
