```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 19.72 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-VFJVLI : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Mean     | Error    | StdDev   | Gen0      | Gen1     | Allocated |
|---------------------- |---------:|---------:|---------:|----------:|---------:|----------:|
| NoUntrackedFiles      | 187.5 ms | 27.28 ms | 31.42 ms | 1000.0000 | 333.3333 |   7.73 MB |
| NoTrackedIgnoredFiles | 196.3 ms | 15.63 ms | 16.72 ms | 1000.0000 | 666.6667 |   7.28 MB |
