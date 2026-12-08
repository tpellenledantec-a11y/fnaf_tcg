using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace CartesAutomobiles.Api;

public sealed partial class MarketStore
{
	private readonly object _gate = new object();

	private readonly string _path;

	private readonly string _group;

	private readonly string _seedPassword;

	private readonly decimal _registrationBalance;

	private readonly PasswordHasher<UserRecord> _hasher = new PasswordHasher<UserRecord>();

	private MarketState _state;

	public string Group => _group;

	public MarketStore(IConfiguration configuration, IWebHostEnvironment environment, TimeProvider? timeProvider = null)
	{
        _boosterTime = timeProvider ?? TimeProvider.System;
		_group = configuration["Group"] ?? "local";
		_seedPassword = configuration["Seed:StudentPassword"] ?? throw new InvalidOperationException("Seed:StudentPassword missing");
		_registrationBalance = configuration.GetValue("Registration:InitialBalance", 25000m);
		if (_seedPassword.Length < 12)
		{
			throw new InvalidOperationException("Seed:StudentPassword must contain at least 12 characters.");
		}
		string text = configuration["Storage:Path"] ?? "data/market.json";
		_path = (Path.IsPathRooted(text) ? text : Path.Combine(environment.ContentRootPath, text));
		Directory.CreateDirectory(Path.GetDirectoryName(_path));
		_state = Load() ?? CreateSeed();
        MigrateFnaf();
        _starterCurrency = configuration["Registration:Currency"] ?? _state.Cards.Select(x => x.Currency).Distinct().SingleOrDefault() ?? "CRD";
		Persist();
	}

