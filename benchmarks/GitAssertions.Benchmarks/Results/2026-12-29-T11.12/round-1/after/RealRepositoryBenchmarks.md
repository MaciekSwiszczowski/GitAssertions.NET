```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.91 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method | Job       | Repository       | Mean    | Error    | StdDev   | Median  | Gen0      | Gen1      | Gen2      | Allocated |
|------- |---------- |----------------- |--------:|---------:|---------:|--------:|----------:|----------:|----------:|----------:|
| **RunAll** | **FirstCall** | **dotnet-runtime**   | **3.694 s** |  **7.314 s** | **0.4009 s** | **3.630 s** | **7000.0000** | **3000.0000** |         **-** |  **46.73 MB** |
| RunAll | WarmedUp  | dotnet-runtime   | 3.804 s | 17.352 s | 0.9511 s | 3.835 s | 8000.0000 | 4000.0000 | 2000.0000 |  48.06 MB |
| **RunAll** | **FirstCall** | **microsoft-vscode** | **1.947 s** |  **6.949 s** | **0.3809 s** | **2.044 s** | **2000.0000** | **1000.0000** |         **-** |  **16.64 MB** |
| RunAll | WarmedUp  | microsoft-vscode | 1.489 s |  1.476 s | 0.0809 s | 1.476 s | 2000.0000 | 1000.0000 |         - |  16.64 MB |
