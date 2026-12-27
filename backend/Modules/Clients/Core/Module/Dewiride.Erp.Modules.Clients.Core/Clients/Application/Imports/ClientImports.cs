using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;

// Every row is checked by the rules of a client added by hand, then its GSTIN against the rows before it and against the
// clients the company has. A row that keeps every rule and has the GSTIN of such a client is left out rather than refused, so a
// file may hold clients the company has beside new ones.
internal sealed class ClientImports(CoreDbContext context, IIndianStates states, ICountries countries, TimeProvider timeProvider)
{
    public async Task<ClientImportCheck> CheckAsync(IReadOnlyList<NewClient> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var places = await KnownPlaces.ReadAsync(states, countries, IndianStandardTime.Today(timeProvider), cancellationToken).ConfigureAwait(false);
        var problems = new List<ClientImportProblem>();
        var candidates = new List<(int Row, Client Client)>();
        var firstRows = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var row = 0; row < rows.Count; row++)
        {
            var read = Read(rows[row], places);
            if (read.IsFailure)
            {
                problems.AddRange(read.Error!.Fields.SelectMany(field => field.Value.Select(message => new ClientImportProblem(row, field.Key, message))));
                continue;
            }

            var client = read.Value;
            if (client.Gstin is { } gstin && !firstRows.TryAdd(gstin, row))
            {
                problems.Add(new ClientImportProblem(row, nameof(Client.Gstin), $"Row {firstRows[gstin] + 1} of the import has this GSTIN already."));
                continue;
            }

            candidates.Add((row, client));
        }

        var holders = await HoldersOfAsync([.. firstRows.Keys], cancellationToken).ConfigureAwait(false);
        var added = new List<Client>();
        var known = new List<KnownClient>();
        foreach (var (row, client) in candidates)
        {
            if (client.Gstin is { } gstin && holders.TryGetValue(gstin, out var legalName))
            {
                known.Add(new KnownClient(row, legalName));
            }
            else
            {
                added.Add(client);
            }
        }

        return new ClientImportCheck(added, known, problems);
    }

    private static Result<Client> Read(NewClient row, KnownPlaces places)
    {
        var profile = ClientProfile.From(row.Details.ToEntry());
        if (profile.IsFailure)
        {
            return profile.Error!;
        }

        return places.Refuse(profile.Value) is { } refusal ? refusal : row.Create(profile.Value);
    }

    private async Task<Dictionary<string, string>> HoldersOfAsync(List<string> gstins, CancellationToken cancellationToken) =>
        await context.Clients
            .AsNoTracking()
            .Where(c => gstins.Contains(c.Gstin!))
            .Select(c => new { c.Gstin, c.LegalName })
            .ToDictionaryAsync(c => c.Gstin!, c => c.LegalName, StringComparer.Ordinal, cancellationToken)
            .ConfigureAwait(false);
}
