using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DiagramComparer.Core.Models;

namespace DiagramComparer.Tests;

public sealed class ApiIntegrationTests(ApiIntegrationFixture fixture) : IClassFixture<ApiIntegrationFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task CompareEndpoint_ShouldPersistHistoryEntry()
    {
        await fixture.ResetDatabaseAsync();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/compare",
            new
            {
                left = new
                {
                    diagramId = "v1",
                    nodes = new[]
                    {
                        new { id = "api", type = "service", label = "API" }
                    },
                    edges = Array.Empty<object>()
                },
                right = new
                {
                    diagramId = "v2",
                    nodes = new[]
                    {
                        new { id = "api", type = "service", label = "API Gateway" }
                    },
                    edges = Array.Empty<object>()
                }
            });

        response.EnsureSuccessStatusCode();

        var comparison = await response.Content.ReadFromJsonAsync<DiagramComparisonResult>(JsonOptions);
        Assert.NotNull(comparison);
        Assert.Single(comparison.ModifiedNodes);
        Assert.Equal(DiagramComparer.Core.Models.MatchType.ExactId, comparison.MatchedNodes.Single().MatchType);

        var history = await fixture.Client.GetFromJsonAsync<IReadOnlyCollection<OperationHistorySummary>>(
            "/api/history?limit=10&operationType=Compare",
            JsonOptions);

        Assert.NotNull(history);
        var entry = Assert.Single(history);
        Assert.Equal(OperationHistoryType.Compare, entry.OperationType);
        Assert.Contains("Similarity 0.50", entry.Summary);

        var detail = await fixture.Client.GetFromJsonAsync<OperationHistoryEntry>(
            $"/api/history/{entry.Id}",
            JsonOptions);

        Assert.NotNull(detail);
        Assert.Contains("\"diagramId\":\"v1\"", detail.RequestJson);
        Assert.Contains("\"similarityScore\":0.5", detail.ResponseJson);
    }

    [Fact]
    public async Task MergeResolveEndpoint_ShouldPersistResolutionHistoryEntry()
    {
        await fixture.ResetDatabaseAsync();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/merge/resolve",
            new
            {
                @base = new
                {
                    diagramId = "base",
                    nodes = new[]
                    {
                        new
                        {
                            id = "api",
                            type = "service",
                            label = "API",
                            properties = new Dictionary<string, string?> { ["protocol"] = "http" }
                        }
                    },
                    edges = Array.Empty<object>()
                },
                left = new
                {
                    diagramId = "left",
                    nodes = new[]
                    {
                        new
                        {
                            id = "api",
                            type = "service",
                            label = "API Gateway",
                            properties = new Dictionary<string, string?> { ["protocol"] = "grpc" }
                        }
                    },
                    edges = Array.Empty<object>()
                },
                right = new
                {
                    diagramId = "right",
                    nodes = new[]
                    {
                        new
                        {
                            id = "api",
                            type = "service",
                            label = "Public API",
                            properties = new Dictionary<string, string?> { ["protocol"] = "https" }
                        }
                    },
                    edges = Array.Empty<object>()
                },
                nodeChoices = new object[]
                {
                    new { elementKey = "node:id:api", propertyName = "label", strategy = "KeepLeft" },
                    new { elementKey = "node:id:api", propertyName = "properties.protocol", strategy = "KeepRight" }
                },
                edgeChoices = Array.Empty<object>()
            });

        response.EnsureSuccessStatusCode();

        var resolution = await response.Content.ReadFromJsonAsync<DiagramMergeResolutionResult>(JsonOptions);
        Assert.NotNull(resolution);
        Assert.True(resolution.IsFullyResolved);
        Assert.Equal("API Gateway", resolution.ResolvedDiagram.Nodes.Single().Label);
        Assert.Equal("https", resolution.ResolvedDiagram.Nodes.Single().Properties["protocol"]);

        var history = await fixture.Client.GetFromJsonAsync<IReadOnlyCollection<OperationHistorySummary>>(
            "/api/history?limit=10&operationType=MergeResolve",
            JsonOptions);

        Assert.NotNull(history);
        var entry = Assert.Single(history);
        Assert.Equal(OperationHistoryType.MergeResolve, entry.OperationType);
        Assert.True(entry.Metrics.IsFullyResolved);
        Assert.Equal(2, entry.Metrics.AppliedNodeResolutions);

        var detail = await fixture.Client.GetFromJsonAsync<OperationHistoryEntry>(
            $"/api/history/{entry.Id}",
            JsonOptions);

        Assert.NotNull(detail);
        Assert.Contains("\"propertyName\":\"label\"", detail.RequestJson);
        Assert.Contains("\"isFullyResolved\":true", detail.ResponseJson);
    }
}

public sealed class ApiIntegrationFixture : IAsyncLifetime
{
    private const string HostUrl = "http://127.0.0.1:5199";
    private readonly StringBuilder _output = new();
    private Process? _process;

    public HttpClient Client { get; } = new() { BaseAddress = new Uri(HostUrl) };

    public string DatabaseName { get; } = $"diagram_comparer_integration_{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        _process = StartApiProcess();
        await WaitUntilHealthyAsync();
        await ResetDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await ResetDatabaseAsync();
        }
        catch
        {
        }

        Client.Dispose();

        if (_process is null)
        {
            return;
        }

        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process.Dispose();
    }

    public async Task ResetDatabaseAsync()
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "mongosh",
                Arguments = $"\"mongodb://localhost:27017/{DatabaseName}\" --quiet --eval \"db.dropDatabase()\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };

        process.Start();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            var error = await process.StandardError.ReadToEndAsync();
            throw new InvalidOperationException($"Failed to reset Mongo test database '{DatabaseName}'. {error}");
        }
    }

    private Process StartApiProcess()
    {
        var apiProjectPath = FindApiProjectPath();
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "/usr/local/share/dotnet/dotnet",
                Arguments = $"run --project \"{apiProjectPath}\" --no-launch-profile --urls {HostUrl}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            },
            EnableRaisingEvents = true
        };

        process.StartInfo.Environment["MongoHistory__ConnectionString"] = "mongodb://localhost:27017";
        process.StartInfo.Environment["MongoHistory__DatabaseName"] = DatabaseName;
        process.StartInfo.Environment["MongoHistory__CollectionName"] = "operation_history";
        process.StartInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (_output)
                {
                    _output.AppendLine(args.Data);
                }
            }
        };

        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (_output)
                {
                    _output.AppendLine(args.Data);
                }
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private async Task WaitUntilHealthyAsync()
    {
        using var healthClient = new HttpClient { BaseAddress = new Uri(HostUrl) };

        for (var attempt = 0; attempt < 60; attempt++)
        {
            if (_process is not null && _process.HasExited)
            {
                throw new InvalidOperationException($"API process exited unexpectedly.{Environment.NewLine}{_output}");
            }

            try
            {
                using var response = await healthClient.GetAsync("/api/history?limit=1");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"Timed out waiting for API integration host to start.{Environment.NewLine}{_output}");
    }

    private static string FindApiProjectPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "DiagramComparer.Api", "DiagramComparer.Api.csproj");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate DiagramComparer.Api.csproj from the integration test output directory.");
    }
}