	public UserRecord Authenticate(string username, string password)
	{
		lock (_gate)
		{
			UserRecord userRecord = _state.Users.FirstOrDefault((UserRecord x) => x.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
			if (userRecord == null || _hasher.VerifyHashedPassword(userRecord, userRecord.PasswordHash, password) == PasswordVerificationResult.Failed)
			{
				throw new ApiException(401, "INVALID_CREDENTIALS", "Identifiants invalides.");
			}
			return userRecord;
		}
	}

	public UserRecord Register(RegisterRequest request)
	{
		return CreateUser(request.Username, request.DisplayName, request.Password, _registrationBalance, starterPack: true);
	}

	public UserRecord AdminCreateUser(AdminCreateUserRequest request)
	{
		return CreateUser(request.Username, request.DisplayName, request.Password, request.Balance);
	}

	public object AdminGetUsers()
	{
		lock (_gate)
		{
			return new
			{
				items = (from x in _state.Users
					where x.Username != "_market"
					orderby x.Username
					select x).Select(UserView).ToArray()
			};
		}
	}

	public object AdminUpdateUser(Guid id, AdminUpdateUserRequest request)
	{
		lock (_gate)
		{
			UserRecord userRecord = _state.Users.FirstOrDefault((UserRecord x) => x.Id == id && x.Username != "_market") ?? throw NotFound("USER_NOT_FOUND", "Utilisateur introuvable.");
			string username = ValidateUsername(request.Username);
			string displayName = ValidateDisplayName(request.DisplayName);
			if (_state.Users.Any((UserRecord x) => x.Id != id && x.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
			{
				throw Conflict("USERNAME_TAKEN", "Ce nom d'utilisateur est dÃ©jÃ  utilisÃ©.");
			}
			if (request.Balance < 0m || request.Balance > 10000000m)
			{
				throw Validation("Le solde doit Ãªtre compris entre 0 et 10 000 000.");
			}
			userRecord.Username = username;
			userRecord.DisplayName = displayName;
			userRecord.Balance = decimal.Round(request.Balance, 2);
			if (!string.IsNullOrWhiteSpace(request.Password))
			{
				ValidatePassword(request.Password);
				userRecord.PasswordHash = _hasher.HashPassword(userRecord, request.Password);
			}
			Persist();
			return UserView(userRecord);
		}
	}

	public void AdminDeleteUser(Guid id)
	{
		lock (_gate)
		{
			UserRecord item = _state.Users.FirstOrDefault((UserRecord x) => x.Id == id && x.Username != "_market") ?? throw NotFound("USER_NOT_FOUND", "Utilisateur introuvable.");
			if (_state.Copies.Any((CopyRecord x) => x.OwnerId == id) || _state.Offers.Any((OfferRecord x) => x.SellerId == id) || _state.Reservations.Any((ReservationRecord x) => x.BuyerId == id) || _state.Transactions.Any((TransactionRecord x) => x.BuyerId == id || x.SellerId == id) || _state.ConditionalOrders.Any((ConditionalOrderRecord x) => x.UserId == id))
			{
				throw Conflict("USER_HAS_ACTIVITY", "Cet utilisateur possÃ¨de des cartes ou un historique et ne peut pas Ãªtre supprimÃ©.");
			}
			_state.Notifications.RemoveAll((NotificationRecord x) => x.UserId == id);
			_state.Users.Remove(item);
			Persist();
		}
	}

	public object AdminGetCards()
	{
		lock (_gate)
		{
			return new
			{
				items = (from x in _state.Cards
					orderby x.Brand, x.Model
					select x).Select(AdminCardView).ToArray()
			};
		}
	}

	public OperationResult<object> AdminCreateCard(AdminCreateCardRequest request)
	{
		lock (_gate)
		{
			CardRecord cardRecord = BuildCard(Guid.NewGuid(), request.Name, request.Model, request.Variant, 0, request.Rarity, request.Circulation, request.ImageUrl, request.Price, request.Currency, 1L);
			_state.Cards.Add(cardRecord);
			_state.Quotes.Add(new QuoteRecord(cardRecord.Id, cardRecord.Price, 0m, cardRecord.Currency, cardRecord.QuoteTimestamp, cardRecord.Version));
			Persist();
			object obj = AdminCardView(cardRecord);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlyArray<MarketEvent>(new MarketEvent[2]
			{
				new MarketEvent("card.updated", obj),
				new MarketEvent("quote.updated", QuoteEvent(cardRecord))
			}));
		}
	}

	public OperationResult<object> AdminUpdateCard(Guid id, AdminUpdateCardRequest request)
	{
		lock (_gate)
		{
			CardRecord cardRecord = RequireCard(id);
			CardRecord cardRecord2 = BuildCard(id, request.Name, request.Model, request.Variant, 0, request.Rarity, request.Circulation, request.ImageUrl, request.Price, request.Currency, cardRecord.Version + 1);
			decimal change = ((cardRecord.Price == 0m) ? 0m : decimal.Round((cardRecord2.Price - cardRecord.Price) / cardRecord.Price * 100m, 2));
			cardRecord2 = cardRecord2 with
			{
				Change = change
			};
			int index = _state.Cards.FindIndex((CardRecord x) => x.Id == id);
			_state.Cards[index] = cardRecord2;
			_state.Quotes.Add(new QuoteRecord(cardRecord2.Id, cardRecord2.Price, change, cardRecord2.Currency, cardRecord2.QuoteTimestamp, cardRecord2.Version));
			Persist();
			object obj = AdminCardView(cardRecord2);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlyArray<MarketEvent>(new MarketEvent[2]
			{
				new MarketEvent("card.updated", obj),
				new MarketEvent("quote.updated", QuoteEvent(cardRecord2))
			}));
		}
	}

	public void AdminDeleteCard(Guid id)
	{
		lock (_gate)
		{
			CardRecord item = RequireCard(id);
			if (_state.Transactions.Any((TransactionRecord x) => x.CardId == id))
			{
				throw Conflict("CARD_HAS_HISTORY", "Cette carte possÃ¨de un historique de transactions et ne peut pas Ãªtre supprimÃ©e.");
			}
			HashSet<Guid> copyIds = (from x in _state.Copies
				where x.CardId == id
				select x.Id).ToHashSet();
			HashSet<Guid> offerIds = (from x in _state.Offers
				where copyIds.Contains(x.CopyId)
				select x.Id).ToHashSet();
			_state.Reservations.RemoveAll((ReservationRecord x) => offerIds.Contains(x.OfferId));
			_state.Offers.RemoveAll((OfferRecord x) => offerIds.Contains(x.Id));
			_state.ConditionalOrders.RemoveAll((ConditionalOrderRecord x) => x.CardId == id);
			_state.Copies.RemoveAll((CopyRecord x) => x.CardId == id);
			_state.Quotes.RemoveAll((QuoteRecord x) => x.CardId == id);
			_state.Cards.Remove(item);
			Persist();
		}
	}

	public UserRecord GetUser(Guid id)
	{
		lock (_gate)
		{
			return _state.Users.FirstOrDefault((UserRecord x) => x.Id == id) ?? throw new ApiException(401, "USER_NOT_FOUND", "Utilisateur introuvable.");
		}
	}

	public object GetCards(string? search, string? brand, string? model, string? rarity, string? sort, int page, int pageSize)
	{
		lock (_gate)
		{
			page = Math.Max(1, page);
			pageSize = Math.Clamp(pageSize, 1, 50);
			IEnumerable<CardRecord> source = _state.Cards;
			if (!string.IsNullOrWhiteSpace(search))
			{
				source = source.Where((CardRecord x) => $"{x.Brand} {x.Model} {x.Variant}".Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
			}
			if (!string.IsNullOrWhiteSpace(brand))
			{
				source = source.Where((CardRecord x) => x.Brand.Equals(brand.Trim(), StringComparison.OrdinalIgnoreCase));
			}
			if (!string.IsNullOrWhiteSpace(model))
			{
				source = source.Where((CardRecord x) => x.Model.Equals(model.Trim(), StringComparison.OrdinalIgnoreCase));
			}
			if (!string.IsNullOrWhiteSpace(rarity))
			{
				source = source.Where((CardRecord x) => x.Rarity.Equals(rarity.Trim(), StringComparison.OrdinalIgnoreCase));
			}
			source = sort?.ToLowerInvariant() switch
			{
				"price_desc" => (IEnumerable<CardRecord>)source.OrderByDescending((CardRecord x) => x.Price), 
				"price_asc" => source.OrderBy((CardRecord x) => x.Price), 
				"rarity" => from x in source
					orderby RarityRank(x.Rarity), x.Brand, x.Model
					select x, 
				"name_desc" => from x in source
					orderby x.Brand descending, x.Model descending
					select x, 
				_ => from x in source
					orderby x.Brand, x.Model
					select x, 
			};
			int num = source.Count();
			object[] items = source.Skip((page - 1) * pageSize).Take(pageSize).Select(CardView)
				.ToArray();
			return new
			{
				items = items,
				page = page,
				pageSize = pageSize,
				total = num,
				totalPages = (int)Math.Ceiling((double)num / (double)pageSize)
			};
		}
	}

	public object GetCard(Guid cardId)
	{
		lock (_gate)
		{
			CardRecord cardRecord = RequireCard(cardId);
			return new
			{
				Id = cardRecord.Id,
				Name = cardRecord.Brand, Brand = cardRecord.Brand,
				Model = cardRecord.Model,
				Variant = cardRecord.Variant,
				
				Rarity = cardRecord.Rarity,
				Circulation = cardRecord.Circulation,
				ImageUrl = cardRecord.ImageUrl,
				quote = QuoteView(cardRecord),
				offersCount = Enumerable.Count(_state.Offers, (OfferRecord x) =>
				{
					bool flag = CopyFor(x).CardId == cardId;
					bool flag2 = flag;
					if (flag2)
					{
						string status = x.Status;
						bool flag3 = ((status == "active" || status == "reserved") ? true : false);
						flag2 = flag3;
					}
					return flag2;
				})
			};
		}
	}

	public object GetQuotes(Guid cardId, int limit)
	{
		lock (_gate)
		{
			RequireCard(cardId);
			limit = Math.Clamp(limit, 1, 200);
			return new
			{
				cardId = cardId,
				items = (from x in (from x in _state.Quotes
						where x.CardId == cardId
						orderby x.Timestamp descending
						select x).Take(limit)
					orderby x.Timestamp
					select x).ToArray()
			};
		}
	}

	public object GetOffers(Guid cardId)
	{
		lock (_gate)
		{
			RequireCard(cardId);
			ExpireReservations();
			return new
			{
				cardId = cardId,
				items = (from x in _state.Offers.Where((OfferRecord x) =>
					{
						bool flag = CopyFor(x).CardId == cardId;
						bool flag2 = flag;
						if (flag2)
						{
							string status = x.Status;
							bool flag3 = ((status == "active" || status == "reserved") ? true : false);
							flag2 = flag3;
						}
						return flag2;
					})
					orderby x.Price
					select x).Select(OfferView).ToArray()
			};
		}
	}

	public OperationResult<object> CreateOffer(Guid userId, CreateOfferRequest request)
	{
		lock (_gate)
		{
			if (request.Price <= 0m)
			{
				throw Validation("Le prix doit Ãªtre strictement positif.");
			}
			CopyRecord copyRecord = OwnedCopy(userId, request.CopyId);
			EnsureCopyAvailable(copyRecord.Id);
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			OfferRecord offerRecord = new OfferRecord
			{
				Id = Guid.NewGuid(),
				CopyId = copyRecord.Id,
				SellerId = userId,
				Price = decimal.Round(request.Price, 2),
				Status = "active",
				CreatedAt = utcNow,
				UpdatedAt = utcNow
			};
			_state.Offers.Add(offerRecord);
			Persist();
			object obj = OfferView(offerRecord);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlySingleElementList<MarketEvent>(new MarketEvent("offer.updated", obj)));
		}
	}

	public OperationResult<object> UpdateOffer(Guid userId, Guid offerId, UpdateOfferRequest request)
	{
		lock (_gate)
		{
			if (request.Price <= 0m)
			{
				throw Validation("Le prix doit Ãªtre strictement positif.");
			}
			OfferRecord offerRecord = OwnedOffer(userId, offerId);
			if (offerRecord.Status != "active")
			{
				throw Conflict("OFFER_NOT_EDITABLE", "Cette offre ne peut plus Ãªtre modifiÃ©e.");
			}
			offerRecord.Price = decimal.Round(request.Price, 2);
			offerRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			object obj = OfferView(offerRecord);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlySingleElementList<MarketEvent>(new MarketEvent("offer.updated", obj)));
		}
	}

