using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Range- and survival-gated city sales, supply purchases, forge repairs and tailor recipes.</summary>
    public sealed class HubEconomyTrader : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Stable NPC identity and offers.")] private TraderDefinitionSO definition;
        [SerializeField, Tooltip("Interaction range and economy tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player backpack and world position.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Currency and ledgers.")] private EconomyComponent economy;
        [SerializeField, Tooltip("Worn armor repair target.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Survival gate.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Existing timed ingredient-based tailor jobs.")] private CraftingManager crafting;
        private bool committing;
        /// <summary>NPC identity and service data.</summary>
        public TraderDefinitionSO Definition => definition;
        /// <summary>Backpack shown in the shop.</summary>
        public InventoryComponent Inventory => inventory;
        /// <summary>Currency shown in the shop.</summary>
        public EconomyComponent Economy => economy;
        /// <summary>Tests range, active state, survival and competing jobs.</summary>
        public bool CanTrade => isActiveAndEnabled && !committing && !vitals.IsDead && Time.timeScale > 0f && !crafting.IsBusy
            && (inventory.transform.position - transform.position).sqrMagnitude <= balance.InteractionRadius * balance.InteractionRadius;
        /// <summary>Wires one city service before scene activation.</summary>
        public void Configure(TraderDefinitionSO data, GameBalanceSO tuning, InventoryComponent backpack, EconomyComponent wallet, EquipmentComponent armor, VitalsComponent survival, CraftingManager jobs)
        { definition = data; balance = tuning; inventory = backpack; economy = wallet; equipment = armor; vitals = survival; crafting = jobs; }
        /// <summary>Requests UI only when the player can reach the NPC.</summary>
        public bool Open()
        { if (!CanTrade) return false; GameBootstrap.Instance.Events.RaiseTraderOpened(definition.TraderId); return true; }
        /// <summary>Price of one unit of the stack (each sale sells one): relics at their extraction depth, resources at a fraction of the trader's price.</summary>
        public int QuoteSale(int index)
        {
            if (definition.Kind != TraderKind.Merchant) return 0;
            int relic = economy.QuoteSale(index, 1); return relic > 0 ? relic : economy.QuoteResourceSale(index, ResourceUnitPrice(index), 1);
        }
        /// <summary>Sells one unit of a relic or resource stack, so a click never sells a whole pile by accident.</summary>
        public bool Sell(int index)
        {
            if (!CanTrade || definition.Kind != TraderKind.Merchant) return false;
            committing = true; try { return economy.QuoteSale(index, 1) > 0 ? economy.Sell(index, 1) : economy.SellResource(index, ResourceUnitPrice(index), 1); } finally { committing = false; }
        }
        private int ResourceUnitPrice(int index)
        {
            ItemInstance item = inventory.GetSlot(index); if (item == null || item.IsEmpty) return 0;
            for (int i = 0; i < definition.OfferCount; i++)
            {
                TraderOffer offer = definition.GetOffer(i);
                if (offer.item == item.Data) return Mathf.Max(1, Mathf.FloorToInt(offer.price / (float)offer.amount * balance.ResourceSellFraction));
            }
            return balance.DefaultResourcePrice;
        }
        /// <summary>Purchases one complete offer or leaves coins and inventory unchanged.</summary>
        public bool Buy(int index)
        {
            if (!CanTrade || definition.Kind != TraderKind.Merchant || (uint)index >= definition.OfferCount) return false;
            committing = true; try { return economy.Buy(definition.GetOffer(index)); } finally { committing = false; }
        }
        /// <summary>Quotes full restoration of one backpack item using its actual instance cap.</summary>
        public int QuoteBackpackRepair(int index)
        { ItemInstance item = inventory.GetSlot(index); return definition.Kind != TraderKind.Smith || item == null || item.IsEmpty ? 0 : economy.QuoteRepair(item.CurrentDurability, item.MaximumDurability); }
        /// <summary>Quotes full restoration of one worn armor piece using its actual instance cap.</summary>
        public int QuoteWornRepair(EquipmentSlot slot)
        { ArmorInstance item = equipment.GetPiece(slot); return definition.Kind != TraderKind.Smith || item == null || item.IsEmpty ? 0 : economy.QuoteRepair(item.CurrentDurability, item.MaximumDurability); }
        /// <summary>Repairs a backpack tool, weapon or armor piece for coins.</summary>
        public bool RepairBackpack(int index)
        {
            if (!CanTrade || definition.Kind != TraderKind.Smith) return false;
            committing = true; try { return economy.RepairBackpack(index); } finally { committing = false; }
        }
        /// <summary>Repairs worn armor, including broken pieces, for coins.</summary>
        public bool RepairWorn(EquipmentSlot slot)
        {
            if (!CanTrade || definition.Kind != TraderKind.Smith || (uint)slot >= EquipmentComponent.SlotCount) return false;
            committing = true; try { return economy.RepairWorn(equipment, slot); } finally { committing = false; }
        }
        /// <summary>Starts an existing ingredient-based armor recipe; completion revalidates the city station.</summary>
        public bool CraftArmor(int recipeIndex)
        {
            CraftingRecipeSO recipe = crafting.GetRecipe(recipeIndex);
            if (!CanTrade || definition.Kind != TraderKind.Tailor || recipe == null || recipe.IsRepair || !(recipe.Result is ArmorItemSO)) return false;
            return crafting.Begin(recipeIndex);
        }
    }
}
