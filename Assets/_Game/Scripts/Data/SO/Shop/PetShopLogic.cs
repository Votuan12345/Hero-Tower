namespace HeroTower.Shop
{
    public enum PetCardState
    {
        Buy,
        Equip,
        Equipped
    }

    public static class PetShopLogic
    {
        public static PetCardState GetCardState(bool owned, bool equipped)
        {
            if (!owned) return PetCardState.Buy;
            return equipped ? PetCardState.Equipped : PetCardState.Equip;
        }

        public static bool CanBuyWithCoins(PetShopEntry entry, bool owned, int currency) =>
            entry != null && entry.kind == PetPriceKind.Coin && !owned && currency >= entry.coinPrice;
    }
}
