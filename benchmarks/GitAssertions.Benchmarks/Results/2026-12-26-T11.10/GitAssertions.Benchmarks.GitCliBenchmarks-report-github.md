```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 22.19 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | Mean      | Error     | StdDev    | Median    | Allocated  |
|---------------------- |---------- |----------:|----------:|----------:|----------:|-----------:|
| OneCallAsync          | FirstCall | 265.01 ms | 26.026 ms | 17.215 ms | 260.20 ms |  186.15 KB |
| EightCallsAtOnceAsync | FirstCall | 382.19 ms | 24.480 ms | 16.192 ms | 381.03 ms | 1412.76 KB |
| OneCallAsync          | WarmedUp  |  63.79 ms |  0.802 ms |  0.750 ms |  63.70 ms |  177.13 KB |
| EightCallsAtOnceAsync | WarmedUp  | 223.28 ms | 18.887 ms | 20.993 ms | 213.42 ms | 1417.97 KB |
