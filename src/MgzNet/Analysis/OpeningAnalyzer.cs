using MgzNet.Fast;

namespace MgzNet.Analysis;

/// <summary>
/// Classifies each player's opening strategy from the header and the timed
/// action stream. Rules score fuzzy "component" signatures (drush, scouts,
/// towers, fast castle, ...) on intent signals — net unit queues, building
/// foundations with positions, and research clicks — then chain the surviving
/// components chronologically into the community label ("Drush FC",
/// "Scouts into Archers"). Tolerant of mistakes by design: thresholds are
/// ranges, queue cancellations (negative amounts) subtract, and re-clicked
/// age-ups use the final click.
/// </summary>
public static class OpeningAnalyzer
{
    private const double MinComponentConfidence = 0.3;
    private static readonly TimeSpan NoFeudalCap = TimeSpan.FromMinutes(25);
    private static readonly TimeSpan FeudalWindow = TimeSpan.FromMinutes(12);
    private static readonly TimeSpan FastCastleSoftLimit = TimeSpan.FromMinutes(18);
    private static readonly TimeSpan FastImperialLimit = TimeSpan.FromMinutes(32);

    public static IReadOnlyList<PlayerOpening> Analyze(Header header, IEnumerable<AoeAction> actions)
    {
        var players = header.Players
            .Where(p => p.Number > 0) // skip Gaia
            .ToDictionary(p => p.Number, p => new Facts(p));

        foreach (var action in actions)
        {
            if (action.PlayerId is not { } pid || !players.TryGetValue(pid, out var facts))
                continue;
            facts.Observe(action);
        }

        var starts = players.Values.ToDictionary(f => f.Player.Number, f => f.Player.Position);
        return players.Values
            .OrderBy(f => f.Player.Number)
            .Select(f => Classify(f, starts))
            .ToList();
    }

    /// <summary>Per-player intent timeline accumulated from the action stream.</summary>
    private sealed class Facts(Player player)
    {
        public Player Player { get; } = player;

        // tech id -> last research click (re-clicks after a cancel overwrite)
        public Dictionary<int, TimeSpan> Research { get; } = new();

        // unit id -> list of (time, net amount)
        public List<(TimeSpan Time, int UnitId, int Amount)> Queues { get; } = new();

        // building id, time, location
        public List<(TimeSpan Time, int BuildingId, Position? Location)> Builds { get; } = new();

        public void Observe(AoeAction a)
        {
            switch (a.Type)
            {
                case ActionType.Research when a.TechnologyId is { } tech:
                    Research[tech] = a.Time;
                    break;
                case ActionType.Queue or ActionType.DeQueue or ActionType.Multiqueue or ActionType.Make
                    when a.UnitTypeId is { } unit:
                    Queues.Add((a.Time, unit, (int)(a.Amount ?? 1)));
                    break;
                case ActionType.Build when a.BuildingTypeId is { } building:
                    Builds.Add((a.Time, (int)building, a.Location));
                    break;
            }
        }

        public int NetQueued(Func<int, bool> unitMatch, TimeSpan from, TimeSpan to) =>
            Queues.Where(q => q.Time >= from && q.Time < to && unitMatch(q.UnitId)).Sum(q => q.Amount);

        public TimeSpan? FirstQueue(Func<int, bool> unitMatch, TimeSpan from, TimeSpan to) =>
            Queues.Where(q => q.Time >= from && q.Time < to && q.Amount > 0 && unitMatch(q.UnitId))
                .Select(q => (TimeSpan?)q.Time).FirstOrDefault();
    }

