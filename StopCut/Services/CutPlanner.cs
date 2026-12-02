using StopCut.Models;
using StopCut.ViewModels;

namespace StopCut.Services;

public sealed class PlanResult
{
    public List<PlannedBar> Bars { get; } = new();

    /// <summary>Parts longer than a full stock bar; they can't be planned.</summary>
    public List<CutItem> Unplaced { get; } = new();
}

/// <summary>
/// Assigns the remaining parts of a cut list to bars. Leftovers of the material are used first,
/// then new stock, placing longest parts first into the bar with the least room that still fits.
/// With <c>stack</c>, pairs of same-size parts are cut from two sticks stacked on top of each
/// other (one cut makes both parts): two leftovers of similar length first, then a leftover on top
/// of a new stick, then two new sticks.
/// A part left without a pair is planned as usual.
/// </summary>
public static class CutPlanner
{
    public static PlanResult Plan(Material material, IEnumerable<Leftover> leftovers, Func<CutItem, bool>? include = null,
        bool stack = false)
    {
        var result = new PlanResult();
        var items = material.Cuts.Where(c => c.Length > 0 && (include?.Invoke(c) ?? true)).ToList();
        var usableStock = material.StockLength - material.TrimCut;

        var stackedBars = new List<PlannedBar>();
        var singleLeftovers = leftovers.ToList();
        if (stack)
        {
            // Leftovers of similar length are paired up and stacked, so pairs use them before new stock.
            var sorted = singleLeftovers.OrderByDescending(l => l.Length).ToList();
            for (var i = 0; i + 1 < sorted.Count; i += 2)
            {
                var (longer, shorter) = (sorted[i], sorted[i + 1]);
                stackedBars.Add(new PlannedBar
                {
                    Material = material, Stack = 2,
                    Source = $"Stack leftovers {shorter.Tag} + {longer.Tag} ({shorter.Length:0.###} + {longer.Length:0.###})",
                    LeftoverId = shorter.Id, LeftoverTag = shorter.Tag, StartLength = shorter.Length,
                    LeftoverId2 = longer.Id, LeftoverTag2 = longer.Tag, StartLength2 = longer.Length,
                    Remaining = shorter.Length - material.TrimCut,
                });
            }

            var pairs = items
                .SelectMany(c => Enumerable.Repeat(c, Math.Max(0, c.Quantity - c.Done) / 2))
                .Where(c => c.Length <= usableStock)
                .OrderByDescending(c => c.Length);
            // Pairs go on stacked leftovers first.
            var deferred = new List<CutItem>();
            foreach (var pair in pairs)
            {
                var bar = stackedBars.Where(b => b.Remaining >= pair.Length).MinBy(b => b.Remaining);
                if (bar is null) { deferred.Add(pair); continue; }
                Place(bar, pair, material);
            }

            // Leftover pairs that got no parts go back to being used one at a time.
            stackedBars.RemoveAll(b => b.Cuts.Count == 0);
            var stackedIds = stackedBars.SelectMany(b => new[] { b.LeftoverId, b.LeftoverId2 }).ToHashSet();
            singleLeftovers.RemoveAll(l => stackedIds.Contains(l.Id));

            // A pair that doesn't fit on the stacked leftovers goes, in order of preference: one at a time
            // on the single leftovers; on a stacked stick that still has room; stacked as an unused
            // leftover on top of one new stick; on two new stacked sticks.
            var room = singleLeftovers.Select(l => l.Length - material.TrimCut).ToList();
            foreach (var pair in deferred)
            {
                var trial = room.ToList();
                if (TryTake(trial, pair.Length, material.Kerf) && TryTake(trial, pair.Length, material.Kerf))
                {
                    room = trial;
                    continue;
                }
                var bar = stackedBars.Where(b => b.Remaining >= pair.Length).MinBy(b => b.Remaining);
                if (bar is null)
                {
                    var fresh = Enumerable.Range(0, singleLeftovers.Count)
                        .Where(i => room[i] >= singleLeftovers[i].Length - material.TrimCut && room[i] >= pair.Length)
                        .OrderByDescending(i => singleLeftovers[i].Length)
                        .Select(i => (int?)i)
                        .FirstOrDefault();
                    if (fresh is int i)
                    {
                        var l = singleLeftovers[i];
                        bar = new PlannedBar
                        {
                            Material = material, Stack = 2,
                            Source = $"Stack leftover {l.Tag} ({l.Length:0.###}) + new stick",
                            LeftoverId = l.Id, LeftoverTag = l.Tag, StartLength = l.Length,
                            StartLength2 = material.StockLength,
                            Remaining = Math.Min(l.Length, material.StockLength) - material.TrimCut,
                        };
                        singleLeftovers.RemoveAt(i);
                        room.RemoveAt(i);
                    }
                    else
                    {
                        bar = new PlannedBar
                        {
                            Material = material, Stack = 2, Source = "2 new sticks, stacked",
                            StartLength = material.StockLength, Remaining = usableStock,
                        };
                    }
                    stackedBars.Add(bar);
                }
                Place(bar, pair, material);
            }
        }

        // Parts not covered by a stacked pair.
        var pieces = items
            .SelectMany(c =>
            {
                var left = Math.Max(0, c.Quantity - c.Done);
                var stacked = stackedBars.Sum(b => b.Cuts.Count(p => p.Item == c)) * 2;
                return Enumerable.Repeat(c, left - stacked);
            })
            .OrderByDescending(c => c.Length)
            .ToList();

        var bars = singleLeftovers
            .OrderBy(l => l.Length)
            .Select(l => new PlannedBar
            {
                Source = $"Use leftover {l.Tag} ({l.Length:0.###})",
                LeftoverId = l.Id,
                LeftoverTag = l.Tag,
                Material = material,
                StartLength = l.Length,
                Remaining = l.Length - material.TrimCut,
            })
            .ToList();

        foreach (var piece in pieces)
        {
            var bar = bars.Where(b => b.Remaining >= piece.Length).MinBy(b => b.Remaining);
            if (bar is null)
            {
                if (piece.Length > usableStock)
                {
                    result.Unplaced.Add(piece);
                    continue;
                }
                bar = new PlannedBar { Material = material, Source = "New stock", StartLength = material.StockLength, Remaining = usableStock };
                bars.Add(bar);
            }
            bar.Cuts.Add(new PlannedCut(bar, piece));
            bar.Remaining = Math.Max(0, bar.Remaining - piece.Length - material.Kerf);
        }

        var number = 1;
        foreach (var bar in stackedBars.Concat(bars.Where(b => b.Cuts.Count > 0)))
        {
            bar.Number = number++;
            result.Bars.Add(bar);
        }
        return result;
    }

    private static void Place(PlannedBar bar, CutItem item, Material material)
    {
        bar.Cuts.Add(new PlannedCut(bar, item));
        bar.Remaining = Math.Max(0, bar.Remaining - item.Length - material.Kerf);
    }

    /// <summary>Best-fit take of one part from the leftover room list; false if none has room.</summary>
    private static bool TryTake(List<double> room, double length, double kerf)
    {
        var best = -1;
        for (var i = 0; i < room.Count; i++)
            if (room[i] >= length && (best < 0 || room[i] < room[best])) best = i;
        if (best < 0) return false;
        room[best] = Math.Max(0, room[best] - length - kerf);
        return true;
    }
}
