using MgzNet.Fast;

namespace MgzNet.Analysis;

/// <summary>
/// Builds a <see cref="MatchSummary"/> from the header and a body-event stream.
/// Pass events parsed with at least <see cref="OperationTypes.Actions"/>;
/// include <see cref="OperationTypes.Syncs"/> to get economy curves (DE).
/// </summary>
public static class MatchSummaryAnalyzer
{
    private const int CastleBuildingId = 82;
    private const int WonderBuildingId = 276;
    private const int CastleCost = 650; // stone
    private const int WonderCost = 3000; // 1000 wood + 1000 gold + 1000 stone
    private static readonly TimeSpan CurveSampleInterval = TimeSpan.FromSeconds(30);

    public static MatchSummary Analyze(Header header, IEnumerable<BodyEvent> events)
    {
        var players = header.Players
            .Where(p => p.Number > 0)
            .ToDictionary(p => p.Number, p => new Acc(p));
        var duration = TimeSpan.Zero;
        PostgameAchievements? achievements = null;

        foreach (var e in events)
        {
            var time = TimeSpan.FromMilliseconds(e.TimeMs);
            if (time > duration)
                duration = time;

            switch (e.Payload)
            {
                case SyncOperation sync:
                    foreach (var (number, stats) in sync.PlayerStats)
                    {
                        if (players.TryGetValue((int)number, out var acc))
                            acc.ObserveSync(time, stats, CurveSampleInterval);
                    }
                    break;

                case ActionOperation action:
                {
                    if (action.Type == ActionType.Postgame && action.Data.Bytes is { } bytes)
                    {
                        try
                        {
                            achievements = PostgameAchievements.Parse(bytes);
                        }
                        catch (MgzParseException)
                        {
                            // leave null: a malformed trailer should not sink the summary
                        }
                        continue;
                    }
                    if (action.Data.PlayerId is { } pid && players.TryGetValue(pid, out var acc))
                        acc.ObserveAction(action, time);
                    break;
                }
            }
        }

        var anyResigned = players.Values.Any(a => a.ResignedAt is not null);
        var summaries = players.Values
            .OrderBy(a => a.Player.Number)
            .Select(a => a.Build(duration, anyResigned, achievements))
            .ToList();

        return new MatchSummary
        {
            Duration = duration,
            Players = summaries,
            Achievements = achievements,
        };
    }

    private sealed class Acc(Player player)
    {
        public Player Player { get; } = player;
        public TimeSpan? ResignedAt { get; private set; }

        private readonly List<TechEvent> _research = [];
        private readonly List<ResourcePoint> _curve = [];
        private int _castles;
        private int _wonders;
        private double _tributeSent;
        private long _actionCount;
        private long? _finalStockpile;
        private TimeSpan? _lastSample;

        public void ObserveSync(TimeSpan time, SyncPlayerStats stats, TimeSpan interval)
        {
            _finalStockpile = stats.TotalRes;
            if (_lastSample is null || time - _lastSample.Value >= interval)
            {
                _curve.Add(new ResourcePoint(time, stats.TotalRes, stats.ObjCount));
                _lastSample = time;
            }
        }

        public void ObserveAction(ActionOperation action, TimeSpan time)
        {
            _actionCount++;
            var d = action.Data;
            switch (action.Type)
            {
                case ActionType.Research when d.TechnologyId is { } tech:
                    _research.Add(new TechEvent(tech, time));
                    break;
                case ActionType.Build when d.BuildingId is { } building:
                    if (building == CastleBuildingId)
                        _castles++;
                    else if (building == WonderBuildingId)
                        _wonders++;
                    break;
                case ActionType.Resign:
                    ResignedAt ??= time;
                    break;
                case ActionType.Tribute when d.Amount is { } amount:
                    _tributeSent += amount;
                    break;
                case ActionType.DeTribute:
                    _tributeSent += (d.Food ?? 0) + (d.Wood ?? 0) + (d.Stone ?? 0) + (d.Gold ?? 0);
                    break;
            }
        }

        public PlayerSummary Build(TimeSpan duration, bool anyResigned, PostgameAchievements? achievements)
        {
            // Distinct techs only: a cancelled-and-restarted research is one tech.
            var research = _research
                .GroupBy(t => t.TechnologyId)
                .Select(g => g.Last())
                .OrderBy(t => t.Time)
                .ToList();
            var knownCost = 0;
            var unknown = 0;
            foreach (var tech in research)
            {
                if (TechCosts.Total.TryGetValue(tech.TechnologyId, out var cost))
                    knownCost += cost;
                else
                    unknown++;
            }

            bool? winner = null;
            var exact = achievements?.Players.FirstOrDefault(p => p.Name == Player.NameText);
            if (exact is not null)
                winner = exact.Victory;
            else if (anyResigned)
                winner = ResignedAt is null;

            return new PlayerSummary
            {
                PlayerNumber = Player.Number,
                PlayerName = Player.NameText,
                CivilizationId = Player.CivilizationId,
                ResignedAt = ResignedAt,
                Winner = winner,
                Research = research,
                TechnologySubScore = knownCost * 0.2,
                UnknownTechCount = unknown,
                SocietySubScore = (_castles * CastleCost + _wonders * WonderCost) * 0.2,
                CastlesFounded = _castles,
                WondersFounded = _wonders,
                TributeSent = _tributeSent,
                EconomyCurve = _curve,
                FinalStockpile = _finalStockpile,
                ActionsPerMinute = duration > TimeSpan.Zero ? _actionCount / duration.TotalMinutes : 0,
            };
        }
    }
}
