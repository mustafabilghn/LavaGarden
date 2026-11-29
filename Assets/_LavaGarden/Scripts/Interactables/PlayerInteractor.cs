using LavaGarden.Core;
using LavaGarden.Feedback;
using LavaGarden.Items;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>Runs every interactable the player is currently in range of.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private BackpackVisual backpack;
        [SerializeField] private ResourceFlyer flyer;
        [SerializeField] private FeedbackPlayer feedback;
        [SerializeField] private Interactable[] interactables = new Interactable[0];

        private InteractionContext context;
        private bool[] inside;

        private void Awake()
        {
            context = new InteractionContext
            {
                Player = transform,
                Inventory = inventory,
                Backpack = backpack,
                Flyer = flyer,
                Feedback = feedback,
                Balance = balance
            };
            inside = new bool[interactables.Length];
        }

        private void Update()
        {
            for (int i = 0; i < interactables.Length; i++)
            {
                Interactable target = interactables[i];
                if (target == null || !target.isActiveAndEnabled) continue;

                bool inRange = target.IsInRange(context);
                if (inRange != inside[i])
                {
                    inside[i] = inRange;
                    if (inRange) target.Enter(context);
                    else target.Exit(context);
                }

                if (inRange) target.Tick(context, Time.deltaTime);
            }
        }
    }
}
