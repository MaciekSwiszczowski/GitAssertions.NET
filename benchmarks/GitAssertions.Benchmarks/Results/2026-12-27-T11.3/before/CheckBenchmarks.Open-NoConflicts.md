```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 27.97 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method      | Job       | TrackedFiles | Mean      | Error      | StdDev     | Median    | Gen0     | Gen1     | Allocated  |
|------------ |---------- |------------- |----------:|-----------:|-----------:|----------:|---------:|---------:|-----------:|
| **Open**        | **FirstCall** | **200**          | **43.105 ms** | **19.9787 ms** | **13.2147 ms** | **35.041 ms** |        **-** |        **-** |     **3.5 KB** |
| NoConflicts | FirstCall | 200          |  8.546 ms |  1.8753 ms |  1.2404 ms |  8.455 ms |        - |        - |   90.48 KB |
| Open        | WarmedUp  | 200          |  3.605 ms |  0.3457 ms |  0.3699 ms |  3.524 ms |        - |        - |     3.5 KB |
| NoConflicts | WarmedUp  | 200          |  2.528 ms |  0.2765 ms |  0.3184 ms |  2.576 ms |  27.3438 |        - |   90.44 KB |
| **Open**        | **FirstCall** | **10000**        | **24.483 ms** |  **2.8855 ms** |  **1.9086 ms** | **24.053 ms** |        **-** |        **-** |    **3.52 KB** |
| NoConflicts | FirstCall | 10000        | 33.480 ms |  5.3918 ms |  3.5663 ms | 32.527 ms |        - |        - | 4341.16 KB |
| Open        | WarmedUp  | 10000        |  3.584 ms |  0.2872 ms |  0.3193 ms |  3.536 ms |        - |        - |    3.52 KB |
| NoConflicts | WarmedUp  | 10000        | 16.264 ms |  2.1380 ms |  2.4621 ms | 15.617 ms | 734.3750 | 656.2500 | 4341.13 KB |