    private static PlayerOpening Classify(Facts f, Dictionary<int, Position> starts)
    {
        TimeSpan? feudal = f.Research.TryGetValue(GameIds.FeudalAge, out var ft) ? ft : null;
        TimeSpan? castle = f.Research.TryGetValue(GameIds.CastleAge, out var ct) ? ct : null;
        TimeSpan? imperial = f.Research.TryGetValue(GameIds.ImperialAge, out var it) ? it : null;

        var darkEnd = feudal ?? NoFeudalCap;
        // Units queued while the feudal research is still running are dark-age intent.
        var feudalDone = feudal + GameIds.FeudalResearchTime ?? NoFeudalCap;
        var feudalEnd = Min(castle + GameIds.CastleResearchTime ?? feudalDone + FeudalWindow,
                            feudalDone + FeudalWindow);

        var components = new List<OpeningComponent>();

        // --- Dark age militia: Drush, or M@A when the upgrade follows ---
        var darkMilitia = f.NetQueued(u => u == GameIds.Militia, TimeSpan.Zero, feudalDone);
        var maaResearched = f.Research.TryGetValue(GameIds.ManAtArmsUpgrade, out var maaTime)
                            && maaTime < feudalDone + TimeSpan.FromMinutes(3);
        if (darkMilitia >= 2)
        {
            var time = f.FirstQueue(u => u == GameIds.Militia, TimeSpan.Zero, feudalDone) ?? darkEnd;
            var confidence = Math.Min(1.0, darkMilitia / 3.0);
            components.Add(maaResearched
                ? new OpeningComponent(OpeningType.MenAtArms, time, confidence)
                : new OpeningComponent(OpeningType.Drush, time, confidence));
        }

        // --- Feudal unit rushes ---
        AddUnitRush(components, f, OpeningType.ScoutRush, u => GameIds.ScoutLine.Contains(u), feudalDone, feudalEnd);
        AddUnitRush(components, f, OpeningType.ArcherRush, u => u == GameIds.Archer, feudalDone, feudalEnd);
        AddUnitRush(components, f, OpeningType.SkirmisherRush, u => u == GameIds.Skirmisher, feudalDone, feudalEnd);
        AddUnitRush(components, f, OpeningType.GalleyRush, u => u == GameIds.Galley, feudalDone, feudalEnd);
        AddUnitRush(components, f, OpeningType.FireGalleyRush, u => u == GameIds.FireGalley, feudalDone, feudalEnd);

        // --- Fish boom: sustained fishing-ship production from the dark age ---
        var fishingShips = f.NetQueued(u => u == GameIds.FishingShip, TimeSpan.Zero, feudalEnd);
        if (fishingShips >= 4)
        {
            var fishTime = f.FirstQueue(u => u == GameIds.FishingShip, TimeSpan.Zero, feudalEnd) ?? darkEnd;
            components.Add(new OpeningComponent(
                OpeningType.FishBoom, fishTime, Math.Min(1.0, fishingShips / 6.0)));
        }

        // --- Tower rush: forward feudal towers ---
        var own = f.Player.Position;
        var enemyStarts = starts.Where(kv => kv.Key != f.Player.Number).Select(kv => kv.Value).ToList();
        var forwardTowers = f.Builds
            .Where(b => b.Time >= darkEnd && b.Time < feudalEnd && GameIds.Towers.Contains(b.BuildingId))
            .Where(b => b.Location is { } loc && enemyStarts.Any(e => Dist(loc, e) < Dist(loc, own)))
            .ToList();
        if (forwardTowers.Count >= 2)
        {
            components.Add(new OpeningComponent(
                OpeningType.TowerRush, forwardTowers[0].Time, Math.Min(1.0, forwardTowers.Count / 3.0)));
        }

        // --- Fast castle: castle click with little feudal military ---
        if (castle is { } castleClick)
        {
            var feudalMilitary = f.NetQueued(
                u => u == GameIds.Militia || u == GameIds.Archer || u == GameIds.Skirmisher ||
                     u == GameIds.Spearman || GameIds.ScoutLine.Contains(u),
                feudalDone, castleClick);
            if (feudalMilitary <= 2)
            {
                var confidence = 1.0 - feudalMilitary * 0.25;
                if (castleClick > FastCastleSoftLimit)
                    confidence *= 0.6;
                components.Add(new OpeningComponent(OpeningType.FastCastle, castleClick, confidence));
            }
        }

        // --- Fast imperial (rare) ---
        if (imperial is { } impClick && impClick < FastImperialLimit && castle is { } cc &&
            f.NetQueued(_ => true, cc + GameIds.CastleResearchTime, impClick) <= 8)
        {
            components.Add(new OpeningComponent(OpeningType.FastImperial, impClick, 0.7));
        }

        // Legacy formats (UserPatch/HD) record queue actions without a player id,
        // so unit evidence cannot be attributed; what remains (builds, research)
        // is real but thinner — discount accordingly.
        var evidenceFactor = f.Queues.Count == 0 ? 0.6 : 1.0;

        var kept = components
            .Select(c => c with { Confidence = c.Confidence * evidenceFactor })
            .Where(c => c.Confidence >= MinComponentConfidence)
            .OrderBy(c => c.Time)
            .ToList();

        return new PlayerOpening
        {
            PlayerNumber = f.Player.Number,
            PlayerName = f.Player.NameText,
            CivilizationId = f.Player.CivilizationId,
            Label = BuildLabel(kept),
            Components = kept,
            Confidence = kept.Count == 0 ? 0 : kept.Average(c => c.Confidence),
            FeudalClick = feudal,
            CastleClick = castle,
            ImperialClick = imperial,
        };
    }

