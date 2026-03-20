using ETL_OpinionesClientes.Models;

namespace ETL_OpinionesClientes.Extractors;

public interface IExtractor
{
    string NombreFuente { get; }
    Task<IEnumerable<OpinionStaging>> ExtraerAsync(CancellationToken cancellationToken = default);
}