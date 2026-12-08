using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Aliot.Services.DB;

public interface IServerDatabaseService
{
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ReadTableAsync(
        string serverIp,
        string tableName,
        CancellationToken cancellationToken = default);
}