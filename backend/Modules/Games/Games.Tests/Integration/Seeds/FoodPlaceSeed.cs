using Games.Domain.FoodPlaces;
using Games.Domain.LocationChallenges;

namespace Games.Tests.Integration.Seeds;

/// <summary>Just enough places for the secret restaurant. Only its tests seed them.</summary>
internal static class FoodPlaceSeed
{
    public static readonly FoodPlace BurekBakery = new("Pekara Kod mosta", new Location(45.2551, 19.8451), KitchenKind.Bakery,
        "Burek sa sirom", "Hrskav, sa mladim sirom.", [DishLabel.Hot, DishLabel.EatenByHand, DishLabel.FromTheOven], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace PretzelBakery = new("Pekara Klas", new Location(45.2580, 19.8420), KitchenKind.Bakery,
        "Đevrek", "Topao, sa susamom.", [DishLabel.EatenByHand, DishLabel.FromTheOven], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace CoffeeCafe = new("Kafe Sat", new Location(45.2520, 19.8619), KitchenKind.Cafe,
        "Ledena kafa", "Sa kuglom vanile.", [DishLabel.Cold, DishLabel.Sweet], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace BreakfastCafe = new("Kafe Dvorište", new Location(45.2565, 19.8478), KitchenKind.Cafe,
        "Kajgana", "Sa mladim lukom.", [DishLabel.Hot, DishLabel.Fried], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace CakePastryShop = new("Poslastičarnica Mak", new Location(45.2542, 19.8467), KitchenKind.PastryShop,
        "Krempita", "Visoka, sa vanilom.", [DishLabel.Cold, DishLabel.Sweet, DishLabel.EatenWithSpoon], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace BaklavaPastryShop = new("Poslastičarnica Orah", new Location(45.2601, 19.8390), KitchenKind.PastryShop,
        "Baklava", "Sa orasima i limunom.", [DishLabel.Sweet, DishLabel.FromTheOven], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace CevapiGrill = new("Roštilj Kod Laze", new Location(45.2489, 19.8402), KitchenKind.Grill,
        "Ćevapi", "Deset u lepinji.", [DishLabel.Hot, DishLabel.Grilled, DishLabel.ForSharing], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace PljeskavicaGrill = new("Roštilj Žar", new Location(45.2623, 19.8325), KitchenKind.Grill,
        "Pljeskavica", "Punjena kajmakom.", [DishLabel.Hot, DishLabel.EatenByHand, DishLabel.Grilled], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace SarmaKitchen = new("Kuhinja Kod bake", new Location(45.2470, 19.8530), KitchenKind.HomeCooking,
        "Sarma", "Sa suvim rebrima.", [DishLabel.Hot, DishLabel.EatenWithSpoon], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace StewKitchen = new("Salaš na vodi", new Location(45.2399, 19.8302), KitchenKind.HomeCooking,
        "Paprikaš", "Kuvan u kotliću.", [DishLabel.Hot, DishLabel.EatenWithSpoon, DishLabel.ForSharing], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace CarpFishPlace = new("Čarda Alas", new Location(45.2342, 19.8480), KitchenKind.Fish,
        "Šaran na rašljama", "Pečen pored vatre.", [DishLabel.Hot, DishLabel.Grilled, DishLabel.ForSharing], ImageSeed.DishPhoto.Id);

    public static readonly FoodPlace SmeltFishPlace = new("Čarda Kod čamca", new Location(45.2288, 19.8561), KitchenKind.Fish,
        "Pržene girice", "Sa limunom.", [DishLabel.Fried, DishLabel.EatenByHand], ImageSeed.DishPhoto.Id);

    public static FoodPlace[] All =>
    [
        BurekBakery, PretzelBakery, CoffeeCafe, BreakfastCafe,
        CakePastryShop, BaklavaPastryShop, CevapiGrill, PljeskavicaGrill,
        SarmaKitchen, StewKitchen, CarpFishPlace, SmeltFishPlace
    ];
}
