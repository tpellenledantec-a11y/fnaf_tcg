using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.SignalR;

namespace CartesAutomobiles.Api;

public sealed record BoosterAccountState(int Available, DateTimeOffset? NextRechargeAt,
    List<BoosterOpeningRecord> Openings);
public sealed record BoosterOpeningRecord(string IdempotencyKey, BoosterOpeningReceipt Receipt);
public sealed record BoosterQuoteSnapshot(decimal Price, decimal Change, string Currency,
    DateTimeOffset Timestamp, long Version);
public sealed record BoosterCardSnapshot(Guid Id, string Brand, string Model, string Variant,
    int Year, string Rarity, int Circulation, string ImageUrl, BoosterQuoteSnapshot Quote);
public sealed record BoosterCardAward(Guid CopyId, Guid CardId, string Rarity,
    BoosterCardSnapshot Card, decimal AcquisitionCost);
public sealed record BoosterOpeningReceipt(Guid TransactionId, string Status, DateTimeOffset OpenedAt,
    int Available, DateTimeOffset? NextRechargeAt, string Currency, BoosterCardAward[] Cards);
public sealed record BoosterStock(int Available, int Maximum, int CardsPerBooster,
    int RechargeIntervalSeconds, DateTimeOffset ServerTime, DateTimeOffset? NextRechargeAt,
    int RechargeInSeconds, string Currency);
public sealed record BoosterOpenOutcome(BoosterOpeningReceipt Receipt, bool Replayed);

public static class BoosterRules
{
    public const int Maximum = 3;
    public const int CardsPerBooster = 3;
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    // A draw is independent for every card, not for the entire booster.
    public static string RarityForRoll(int roll) => roll switch
    {
        >= 0 and < 6200 => "common",
        < 8700 and >= 6200 => "rare",
        < 9700 and >= 8700 => "epic",
        < 10000 and >= 9700 => "legendary",
        _ => throw new ArgumentOutOfRangeException(nameof(roll))
    };

    public static BoosterAccountState Refill(BoosterAccountState state, DateTimeOffset now)
    {
        if (state.Available is < 0 or > Maximum)
            throw new InvalidOperationException("Stock de boosters invalide.");
        if (state.Available == Maximum)
            return state.NextRechargeAt is null ? state : state with { NextRechargeAt = null };
        var next = state.NextRechargeAt ?? now.Add(Interval);
        if (now < next) return state with { NextRechargeAt = next };
        var elapsed = 1L + (now - next).Ticks / Interval.Ticks;
        var available = (int)Math.Min(Maximum, state.Available + elapsed);
        return state with { Available = available,
            NextRechargeAt = available == Maximum ? null : next.AddTicks(elapsed * Interval.Ticks) };
    }
}

public sealed partial class MarketStore
{
    private readonly TimeProvider _boosterTime;

    public BoosterStock GetBoosters(Guid userId)
    {
        lock (_gate)
        {
            var user = GetUser(userId);
            var now = _boosterTime.GetUtcNow();
            var previous = user.Boosters;
            var state = BoosterRules.Refill(previous ?? new(3, null, []), now);
            if (state != previous)
            {
                user.Boosters = state;
                try { Persist(); }
                catch { user.Boosters = previous; throw; }
            }
            return new(state.Available, 3, 3, 1800, now, state.NextRechargeAt,
                state.NextRechargeAt is null ? 0 : (int)Math.Ceiling((state.NextRechargeAt.Value - now).TotalSeconds),
                _starterCurrency);
        }
    }

