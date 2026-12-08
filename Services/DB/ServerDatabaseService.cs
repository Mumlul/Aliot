using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Services;
using Aliot.Services.DB;
using Microsoft.EntityFrameworkCore;

namespace Aliot.Services.Database;

public sealed class ServerDatabaseService : IServerDatabaseService
{
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ReadTableAsync(
        string serverIp,
        string tableName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(serverIp))
            throw new ArgumentException("Не задан адрес сервера SQL.", nameof(serverIp));

        if (string.IsNullOrWhiteSpace(AppPaths.ServerDbName))
            throw new InvalidOperationException(
                "Укажите имя базы данных в AppPaths.ServerDbName.");

        var tableReference = QuoteTableName(tableName);
        var connectionString = CreateConnectionString(serverIp);
        var options = new DbContextOptionsBuilder<DbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new DbContext(options);
        await context.Database.OpenConnectionAsync(cancellationToken);

        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM {tableReference}";
        command.CommandTimeout = 30;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IReadOnlyDictionary<string, object?>>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(
                reader.FieldCount,
                StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < reader.FieldCount; index++)
                row[reader.GetName(index)] = reader.IsDBNull(index)
                    ? null
                    : reader.GetValue(index);

            rows.Add(row);
        }

        return rows;
    }

    private static string CreateConnectionString(string serverIp)
    {
        var builder = new DbConnectionStringBuilder
        {
            ["Data Source"] = $"{serverIp}",
            ["Initial Catalog"] = AppPaths.ServerDbName,
            ["User ID"] = AppPaths.ServerDbLogin,
            ["Password"] = AppPaths.Password,
            ["Encrypt"] = true,
            ["TrustServerCertificate"] = true,
            ["Connect Timeout"] = 15
        };

        return builder.ConnectionString;
    }

    private static string QuoteTableName(string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Не задано имя таблицы.", nameof(tableName));

        var parts = tableName.Split('.', StringSplitOptions.TrimEntries);
        if (parts.Length is < 1 or > 2 || parts.Any(part =>
                string.IsNullOrWhiteSpace(part) ||
                part.Length > 128 ||
                part.Contains('\0')))
        {
            throw new ArgumentException(
                "Укажите имя таблицы или схемы и таблицы, например dbo.Devices.",
                nameof(tableName));
        }

        return string.Join(".", parts.Select(part =>
            $"[{part.Replace("]", "]]", StringComparison.Ordinal)}]"));
    }
}
