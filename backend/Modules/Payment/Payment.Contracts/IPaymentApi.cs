namespace Payment.Contracts;

/// <summary>
/// What Payment offers the modules whose content it sells.
/// </summary>
public interface IPaymentApi
{
    /// <summary>
    /// Registers a product of the calling module. A product is identified by its kind and
    /// its entity ID: the first registration of a pair records the product, every later one
    /// overwrites the name, price and owner of the product already recorded. Registering a
    /// product with a blank name, a negative price, no owner, or an unknown kind, changes
    /// nothing and reports an error to the caller.
    /// </summary>
    Task RegisterProductAsync(ProductRegistrationDto product);

    /// <summary>
    /// Returns the registered products that match every filter given, ordered by name. Each
    /// filter is optional: an omitted one does not narrow the search, so a search without
    /// filters returns the whole offer. MinPrice and MaxPrice are inclusive, and a minimum
    /// above the maximum matches no product. Searching for an unknown kind returns nothing
    /// and reports an error to the caller.
    /// </summary>
    Task<List<ProductOfferDto>> SearchProductsAsync(decimal? minPrice, decimal? maxPrice, ProductType? type);

    /// <summary>
    /// Whether the user has bought the product of the given kind and entity ID, so the module
    /// that owns the content may unlock it. A product nobody bought, a product bought by someone
    /// else, and an entity Payment never sold all answer false. Asking about an unknown kind
    /// reports an error to the caller.
    /// </summary>
    Task<bool> HasPurchasedAsync(Guid userId, ProductType type, Guid entityId);

    /// <summary>
    /// Whether anyone has bought the product of the given kind and entity ID, so the module that
    /// owns the content knows the entity is already sold. An entity nobody bought and an entity
    /// Payment never sold both answer false. Asking about an unknown kind reports an error to
    /// the caller.
    /// </summary>
    Task<bool> HasAnyPurchaseAsync(ProductType type, Guid entityId);

    /// <summary>
    /// The entity IDs of all products of the given kind that the user has bought, so the
    /// module that owns the content can list what the user may use. A user who bought
    /// nothing gets an empty list. Asking about an unknown kind reports an error to the caller.
    /// </summary>
    Task<List<Guid>> GetPurchasedEntityIdsAsync(Guid userId, ProductType type);

    /// <summary>
    /// Whether the venue owner has a premium account at this moment, so the module that gives
    /// premium accounts something extra may do so. The answer is true while the free trial or a
    /// paid period lasts. An owner whose premium has expired, an owner who never started a trial
    /// or paid for a month, and a user who is not a venue owner all answer false.
    /// </summary>
    Task<bool> IsPremiumAsync(Guid ownerId);
}
