using System;
using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Timed single-job crafting with atomic completion and station revalidation.</summary>
    public sealed class CraftingManager : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Player inventory transactions.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Player survival state.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Available recipes.")] private CraftingRecipeSO[] recipes = Array.Empty<CraftingRecipeSO>();
        private GameEvents events;
        private CraftingRecipeSO pending;
        private float remaining;
        /// <summary>Current station eligibility.</summary>
        public CraftingStation Station { get; private set; }
        /// <summary>Whether a job is running.</summary>
        public bool IsBusy => pending != null;
        /// <summary>Available recipe count.</summary>
        public int RecipeCount => recipes.Length;
        /// <summary>Wires inventory, vitals and recipe catalog.</summary>
        public void Configure(InventoryComponent backpack, VitalsComponent survival, CraftingRecipeSO[] definitions)
        { inventory = backpack; vitals = survival; recipes = definitions; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance == null) return;
            events = GameBootstrap.Instance.Events; events.PlayerDied += Cancel;
            GameBootstrap.Instance.Services.Register(this);
        }
        private void OnDisable()
        {
            if (events != null) events.PlayerDied -= Cancel;
            GameBootstrap.Instance?.Services.Unregister(this); Cancel();
        }
        private void Update() => Simulate(Time.deltaTime);
        /// <summary>Reads one available recipe definition.</summary>
        public CraftingRecipeSO GetRecipe(int index) => (uint)index < recipes.Length ? recipes[index] : null;
        /// <summary>Updates world station eligibility and cancels invalid jobs.</summary>
        public void SetStation(CraftingStation value)
        {
            if (Station == value) return;
            Station = value;
            if (pending != null && !HasStation(pending)) Cancel();
            events?.RaiseCraftingChanged();
        }
        private bool HasStation(CraftingRecipeSO recipe) => recipe.Station == CraftingStation.Backpack || Station == CraftingStation.City || Station == recipe.Station;
        /// <summary>Tests station, job, survival, ingredients and output capacity.</summary>
        public bool CanCraft(CraftingRecipeSO recipe) => recipe != null && !IsBusy && !vitals.IsDead && HasStation(recipe) && inventory.CanCraft(recipe);
        /// <summary>Starts a catalog recipe without spending ingredients until completion.</summary>
        public bool Begin(int index)
        {
            CraftingRecipeSO recipe = GetRecipe(index);
            if (!CanCraft(recipe)) { events?.RaiseNotification("craft.unavailable"); return false; }
            pending = recipe; remaining = recipe.Seconds; events?.RaiseCraftingChanged();
            if (remaining <= 0f) Complete(); return true;
        }
        /// <summary>Advances a running job using scaled time.</summary>
        public void Simulate(float delta)
        {
            if (!IsBusy || !float.IsFinite(delta) || delta <= 0f) return;
            if (vitals.IsDead || !HasStation(pending)) { Cancel(); return; }
            remaining -= delta; if (remaining <= 0f) Complete();
        }
        private void Complete()
        {
            CraftingRecipeSO recipe = pending; pending = null; remaining = 0f;
            bool success = inventory.TryCraft(recipe);
            events?.RaiseCraftingChanged(); events?.RaiseNotification(success ? "craft.complete" : "craft.unavailable");
        }
        /// <summary>Cancels a job without consuming ingredients.</summary>
        public void Cancel() { if (!IsBusy) return; pending = null; remaining = 0f; events?.RaiseCraftingChanged(); }
    }
}