    private static void AddUnitRush(
        List<OpeningComponent> components, Facts f, OpeningType type,
        Func<int, bool> unitMatch, TimeSpan from, TimeSpan to)
    {
        var count = f.NetQueued(unitMatch, from, to);
        if (count < 3)
            return;
        var time = f.FirstQueue(unitMatch, from, to) ?? from;
        components.Add(new OpeningComponent(type, time, Math.Min(1.0, count / 4.0)));
    }

    private static string BuildLabel(IReadOnlyList<OpeningComponent> components)
    {
        if (components.Count == 0)
            return "Unknown";
        if (components.Count == 1)
            return SoloName(components[0].Type);

        // Chronological chain: "Drush FC into Archers", "Scouts into Archers", ...
        var names = components.Select(c => c.Type switch
        {
            OpeningType.FastCastle => "FC",
            OpeningType.FastImperial => "Fast Imp",
            var t => ShortName(t),
        });
        return string.Join(" into ", names)
            .Replace(" into FC", " FC"); // "Drush into FC" reads as "Drush FC"
    }

    private static string ShortName(OpeningType type) => type switch
    {
        OpeningType.Drush => "Drush",
        OpeningType.MenAtArms => "M@A",
        OpeningType.ScoutRush => "Scouts",
        OpeningType.ArcherRush => "Archers",
        OpeningType.SkirmisherRush => "Skirms",
        OpeningType.TowerRush => "Towers",
        OpeningType.GalleyRush => "Galleys",
        OpeningType.FireGalleyRush => "Fire Galleys",
        OpeningType.FishBoom => "Fish Boom",
        _ => type.ToString(),
    };

    private static string SoloName(OpeningType type) => type switch
    {
        OpeningType.FastCastle => "Fast Castle",
        OpeningType.FastImperial => "Fast Imperial",
        OpeningType.Drush => "Drush",
        OpeningType.MenAtArms => "M@A Rush",
        OpeningType.ScoutRush => "Scout Rush",
        OpeningType.ArcherRush => "Archer Rush",
        OpeningType.SkirmisherRush => "Skirmisher Rush",
        OpeningType.TowerRush => "Tower Rush",
        OpeningType.GalleyRush => "Galley Rush",
        OpeningType.FireGalleyRush => "Fire Galley Rush",
        OpeningType.FishBoom => "Fish Boom",
        _ => type.ToString(),
    };

    private static double Dist(Position a, Position b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
