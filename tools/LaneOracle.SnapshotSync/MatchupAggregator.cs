using LaneOracle.Core.Snapshots;

namespace LaneOracle.SnapshotSync;

/// <summary>
/// Aggregates chunked pairwise match rows into baseline-adjusted, empirical-Bayes-smoothed deltas (k = 200).
/// </summary>
public static class MatchupAggregator
{
    public const int DefaultShrinkageK = 200;

    public static IReadOnlyList<HeroMatchupEntry> Aggregate(
        IEnumerable<PairwiseMatchRow> rows,
        IReadOnlyDictionary<int, double> baselineWinRates,
        int shrinkageK = DefaultShrinkageK)
    {
        var totals = new Dictionary<(int HeroId, int OtherHeroId, string Relation), (long Matches, long Wins)>();

        foreach (var row in rows)
        {
            if (row.Matches <= 0 || row.HeroId <= 0 || row.OtherHeroId <= 0 || row.HeroId == row.OtherHeroId)
            {
                continue;
            }

            var relation = row.Relation.Equals("vs", StringComparison.OrdinalIgnoreCase) ? "vs"
                : row.Relation.Equals("with", StringComparison.OrdinalIgnoreCase) ? "with"
                : null;

            if (relation is null)
            {
                continue;
            }

            var key = (row.HeroId, row.OtherHeroId, relation);
            if (totals.TryGetValue(key, out var existing))
            {
                totals[key] = (existing.Matches + row.Matches, existing.Wins + row.Wins);
            }
            else
            {
                totals[key] = (row.Matches, row.Wins);
            }
        }

        var byHero = new Dictionary<int, (List<MatchupEdge> Vs, List<MatchupEdge> With)>();

        foreach (var ((heroId, otherHeroId, relation), (matches, wins)) in totals)
        {
            if (!baselineWinRates.TryGetValue(heroId, out var heroWr) ||
                !baselineWinRates.TryGetValue(otherHeroId, out var otherWr))
            {
                continue;
            }

            var actualWr = (wins / (double)matches) * 100.0;
            var expectedWr = relation == "vs"
                ? heroWr + (50.0 - otherWr)
                : heroWr + (otherWr - 50.0);

            var rawDelta = actualWr - expectedWr;
            var smoothedDelta = rawDelta * (matches / (double)(matches + shrinkageK));

            var edge = new MatchupEdge
            {
                OtherHeroId = otherHeroId,
                Matches = matches,
                Wins = wins,
                RawDelta = Math.Round(rawDelta, 2, MidpointRounding.AwayFromZero),
                SmoothedDelta = Math.Round(smoothedDelta, 2, MidpointRounding.AwayFromZero),
            };

            if (!byHero.TryGetValue(heroId, out var lists))
            {
                lists = (new List<MatchupEdge>(), new List<MatchupEdge>());
                byHero[heroId] = lists;
            }

            if (relation == "vs")
            {
                lists.Vs.Add(edge);
            }
            else
            {
                lists.With.Add(edge);
            }
        }

        return byHero
            .OrderBy(pair => pair.Key)
            .Select(pair => new HeroMatchupEntry
            {
                HeroId = pair.Key,
                Vs = pair.Value.Vs.OrderBy(edge => edge.OtherHeroId).ToArray(),
                With = pair.Value.With.OrderBy(edge => edge.OtherHeroId).ToArray(),
            })
            .ToArray();
    }
}
