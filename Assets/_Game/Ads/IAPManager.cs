using AdjustSdk;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shop; // [CoinShop]
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using Debug = UnityEngine.Debug;

public class IAPManager : Singleton<IAPManager>
{
    StoreController m_StoreController;

    public const string RemoveAdsBundleProductId = "com.count.and.conquer_removeads";

    [SerializeField] private int removeAdsBundleCoinReward = 2000;
    public int RemoveAdsBundleCoinReward => removeAdsBundleCoinReward;

    [SerializeField] private CoinShopConfigSO coinShopConfig; // [CoinShop]
    public CoinShopConfigSO CoinShopConfig => coinShopConfig; // [CoinShop]

    [SerializeField] private PetShopConfigSO petShopConfig; // [PetShop]
    public PetShopConfigSO PetShopConfig => petShopConfig; // [PetShop]

    [SerializeField] private HeroShopConfigSO heroShopConfig; // [HeroShop]
    public HeroShopConfigSO HeroShopConfig => heroShopConfig; // [HeroShop]

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(this);
        InitializeIAP();
    }

    async void InitializeIAP()
    {
        m_StoreController = UnityIAPServices.StoreController();

        m_StoreController.OnPurchasePending += OnPurchasePending;
        m_StoreController.OnPurchaseConfirmed += OnPurchaseConfirmed;
        m_StoreController.OnPurchaseFailed += OnPurchaseFailed;

        m_StoreController.OnStoreConnected += OnStoreConnected;
        m_StoreController.OnStoreDisconnected += OnStoreDisconnected;

        m_StoreController.OnProductsFetchFailed += OnProductsFetchedFailed;
        m_StoreController.OnProductsFetched += OnProductsFetched;
        m_StoreController.OnPurchasesFetched += OnPurchasesFetched;
        m_StoreController.OnPurchasesFetchFailed += OnPurchasesFetchFailed;

        Debug.Log("Connecting to store.");
        await m_StoreController.Connect();
    }

    void FetchProducts()
    {
        var initialProductsToFetch = new List<ProductDefinition>
        {
            new(RemoveAdsBundleProductId, ProductType.NonConsumable)
        };

        // [CoinShop] gói coin = Consumable
        if (coinShopConfig != null)
        {
            foreach (var pack in coinShopConfig.Packs)
            {
                if (pack.kind == CoinPackKind.Iap && !string.IsNullOrEmpty(pack.productId))
                    initialProductsToFetch.Add(new ProductDefinition(pack.productId, ProductType.Consumable));
            }
        }

        // [PetShop] pet IAP = NonConsumable
        if (petShopConfig != null)
        {
            foreach (var entry in petShopConfig.Entries)
            {
                if (entry.kind == PetPriceKind.Iap && !string.IsNullOrEmpty(entry.productId))
                    initialProductsToFetch.Add(new ProductDefinition(entry.productId, ProductType.NonConsumable));
            }
        }

        // [HeroShop] skin IAP = NonConsumable
        if (heroShopConfig != null)
        {
            foreach (var entry in heroShopConfig.Entries)
            {
                if (entry.kind == PetPriceKind.Iap && !string.IsNullOrEmpty(entry.productId))
                    initialProductsToFetch.Add(new ProductDefinition(entry.productId, ProductType.NonConsumable));
            }
        }

        m_StoreController.FetchProducts(initialProductsToFetch);
    }

    public void BuyPack(string idIAP)
    {
        m_StoreController.PurchaseProduct(idIAP);
    }

    void OnPurchaseFailed(FailedOrder order)
    {
        var product = GetFirstProductInOrder(order);
        var productId = product?.definition.id;

        Debug.Log($"Purchase failed - Product: '{productId}'," +
                  $"PurchaseFailureReason: {order.FailureReason.ToString()},"
                  + $"Purchase Failure Details: {order.Details}");

        EventBus<IAPPurchaseFailedEvent>.Raise(new IAPPurchaseFailedEvent { ProductId = productId });
    }

    void OnPurchasePending(PendingOrder order)
    {
        var product = GetFirstProductInOrder(order);
        if (product is null)
        {
            Debug.Log("Could not find product in order.");
            return;
        }

        string transactionId = product.transactionID;

        if (PlayerPrefs.HasKey(transactionId))
        {
            Debug.Log("Transaction already processed");
            m_StoreController.ConfirmPurchase(order);
            return;
        }
        PlayerPrefs.SetInt(transactionId, 1);
        PlayerPrefs.Save();

        if (product.definition.id == RemoveAdsBundleProductId)
        {
            DataManager.Instance?.CompleteRemoveAdsPurchase(removeAdsBundleCoinReward);

            decimal price = product.metadata.localizedPrice;
            string currency = product.metadata.isoCurrencyCode;

            var adjustEvent = new AdjustEvent("7snsqq");

            adjustEvent.SetRevenue((double)price, currency);

            if (!string.IsNullOrEmpty(transactionId))
            {
                adjustEvent.DeduplicationId = transactionId;
            }

            Adjust.TrackEvent(adjustEvent);
        }
        else if (coinShopConfig != null && coinShopConfig.TryGetIapPack(product.definition.id, out var coinPack)) // [CoinShop]
        {
            DataManager.Instance?.GrantPurchasedCoins(coinPack.coinAmount);
            TrackCoinPackRevenue(product, coinPack, transactionId);
            EventBus<CoinPackPurchasedEvent>.Raise(new CoinPackPurchasedEvent
            {
                ProductId = product.definition.id,
                CoinAmount = coinPack.coinAmount
            });
        }
        else if (petShopConfig != null && petShopConfig.TryGetIapByProductId(product.definition.id, out var petEntry)) // [PetShop]
        {
            DataManager.Instance?.UnlockPet(petEntry.petId);
        }
        else if (heroShopConfig != null && heroShopConfig.TryGetIapByProductId(product.definition.id, out var heroEntry)) // [HeroShop]
        {
            DataManager.Instance?.UnlockHero(heroEntry.heroId);
        }

        Debug.Log($"Purchase complete - Product: {product.definition.id}");

        m_StoreController.ConfirmPurchase(order);
    }

    // [CoinShop]
    void TrackCoinPackRevenue(Product product, CoinPackEntry pack, string transactionId)
    {
        if (string.IsNullOrEmpty(pack.adjustToken)) return;

        var adjustEvent = new AdjustEvent(pack.adjustToken);
        adjustEvent.SetRevenue((double)product.metadata.localizedPrice, product.metadata.isoCurrencyCode);
        if (!string.IsNullOrEmpty(transactionId))
            adjustEvent.DeduplicationId = transactionId;

        Adjust.TrackEvent(adjustEvent);
    }

    void OnPurchaseConfirmed(Order order)
    {
        switch (order)
        {
            case ConfirmedOrder confirmedOrder:
                OnPurchaseConfirmed(confirmedOrder);
                break;
            case FailedOrder failedOrder:
                OnPurchaseConfirmationFailed(failedOrder);
                break;
            default:
                Debug.Log("Unknown OnPurchaseConfirmed result.");
                break;
        }
    }

    void OnPurchaseConfirmed(ConfirmedOrder order)
    {
        var product = GetFirstProductInOrder(order);
        Debug.Log($"Purchase confirmed- Product: {product?.definition.id}");
    }

    void OnPurchaseConfirmationFailed(FailedOrder order)
    {
        var product = GetFirstProductInOrder(order);
        Debug.Log($"Confirmation failed - Product: '{product?.definition.id}'," +
                  $"PurchaseFailureReason: {order.FailureReason.ToString()},"
                  + $"Confirmation Failure Details: {order.Details}");
    }

    Product GetFirstProductInOrder(Order order) => order.CartOrdered.Items().First()?.Product;

    void OnStoreConnected()
    {
        Debug.Log($"Store Connected.");
        FetchProducts();
    }

    void OnStoreDisconnected(StoreConnectionFailureDescription description)
    {
        Debug.Log($"Store disconnected details: {description.message}");
    }

    void OnProductsFetched(List<Product> products)
    {
        Debug.Log($"Products fetched successfully for {products.Count} products.");
    }

    void OnProductsFetchedFailed(ProductFetchFailed failure)
    {
        Debug.Log($"Products fetch failed for {failure.FailedFetchProducts.Count} products: {failure.FailureReason}");
    }

    public string GetLocalizedPrice(string productId)
    {
        if (m_StoreController == null)
        {
            Debug.LogWarning("IAP StoreController is not initialized.");
            return string.Empty;
        }

        var product = m_StoreController.GetProducts().FirstOrDefault(p => p.definition.id == productId);
        if (product == null)
        {
            Debug.LogWarning($"Product not found: {productId}");
            return string.Empty;
        }

        return product.metadata.localizedPriceString;
    }
    void OnPurchasesFetched(Orders orders)
    {
        Debug.Log("Purchases fetched successfully.");
        bool restored = false;
        foreach (var order in orders.ConfirmedOrders)
        {
            var product = GetFirstProductInOrder(order);
            if (product == null)
                continue;
            Debug.Log($"Found confirmed purchase: {product.definition.id}");

            if (product.definition.id == RemoveAdsBundleProductId)
            {
                DataManager.Instance?.CompleteRemoveAdsPurchase(0);
                restored = true;
                Debug.Log("Remove Ads restored successfully.");
            }
            else if (petShopConfig != null && petShopConfig.TryGetIapByProductId(product.definition.id, out var petEntry)) // [PetShop]
            {
                DataManager.Instance?.UnlockPet(petEntry.petId);
            }
            else if (heroShopConfig != null && heroShopConfig.TryGetIapByProductId(product.definition.id, out var heroEntry)) // [HeroShop]
            {
                DataManager.Instance?.UnlockHero(heroEntry.heroId);
            }
        }
        if (!restored)
        {
            Debug.Log("No Remove Ads purchase found to restore.");
        }
    }
    void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
        Debug.LogWarning($"Restore purchases failed: {failure.FailureReason}");
    }
    public void RestorePurchases()
    {
        if (m_StoreController == null)
        {
            Debug.LogWarning("IAP StoreController is not initialized.");
            return;
        }
        Debug.Log("Starting restore purchases...");
        m_StoreController.FetchPurchases();
    }
}


[Serializable]
public class ImpressionData
{
    public string AdFormat;
    public string AdUnitIdentifier;
    public string CurrencyCode;
    public string NetworkName;
    public string Placement;
    public double Revenue;
}