using LavaGarden.Core;
using LavaGarden.Feedback;
using LavaGarden.Items;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>What an interactable may use of the player. Filled in once by <see cref="PlayerInteractor"/>.</summary>
    public sealed class InteractionContext
    {
        public Transform Player;
        public PlayerInventory Inventory;
        public BackpackVisual Backpack;
        public ResourceFlyer Flyer;
        public FeedbackPlayer Feedback;
        public GameBalance Balance;
    }

    /// <summary>Something that happens by itself while the player stands close enough. No action button.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public abstract bool IsInRange(InteractionContext context);

        /// <summary>Called every frame while in range.</summary>
        public abstract void Tick(InteractionContext context, float deltaTime);

        public virtual void Enter(InteractionContext context)
        {
        }

        public virtual void Exit(InteractionContext context)
        {
        }
    }
}