    public BoosterOpenOutcome OpenBooster(Guid userId, string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            throw new ApiException(422, "INVALID_IDEMPOTENCY_KEY",
                "Idempotency-Key est obligatoire (1 à 128 caractères).");
        var key = idempotencyKey.Trim();
        lock (_gate)
        {
            var user = GetUser(userId);
            var previous = user.Boosters;
            var replay = previous?.Openings.FirstOrDefault(x => x.IdempotencyKey == key);
            if (replay is not null) return new(replay.Receipt, true);
            var now = _boosterTime.GetUtcNow();
            var state = BoosterRules.Refill(previous ?? new(3, null, []), now);
            if (state.Available == 0)
                throw new ApiException(409, "NO_BOOSTERS_AVAILABLE", "Aucun booster disponible. Consultez GET /boosters pour le délai de recharge.");
            var pools = new[] { "common", "rare", "epic", "legendary" }.ToDictionary(
                rarity => rarity,
                rarity => _state.Cards.Where(x => x.Currency == _starterCurrency
                    && x.Rarity.Equals(rarity, StringComparison.OrdinalIgnoreCase)).ToArray());
            if (pools.Values.Any(x => x.Length == 0))
                throw new ApiException(409, "BOOSTER_CATALOG_INCOMPLETE",
                    "Les quatre raretés doivent être présentes dans la devise du groupe. Aucun booster consommé.");

            var copies = new List<CopyRecord>();
            var awards = new List<BoosterCardAward>();
            for (var index = 0; index < BoosterRules.CardsPerBooster; index++)
            {
                var rarity = BoosterRules.RarityForRoll(RandomNumberGenerator.GetInt32(10000));
                var pool = pools[rarity];
                var card = pool[RandomNumberGenerator.GetInt32(pool.Length)];
                var copy = new CopyRecord { Id = Guid.NewGuid(), CardId = card.Id,
                    OwnerId = userId, State = "owned", AcquisitionCost = 0m };
                copies.Add(copy);
                var snapshot = new BoosterCardSnapshot(card.Id, card.Brand, card.Model, card.Variant,
                    card.Year, card.Rarity, card.Circulation, card.ImageUrl,
                    new(card.Price, card.Change, card.Currency, card.QuoteTimestamp, card.Version));
                awards.Add(new(copy.Id, card.Id, rarity, snapshot, 0m));
            }
            var next = state.NextRechargeAt ?? now.Add(BoosterRules.Interval);
            var receipt = new BoosterOpeningReceipt(Guid.NewGuid(), "succeeded", now,
                state.Available - 1, next, _starterCurrency, awards.ToArray());
            user.Boosters = new(state.Available - 1, next,
                [.. state.Openings, new BoosterOpeningRecord(key, receipt)]);
            _state.Copies.AddRange(copies);
            try { Persist(); }
            catch
            {
                user.Boosters = previous;
                foreach (var copy in copies) _state.Copies.Remove(copy);
                throw;
            }
            return new(receipt, false);
        }
    }
}

public static class BoosterEndpoints
{
    public static void MapBoosters(this WebApplication app)
    {
        app.MapGet("/boosters/guide", () => Results.Content(BoosterGuide.Html, "text/html; charset=utf-8"))
            .AllowAnonymous().DisableRateLimiting().ExcludeFromDescription();
        var routes = app.MapGroup("/boosters").RequireAuthorization();
        routes.MapGet("", (ClaimsPrincipal principal, MarketStore store) => Results.Ok(store.GetBoosters(principal.UserId())))
            .WithName("GetBoosters").WithSummary("Stock personnel, heure serveur et prochaine recharge (3 maximum, 30 minutes).")
            .Produces<BoosterStock>().Produces(401);
        routes.MapPost("/open", async (HttpContext context, MarketStore store,
            IHubContext<MarketHub> hub, ILogger<MarketStore> logger) =>
        {
            var result = store.OpenBooster(context.User.UserId(), context.Request.Headers["Idempotency-Key"].ToString());
            if (!result.Replayed)
            {
                try
                {
                    // This is private account data: never broadcast it to Clients.All.
                    await hub.Clients.User(context.User.UserId().ToString()).SendAsync("booster.opened", result.Receipt);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Booster enregistré ; notification temps réel indisponible.");
                }
            }
            return Results.Ok(result.Receipt);
        }).WithName("OpenBooster").WithSummary("Ouvrir un booster personnel et recevoir 3 exemplaires. Idempotency-Key obligatoire.")
            .WithDescription("Aucun corps requis. Tirage serveur par carte : common 62 %, rare 25 %, epic 10 %, legendary 3 %. Réutiliser la même clé pour retenter la même ouverture.")
            .Produces<BoosterOpeningReceipt>().Produces(401).Produces(409).Produces(422);
    }
}