	public OperationResult<object> DeleteOffer(Guid userId, Guid offerId)
	{
		lock (_gate)
		{
			OfferRecord offerRecord = OwnedOffer(userId, offerId);
			if (offerRecord.Status != "active")
			{
				throw Conflict("OFFER_NOT_WITHDRAWABLE", "Cette offre ne peut plus Ãªtre retirÃ©e.");
			}
			offerRecord.Status = "withdrawn";
			offerRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			object obj = OfferView(offerRecord);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlySingleElementList<MarketEvent>(new MarketEvent("offer.updated", obj)));
		}
	}

	public OperationResult<object> Reserve(Guid userId, Guid offerId, CreateReservationRequest request)
	{
		lock (_gate)
		{
			ExpireReservations();
			OfferRecord offerRecord = RequireOffer(offerId);
			if (offerRecord.SellerId == userId)
			{
				throw Conflict("OWN_OFFER", "Vous ne pouvez pas rÃ©server votre propre offre.");
			}
			if (offerRecord.Status != "active")
			{
				throw Conflict("OFFER_NOT_AVAILABLE", "Cette offre n'est plus disponible.");
			}
			int num = Math.Clamp(request.DurationMinutes, 1, 15);
			ReservationRecord item = new ReservationRecord
			{
				Id = Guid.NewGuid(),
				OfferId = offerRecord.Id,
				BuyerId = userId,
				Status = "active",
				ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(num)
			};
			_state.Reservations.Add(item);
			offerRecord.Status = "reserved";
			offerRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			object obj = ReservationView(item);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlyArray<MarketEvent>(new MarketEvent[2]
			{
				new MarketEvent("reservation.updated", obj),
				new MarketEvent("offer.updated", OfferView(offerRecord))
			}));
		}
	}

	public OperationResult<object> CancelReservation(Guid userId, Guid reservationId)
	{
		lock (_gate)
		{
			ReservationRecord reservationRecord = _state.Reservations.FirstOrDefault((ReservationRecord x) => x.Id == reservationId && x.BuyerId == userId) ?? throw NotFound("RESERVATION_NOT_FOUND", "RÃ©servation introuvable.");
			if (reservationRecord.Status != "active")
			{
				throw Conflict("RESERVATION_NOT_ACTIVE", "Cette rÃ©servation n'est plus active.");
			}
			reservationRecord.Status = "cancelled";
			OfferRecord offerRecord = RequireOffer(reservationRecord.OfferId);
			offerRecord.Status = "active";
			offerRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			object obj = ReservationView(reservationRecord);
			return new OperationResult<object>(obj, new _003C_003Ez__ReadOnlyArray<MarketEvent>(new MarketEvent[2]
			{
				new MarketEvent("reservation.updated", obj),
				new MarketEvent("offer.updated", OfferView(offerRecord))
			}));
		}
	}

	public OperationResult<object> Buy(Guid userId, BuyRequest request, string idempotencyKey)
	{
		lock (_gate)
		{
			if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
			{
				throw new ApiException(400, "IDEMPOTENCY_KEY_REQUIRED", "L'en-tÃªte Idempotency-Key est obligatoire.");
			}
			return BuyInternal(userId, request.OfferId, idempotencyKey.Trim());
		}
	}

	public object GetPortfolio(Guid userId)
	{
		lock (_gate)
		{
			UserRecord userUnsafe = GetUserUnsafe(userId);
			var array = _state.Copies.Where((CopyRecord x) => x.OwnerId == userId).Select((CopyRecord copy) =>
			{
				CardRecord cardRecord = RequireCard(copy.CardId);
				decimal num = cardRecord.Price - copy.AcquisitionCost;
				return new
				{
					Id = copy.Id,
					State = copy.State,
					AcquisitionCost = copy.AcquisitionCost,
					card = new { cardRecord.Id, Name = cardRecord.Brand, Brand = cardRecord.Brand, cardRecord.Model, cardRecord.Variant, cardRecord.Rarity, cardRecord.ImageUrl },
					currentValue = cardRecord.Price,
					performance = num,
					performancePercent = ((copy.AcquisitionCost == 0m) ? ((decimal?)null) : new decimal?(decimal.Round(num / copy.AcquisitionCost * 100m, 2))),
					Currency = cardRecord.Currency
				};
			}).ToArray();
			return new
			{
				Balance = userUnsafe.Balance,
				currency = _starterCurrency,
				positions = array,
				acquisitionCost = array.Sum(x => x.AcquisitionCost),
				currentValue = array.Sum(x => x.currentValue),
				performance = array.Sum(x => x.performance),
				timestamp = DateTimeOffset.UtcNow
			};
		}
	}

	public object GetTransactions(Guid userId, int page, int pageSize)
	{
		lock (_gate)
		{
			page = Math.Max(page, 1);
			pageSize = Math.Clamp(pageSize, 1, 50);
			IOrderedEnumerable<TransactionRecord> source = from x in _state.Transactions
				where x.BuyerId == userId || x.SellerId == userId
				orderby x.CreatedAt descending
				select x;
			int total = source.Count();
			return new
			{
				items = source.Skip((page - 1) * pageSize).Take(pageSize).Select(TransactionView)
					.ToArray(),
				page = page,
				pageSize = pageSize,
				total = total
			};
		}
	}

	public object GetConditionalOrders(Guid userId)
	{
		lock (_gate)
		{
			return new
			{
				items = (from x in _state.ConditionalOrders
					where x.UserId == userId
					orderby x.CreatedAt descending
					select x).ToArray()
			};
		}
	}

	public OperationResult<object> CreateConditionalOrder(Guid userId, CreateConditionalOrderRequest request)
	{
		lock (_gate)
		{
			string text = request.Type.Trim().ToLowerInvariant();
			if ((!(text == "buy") && !(text == "sell")) || 1 == 0)
			{
				throw Validation("Le type doit Ãªtre 'buy' ou 'sell'.");
			}
			if (request.Threshold <= 0m)
			{
				throw Validation("Le seuil doit Ãªtre strictement positif.");
			}
			if (request.Quantity != 1)
			{
				throw Validation("La version pÃ©dagogique accepte une quantitÃ© de 1.");
			}
			RequireCard(request.CardId);
			if (request.ExpiresAt <= DateTimeOffset.UtcNow)
			{
				throw Validation("La date d'expiration doit Ãªtre future.");
			}
			if (text == "sell")
			{
				if (!request.CopyId.HasValue)
				{
					throw Validation("Un exemplaire est obligatoire pour un ordre de vente.");
				}
				CopyRecord copyRecord = OwnedCopy(userId, request.CopyId.Value);
				if (copyRecord.CardId != request.CardId)
				{
					throw Validation("L'exemplaire ne correspond pas Ã  la carte.");
				}
				EnsureCopyAvailable(copyRecord.Id);
			}
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			ConditionalOrderRecord conditionalOrderRecord = new ConditionalOrderRecord
			{
				Id = Guid.NewGuid(),
				UserId = userId,
				Type = text,
				CardId = request.CardId,
				CopyId = request.CopyId,
				Threshold = decimal.Round(request.Threshold, 2),
				Quantity = 1,
				ExpiresAt = request.ExpiresAt,
				Status = "active",
				CreatedAt = utcNow,
				UpdatedAt = utcNow
			};
			_state.ConditionalOrders.Add(conditionalOrderRecord);
			Persist();
			return new OperationResult<object>(conditionalOrderRecord, Array.Empty<MarketEvent>());
		}
	}

	public OperationResult<object> UpdateConditionalOrder(Guid userId, Guid id, UpdateConditionalOrderRequest request)
	{
		lock (_gate)
		{
			ConditionalOrderRecord conditionalOrderRecord = OwnedConditionalOrder(userId, id);
			if (conditionalOrderRecord.Status != "active")
			{
				throw Conflict("ORDER_NOT_EDITABLE", "Cet ordre ne peut plus Ãªtre modifiÃ©.");
			}
			if (request.Threshold.HasValue)
			{
				if (request.Threshold <= (decimal?)0m)
				{
					throw Validation("Le seuil doit Ãªtre strictement positif.");
				}
				conditionalOrderRecord.Threshold = decimal.Round(request.Threshold.Value, 2);
			}
			if (request.ExpiresAt.HasValue)
			{
				if (request.ExpiresAt <= DateTimeOffset.UtcNow)
				{
					throw Validation("La date d'expiration doit Ãªtre future.");
				}
				conditionalOrderRecord.ExpiresAt = request.ExpiresAt;
			}
			conditionalOrderRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			return new OperationResult<object>(conditionalOrderRecord, Array.Empty<MarketEvent>());
		}
	}

	public OperationResult<object> DeleteConditionalOrder(Guid userId, Guid id)
	{
		lock (_gate)
		{
			ConditionalOrderRecord conditionalOrderRecord = OwnedConditionalOrder(userId, id);
			if (conditionalOrderRecord.Status != "active")
			{
				throw Conflict("ORDER_NOT_CANCELLABLE", "Cet ordre ne peut plus Ãªtre annulÃ©.");
			}
			conditionalOrderRecord.Status = "cancelled";
			conditionalOrderRecord.UpdatedAt = DateTimeOffset.UtcNow;
			Persist();
			return new OperationResult<object>(conditionalOrderRecord, Array.Empty<MarketEvent>());
		}
	}

	public OperationResult<object> Gift(Guid userId, GiftRequest request)
	{
		lock (_gate)
		{
			CopyRecord copyRecord = OwnedCopy(userId, request.CopyId);
			EnsureCopyAvailable(copyRecord.Id);
			UserRecord userRecord = _state.Users.FirstOrDefault((UserRecord x) => x.Username.Equals(request.RecipientUsername.Trim(), StringComparison.OrdinalIgnoreCase)) ?? throw NotFound("RECIPIENT_NOT_FOUND", "Le bÃ©nÃ©ficiaire est introuvable.");
			if (userRecord.Id == userId)
			{
				throw Validation("Vous ne pouvez pas vous offrir une carte.");
			}
			UserRecord userUnsafe = GetUserUnsafe(userId);
			CardRecord cardRecord = RequireCard(copyRecord.CardId);
			copyRecord.OwnerId = userRecord.Id;
			copyRecord.AcquisitionCost = 0m;
			TransactionRecord transactionRecord = new TransactionRecord
			{
				Id = Guid.NewGuid(),
				Type = "gift",
				SellerId = userId,
				BuyerId = userRecord.Id,
				CardId = cardRecord.Id,
				CopyId = copyRecord.Id,
				Amount = 0m,
				Currency = cardRecord.Currency,
				Status = "succeeded",
				IdempotencyKey = $"gift:{Guid.NewGuid():N}",
				CreatedAt = DateTimeOffset.UtcNow
			};
			_state.Transactions.Add(transactionRecord);
			AddNotification(userRecord.Id, "gift.received", $"{userUnsafe.DisplayName} vous a offert {cardRecord.Brand} {cardRecord.Model}.", transactionRecord.Id);
			Persist();
			var payload = new
			{
				giftId = transactionRecord.Id,
				cardId = cardRecord.Id,
				sender = userUnsafe.DisplayName,
				receivedAt = transactionRecord.CreatedAt
			};
			return new OperationResult<object>(TransactionView(transactionRecord), new _003C_003Ez__ReadOnlySingleElementList<MarketEvent>(new MarketEvent("gift.received", payload)));
		}
	}

	public object GetNotifications(Guid userId)
	{
		lock (_gate)
		{
			return new
			{
				items = (from x in _state.Notifications
					where x.UserId == userId
					orderby x.CreatedAt descending
					select x).ToArray()
			};
		}
	}

	public object MarkNotificationRead(Guid userId, Guid id)
	{
		lock (_gate)
		{
			NotificationRecord notificationRecord = _state.Notifications.FirstOrDefault((NotificationRecord x) => x.Id == id && x.UserId == userId) ?? throw NotFound("NOTIFICATION_NOT_FOUND", "Notification introuvable.");
			notificationRecord.IsRead = true;
			Persist();
			return notificationRecord;
		}
	}

	public IReadOnlyList<MarketEvent> Tick()
	{
		lock (_gate)
		{
			List<MarketEvent> list = new List<MarketEvent>();
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			list.AddRange(ExpireReservations());
			for (int i = 0; i < _state.Cards.Count; i++)
			{
				CardRecord cardRecord = _state.Cards[i];
				decimal price = cardRecord.Price;
				decimal num = 1m + (decimal)(Random.Shared.NextDouble() * 0.03 - 0.015);
				decimal num2 = decimal.Max(10m, decimal.Round(price * num, 2));
				decimal change = decimal.Round((num2 - price) / price * 100m, 2);
				CardRecord cardRecord2 = cardRecord with
				{
					Price = num2,
					Change = change,
					QuoteTimestamp = utcNow,
					Version = cardRecord.Version + 1
				};
				_state.Cards[i] = cardRecord2;
				QuoteRecord item = new QuoteRecord(cardRecord.Id, num2, change, cardRecord.Currency, utcNow, cardRecord2.Version);
				_state.Quotes.Add(item);
				list.Add(new MarketEvent("quote.updated", new
				{
					cardId = cardRecord.Id,
					price = num2,
					change = change,
					Currency = cardRecord.Currency,
					timestamp = utcNow,
					version = cardRecord2.Version
				}));
			}
			IGrouping<Guid, QuoteRecord>[] array = (from x in _state.Quotes
				group x by x.CardId).ToArray();
			foreach (IGrouping<Guid, QuoteRecord> source in array)
			{
				HashSet<QuoteRecord> hashSet = source.OrderByDescending((QuoteRecord x) => x.Timestamp).Skip(120).ToHashSet();
				if (hashSet.Count > 0)
				{
					_state.Quotes.RemoveAll(hashSet.Contains);
				}
			}
			ConditionalOrderRecord[] array2 = _state.ConditionalOrders.Where((ConditionalOrderRecord x) => x.Status == "active").ToArray();
			foreach (ConditionalOrderRecord order in array2)
			{
				if (order.ExpiresAt <= utcNow)
				{
					order.Status = "expired";
					order.UpdatedAt = utcNow;
					continue;
				}
				CardRecord card = RequireCard(order.CardId);
				try
				{
					OperationResult<object> operationResult = null;
					if (order.Type == "buy" && card.Price <= order.Threshold)
					{
						OfferRecord offerRecord = (from x in _state.Offers
							where CopyFor(x).CardId == card.Id && x.Status == "active"
							orderby x.Price
							select x).FirstOrDefault();
						if (offerRecord != null)
						{
							operationResult = BuyInternal(order.UserId, offerRecord.Id, $"conditional:{order.Id:N}", persist: false);
						}
					}
					else if (order.Type == "sell" && card.Price >= order.Threshold && order.CopyId.HasValue)
					{
						operationResult = ExecuteSystemPurchase(order, card, utcNow);
					}
					if ((object)operationResult != null)
					{
						TransactionRecord transactionRecord = _state.Transactions.Last((TransactionRecord x) => x.IdempotencyKey == $"conditional:{order.Id:N}");
						order.Status = "executed";
						order.TransactionId = transactionRecord.Id;
						order.UpdatedAt = utcNow;
						list.AddRange(operationResult.Events);
						list.Add(new MarketEvent("order.executed", new
						{
							orderId = order.Id,
							transactionId = transactionRecord.Id,
							status = order.Status,
							executedAt = utcNow
						}));
					}
				}
				catch (ApiException)
				{
				}
			}
			Persist();
			return list;
		}
	}

	public void Reset()
	{
		lock (_gate)
		{
			_state = CreateSeed();
			MigrateFnaf();
			Persist();
		}
	}

	private OperationResult<object> BuyInternal(Guid userId, Guid offerId, string key, bool persist = true)
	{
		TransactionRecord transactionRecord = _state.Transactions.FirstOrDefault((TransactionRecord x) => x.BuyerId == userId && x.IdempotencyKey == key);
		if (transactionRecord != null)
		{
			return new OperationResult<object>(TransactionView(transactionRecord), Array.Empty<MarketEvent>());
		}
		ExpireReservations();
		OfferRecord offer = RequireOffer(offerId);
		if (offer.SellerId == userId)
		{
			throw Conflict("OWN_OFFER", "Vous ne pouvez pas acheter votre propre offre.");
		}
		ReservationRecord reservationRecord = _state.Reservations.FirstOrDefault((ReservationRecord x) => x.OfferId == offer.Id && x.Status == "active");
		if (offer.Status == "reserved" && (reservationRecord == null || reservationRecord.BuyerId != userId))
		{
			throw Conflict("OFFER_RESERVED", "Cette offre est rÃ©servÃ©e par un autre utilisateur.");
		}
		string status = offer.Status;
		if ((!(status == "active") && !(status == "reserved")) || 1 == 0)
		{
			throw Conflict("OFFER_NOT_AVAILABLE", "Cette offre n'est plus disponible.");
		}
		UserRecord userUnsafe = GetUserUnsafe(userId);
		UserRecord userUnsafe2 = GetUserUnsafe(offer.SellerId);
		if (userUnsafe.Balance < offer.Price)
		{
			throw Conflict("INSUFFICIENT_BALANCE", "Votre solde est insuffisant.");
		}
		CopyRecord copyRecord = CopyFor(offer);
		CardRecord cardRecord = RequireCard(copyRecord.CardId);
		userUnsafe.Balance -= offer.Price;
		userUnsafe2.Balance += offer.Price;
		copyRecord.OwnerId = userUnsafe.Id;
		copyRecord.AcquisitionCost = offer.Price;
		offer.Status = "sold";
		offer.UpdatedAt = DateTimeOffset.UtcNow;
		if (reservationRecord != null)
		{
			reservationRecord.Status = "confirmed";
		}
		TransactionRecord transactionRecord2 = new TransactionRecord
		{
			Id = Guid.NewGuid(),
			Type = "buy",
			BuyerId = userUnsafe.Id,
			SellerId = userUnsafe2.Id,
			CardId = cardRecord.Id,
			CopyId = copyRecord.Id,
			Amount = offer.Price,
			Currency = cardRecord.Currency,
			Status = "succeeded",
			IdempotencyKey = key,
			CreatedAt = DateTimeOffset.UtcNow
		};
		_state.Transactions.Add(transactionRecord2);
		AddNotification(userUnsafe2.Id, "offer.sold", $"Votre {cardRecord.Brand} {cardRecord.Model} a Ã©tÃ© vendue.", transactionRecord2.Id);
		if (persist)
		{
			Persist();
		}
		object value = TransactionView(transactionRecord2);
		return new OperationResult<object>(value, new _003C_003Ez__ReadOnlySingleElementList<MarketEvent>(new MarketEvent("offer.updated", OfferView(offer))));
	}

	private OperationResult<object> ExecuteSystemPurchase(ConditionalOrderRecord order, CardRecord card, DateTimeOffset now)
	{
		CopyRecord copyRecord = OwnedCopy(order.UserId, order.CopyId.Value);
		EnsureCopyAvailable(copyRecord.Id, order.Id);
		UserRecord userRecord = _state.Users.First((UserRecord x) => x.Username == "_market");
		UserRecord userUnsafe = GetUserUnsafe(order.UserId);
		userUnsafe.Balance += card.Price;
		copyRecord.OwnerId = userRecord.Id;
		TransactionRecord transactionRecord = new TransactionRecord
		{
			Id = Guid.NewGuid(),
			Type = "sell",
			BuyerId = userRecord.Id,
			SellerId = userUnsafe.Id,
			CardId = card.Id,
			CopyId = copyRecord.Id,
			Amount = card.Price,
			Currency = card.Currency,
			Status = "succeeded",
			IdempotencyKey = $"conditional:{order.Id:N}",
			CreatedAt = now
		};
		_state.Transactions.Add(transactionRecord);
		AddNotification(userUnsafe.Id, "order.executed", $"Votre ordre de vente {card.Brand} {card.Model} a Ã©tÃ© exÃ©cutÃ©.", transactionRecord.Id);
		return new OperationResult<object>(TransactionView(transactionRecord), Array.Empty<MarketEvent>());
	}

	private IReadOnlyList<MarketEvent> ExpireReservations()
	{
		List<MarketEvent> list = new List<MarketEvent>();
		DateTimeOffset now = DateTimeOffset.UtcNow;
		ReservationRecord[] array = _state.Reservations.Where((ReservationRecord x) => x.Status == "active" && x.ExpiresAt <= now).ToArray();
		foreach (ReservationRecord reservationRecord in array)
		{
			reservationRecord.Status = "expired";
			OfferRecord offerRecord = RequireOffer(reservationRecord.OfferId);
			if (offerRecord.Status == "reserved")
			{
				offerRecord.Status = "active";
			}
			offerRecord.UpdatedAt = now;
			list.Add(new MarketEvent("reservation.updated", ReservationView(reservationRecord)));
			list.Add(new MarketEvent("offer.updated", OfferView(offerRecord)));
		}
		return list;
	}

	private void EnsureCopyAvailable(Guid copyId, Guid? ignoredOrderId = null)
	{
		if (_state.Offers.Any((OfferRecord x) =>
		{
			bool flag = x.CopyId == copyId;
			bool flag2 = flag;
			if (flag2)
			{
				string status = x.Status;
				bool flag3 = ((status == "active" || status == "reserved") ? true : false);
				flag2 = flag3;
			}
			return flag2;
		}))
		{
			throw Conflict("COPY_ENGAGED", "Cet exemplaire est dÃ©jÃ  engagÃ© dans une offre.");
		}
		if (_state.ConditionalOrders.Any((ConditionalOrderRecord x) =>
		{
			Guid id = x.Id;
			Guid? guid = ignoredOrderId;
			return id != guid && x.CopyId == copyId && x.Status == "active";
		}))
		{
			throw Conflict("COPY_ENGAGED", "Cet exemplaire est dÃ©jÃ  engagÃ© dans un ordre.");
		}
	}

	private UserRecord GetUserUnsafe(Guid id)
	{
		return _state.Users.FirstOrDefault((UserRecord x) => x.Id == id) ?? throw new ApiException(401, "USER_NOT_FOUND", "Utilisateur introuvable.");
	}

	private CardRecord RequireCard(Guid id)
	{
		return _state.Cards.FirstOrDefault((CardRecord x) => x.Id == id) ?? throw NotFound("CARD_NOT_FOUND", "Carte introuvable.");
	}

	private OfferRecord RequireOffer(Guid id)
	{
		return _state.Offers.FirstOrDefault((OfferRecord x) => x.Id == id) ?? throw NotFound("OFFER_NOT_FOUND", "Offre introuvable.");
	}

	private CopyRecord CopyFor(OfferRecord offer)
	{
		return _state.Copies.First((CopyRecord x) => x.Id == offer.CopyId);
	}

	private CopyRecord OwnedCopy(Guid userId, Guid id)
	{
		return _state.Copies.FirstOrDefault((CopyRecord x) => x.Id == id && x.OwnerId == userId) ?? throw NotFound("COPY_NOT_FOUND", "Exemplaire introuvable ou non possÃ©dÃ©.");
	}

	private OfferRecord OwnedOffer(Guid userId, Guid id)
	{
		return _state.Offers.FirstOrDefault((OfferRecord x) => x.Id == id && x.SellerId == userId) ?? throw NotFound("OFFER_NOT_FOUND", "Offre introuvable.");
	}

	private ConditionalOrderRecord OwnedConditionalOrder(Guid userId, Guid id)
	{
		return _state.ConditionalOrders.FirstOrDefault((ConditionalOrderRecord x) => x.Id == id && x.UserId == userId) ?? throw NotFound("ORDER_NOT_FOUND", "Ordre introuvable.");
	}

	private object CardView(CardRecord card)
	{
		return new
		{
			Id = card.Id,
			Name = card.Brand,
            Brand = card.Brand,
			Model = card.Model,
			Variant = card.Variant,
			
			Rarity = card.Rarity,
			Circulation = card.Circulation,
			ImageUrl = card.ImageUrl,
			quote = QuoteView(card)
		};
	}

	private static object AdminCardView(CardRecord card)
	{
		return new
		{
			card.Id, Name = card.Brand, card.Model, card.Variant, card.Rarity, card.Circulation, card.ImageUrl, card.Price, card.Change,
			card.Currency, card.QuoteTimestamp, card.Version
		};
	}

	private static object UserView(UserRecord user)
	{
		return new { user.Id, user.Username, user.DisplayName, user.Balance };
	}

	private static object QuoteEvent(CardRecord card)
	{
		return new
		{
			cardId = card.Id,
			Price = card.Price,
			Change = card.Change,
			Currency = card.Currency,
			timestamp = card.QuoteTimestamp,
			Version = card.Version
		};
	}

	private static object QuoteView(CardRecord card)
	{
		return new
		{
			Price = card.Price,
			Change = card.Change,
			Currency = card.Currency,
			timestamp = card.QuoteTimestamp,
			Version = card.Version
		};
	}

	private object OfferView(OfferRecord offer)
	{
		CopyRecord copyRecord = CopyFor(offer);
		CardRecord cardRecord = RequireCard(copyRecord.CardId);
		return new
		{
			Id = offer.Id,
			Price = offer.Price,
			Status = offer.Status,
			CreatedAt = offer.CreatedAt,
			UpdatedAt = offer.UpdatedAt,
			copyId = copyRecord.Id,
			cardId = cardRecord.Id,
			seller = _state.Users.First((UserRecord x) => x.Id == offer.SellerId).DisplayName,
			reservation = (from x in _state.Reservations
				where x.OfferId == offer.Id && x.Status == "active"
				select new { x.Id, x.ExpiresAt }).FirstOrDefault(),
			version = offer.UpdatedAt.ToUnixTimeMilliseconds()
		};
	}

	private static object ReservationView(ReservationRecord item)
	{
		return new { item.Id, item.OfferId, item.Status, item.ExpiresAt };
	}

	private object TransactionView(TransactionRecord item)
	{
		CardRecord cardRecord = RequireCard(item.CardId);
		return new
		{
			Id = item.Id,
			Type = item.Type,
			Amount = item.Amount,
			Currency = item.Currency,
			Status = item.Status,
			CreatedAt = item.CreatedAt,
			CardId = item.CardId,
			CopyId = item.CopyId,
			card = new { Name = cardRecord.Brand, Brand = cardRecord.Brand, cardRecord.Model, cardRecord.Variant },
			buyer = ((!item.BuyerId.HasValue) ? null : _state.Users.FirstOrDefault((UserRecord x) =>
			{
				Guid id = x.Id;
				Guid? buyerId = item.BuyerId;
				return id == buyerId;
			})?.DisplayName),
			seller = ((!item.SellerId.HasValue) ? null : _state.Users.FirstOrDefault((UserRecord x) =>
			{
				Guid id = x.Id;
				Guid? sellerId = item.SellerId;
				return id == sellerId;
			})?.DisplayName)
		};
	}

	private void AddNotification(Guid userId, string type, string message, Guid? transactionId = null)
	{
		_state.Notifications.Add(new NotificationRecord
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			Type = type,
			Message = message,
			CreatedAt = DateTimeOffset.UtcNow,
			TransactionId = transactionId
		});
	}

	private UserRecord CreateUser(string rawUsername, string rawDisplayName, string password, decimal balance, bool starterPack = false)
	{
		lock (_gate)
		{
			string username = ValidateUsername(rawUsername);
			string displayName = ValidateDisplayName(rawDisplayName);
			ValidatePassword(password);
			if (_state.Users.Any((UserRecord x) => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
			{
				throw Conflict("USERNAME_TAKEN", "Ce nom d'utilisateur est dÃ©jÃ  utilisÃ©.");
			}
			if (balance < 0m || balance > 10000000m)
			{
				throw Validation("Le solde doit Ãªtre compris entre 0 et 10 000 000.");
			}
			UserRecord userRecord = new UserRecord
			{
				Id = Guid.NewGuid(),
				Username = username,
				DisplayName = displayName,
				Balance = decimal.Round(balance, 2)
			};
			userRecord.PasswordHash = _hasher.HashPassword(userRecord, password);
			SaveNewUser(userRecord, starterPack); return userRecord;
		}
	}

	private static string ValidateUsername(string value)
	{
		string text = (value ?? "").Trim().ToLowerInvariant();
		if (!Regex.IsMatch(text, "^[a-z0-9][a-z0-9._-]{2,31}$"))
		{
			throw Validation("Le nom d'utilisateur doit contenir 3 Ã  32 caractÃ¨res : lettres non accentuÃ©es, chiffres, point, tiret ou underscore.");
		}
		if (text.StartsWith('_'))
		{
			throw Validation("Le nom d'utilisateur ne peut pas commencer par un underscore.");
		}
		return text;
	}

	private static string ValidateDisplayName(string value)
	{
		string text = (value ?? "").Trim();
		int length = text.Length;
		if ((length < 2 || length > 80) ? true : false)
		{
			throw Validation("Le nom affichÃ© doit contenir 2 Ã  80 caractÃ¨res.");
		}
		return text;
	}

	private static void ValidatePassword(string password)
	{
		bool flag = string.IsNullOrWhiteSpace(password);
		bool flag2 = flag;
		if (!flag2)
		{
			int length = password.Length;
			bool flag3 = ((length < 10 || length > 128) ? true : false);
			flag2 = flag3;
		}
		if (flag2 || !password.Any(char.IsLower) || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
		{
			throw Validation("Le mot de passe doit contenir 10 Ã  128 caractÃ¨res, avec une minuscule, une majuscule et un chiffre.");
		}
	}

	private static CardRecord BuildCard(Guid id, string brandValue, string modelValue, string variantValue, int year, string rarityValue, int circulation, string imageUrlValue, decimal price, string currencyValue, long version)
	{
		string text = (brandValue ?? "").Trim();
		string text2 = (modelValue ?? "").Trim();
		string text3 = (variantValue ?? "").Trim();
		string text4 = NormalizeRarity(rarityValue);
		string text5 = (imageUrlValue ?? "").Trim();
		string text6 = (currencyValue ?? "").Trim().ToUpperInvariant();
		int length = text.Length;
		bool flag = ((length < 1 || length > 80) ? true : false);
		bool flag2 = flag;
		bool flag3 = flag2;
		if (!flag3)
		{
			int length2 = text2.Length;
			bool flag4 = ((length2 < 1 || length2 > 80) ? true : false);
			flag3 = flag4;
		}
		if (flag3 || text3.Length > 100)
		{
			throw Validation("La marque et le modÃ¨le sont obligatoires et les libellÃ©s sont trop longs.");
		}
		switch (text4)
		{
		case "Commune":
		case "Rare":
		case "Épique":
		case "Légendaire":
        case "Secret":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			throw Validation("La raretÃ© doit Ãªtre Commune, Rare, Épique, Légendaire ou Secret.");
		}
		if (circulation < 0 || circulation > 10000000)
		{
			throw Validation("La circulation doit Ãªtre comprise entre 0 et 10 000 000.");
		}
		if (price <= 0m || price > 10000000m)
		{
			throw Validation("Le prix doit Ãªtre compris entre 0 et 10 000 000.");
		}
		if (text6.Length != 3 || !text6.All(char.IsLetter))
		{
			throw Validation("La devise doit contenir exactement trois lettres.");
		}
		bool flag5 = text5.Length > 4096;
		bool flag6 = flag5;
		if (!flag6)
		{
			bool flag7 = !string.IsNullOrEmpty(text5);
			bool flag8 = flag7;
			if (flag8)
			{
				bool flag9 = !Uri.TryCreate(text5, UriKind.Absolute, out Uri result);
				bool flag10 = flag9;
				if (!flag10)
				{
					string scheme = result.Scheme;
					flag = ((scheme == "http" || scheme == "https") ? true : false);
					flag10 = !flag;
				}
				flag8 = flag10;
			}
			flag6 = flag8;
		}
		if (flag6)
		{
			throw Validation("L'URL de l'image doit Ãªtre une URL HTTP ou HTTPS valide.");
		}
		return new CardRecord(id, text, text2, text3, year, text4, circulation, text5, decimal.Round(price, 2), 0m, text6, DateTimeOffset.UtcNow, version);
	}

	private MarketState? Load()
	{
		if (!File.Exists(_path))
		{
			return null;
		}
		using FileStream utf8Json = File.OpenRead(_path);
		return JsonSerializer.Deserialize(utf8Json, MarketJsonContext.Default.MarketState);
	}

	private void Persist()
	{
		string text = _path + ".tmp";
		using (FileStream utf8Json = File.Create(text))
		{
			JsonSerializer.Serialize(utf8Json, _state, MarketJsonContext.Default.MarketState);
		}
		File.Move(text, _path, overwrite: true);
	}

	private MarketState CreateSeed()
	{
		MarketState marketState = new MarketState
		{
			Group = _group
		};
		marketState.Users.AddRange(new _003C_003Ez__ReadOnlyArray<UserRecord>(new UserRecord[4]
		{
			User("alice", "Alice Martin", 25000m),
			User("bob", "Bob Dupont", 25000m),
			User("charlie", "Charlie Bernard", 25000m),
			User("_market", "MarchÃ© automatique", 1000000m)
		}));
		DateTimeOffset now = DateTimeOffset.UtcNow;
		marketState.Cards.AddRange(new _003C_003Ez__ReadOnlyArray<CardRecord>(new CardRecord[8]
		{
			Card("Ferrari", "F40", "Competizione", 1989, "legendary", 12, 9200m, "https://images.unsplash.com/photo-1592198084033-aade902d1aae"),
			Card("Ferrari", "Testarossa", "512 TR", 1992, "epic", 34, 4600m, "https://images.unsplash.com/photo-1597687212243-88a8839d42c2"),
			Card("Porsche", "911", "GT3 RS", 2023, "rare", 120, 2800m, "https://images.unsplash.com/photo-1503376780353-7e6692767b70"),
			Card("Porsche", "959", "Komfort", 1987, "epic", 29, 6100m, "https://images.unsplash.com/photo-1614162692292-7ac56d7f7f1e"),
			Card("Lamborghini", "Countach", "LP5000 QV", 1988, "legendary", 18, 8500m, "https://images.unsplash.com/photo-1621135802920-133df287f89c"),
			Card("Lamborghini", "Huracan", "STO", 2022, "rare", 95, 2400m, "https://images.unsplash.com/photo-1519245659620-e859806a8d3b"),
			Card("Bugatti", "Veyron", "Super Sport", 2011, "epic", 24, 7300m, "https://images.unsplash.com/photo-1566024164372-0281f1133aa6"),
			Card("Alpine", "A110", "R", 2024, "rare", 160, 1750m, "https://images.unsplash.com/photo-1544829099-b9a0c07fad1a")
		}));
		UserRecord[] owners = marketState.Users.Where((UserRecord x) => !x.Username.StartsWith('_')).ToArray();
		foreach (CardRecord card in marketState.Cards)
		{
			UserRecord[] array = owners;
			foreach (UserRecord userRecord in array)
			{
				marketState.Copies.Add(new CopyRecord
				{
					Id = Guid.NewGuid(),
					CardId = card.Id,
					OwnerId = userRecord.Id,
					AcquisitionCost = decimal.Round(card.Price * 0.9m, 2)
				});
			}
			marketState.Quotes.Add(new QuoteRecord(card.Id, card.Price, 0m, card.Currency, now, card.Version));
		}
		foreach (CopyRecord copy in marketState.Copies.Where((CopyRecord x) => x.OwnerId == owners[1].Id).Take(4))
		{
			CardRecord cardRecord = marketState.Cards.First((CardRecord x) => x.Id == copy.CardId);
			marketState.Offers.Add(new OfferRecord
			{
				Id = Guid.NewGuid(),
				CopyId = copy.Id,
				SellerId = owners[1].Id,
				Price = decimal.Round(cardRecord.Price * 1.02m, 2),
				Status = "active",
				CreatedAt = now,
				UpdatedAt = now
			});
		}
		return marketState;
		CardRecord Card(string brand, string model, string variant, int year, string rarity, int circulation, decimal price, string image)
		{
			return new CardRecord(Guid.NewGuid(), brand, model, variant, year, rarity, circulation, image, price, 0m, "CRD", now, 1L);
		}
		UserRecord User(string username, string displayName, decimal balance)
		{
			UserRecord userRecord2 = new UserRecord
			{
				Id = Guid.NewGuid(),
				Username = username,
				DisplayName = displayName,
				Balance = balance
			};
			userRecord2.PasswordHash = _hasher.HashPassword(userRecord2, _seedPassword);
			return userRecord2;
		}
	}

	private static int RarityRank(string rarity)
	{
		return rarity.ToLowerInvariant() switch
		{
			"secret" => 0,
            "légendaire" => 1, "legendary" => 1, 
			"épique" => 2, "epic" => 2, 
			"rare" => 3, 
			_ => 4, 
		};
	}

	private static ApiException Validation(string message)
	{
		return new ApiException(422, "VALIDATION_ERROR", message);
	}

	private static ApiException Conflict(string code, string message)
	{
		return new ApiException(409, code, message);
	}

	private static ApiException NotFound(string code, string message)
	{
		return new ApiException(404, code, message);
	}
}
