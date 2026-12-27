using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    [Serializable] public sealed class MMOMailStack
    {
        public string item;
        public bool Retired => item == CharacterSelection.MMOCharacterSaveData.RetiredTestCoin;
        public int slot, quantity;
    }

    [Serializable] public sealed class MMOLetter
    {
        public string id, sender, subject, body;
        public int copper, cod, seconds;
        public bool final, opened;
        public MMOMailStack[] stacks;
        public bool HasContents => copper > 0 || stacks?.Length > 0;
    }

    [Serializable] public sealed class MMOMailResult
    {
        public string[] names;
        public MMOLetter[] letters;
        public bool more;
        public string destination;
        public MMOLetter parcel;
    }

    [Serializable] public sealed class MMOMailTransfer
    {
        public string kind, destination, id;
        public int index;
        public MMOLetter parcel;
    }

    // One outstanding operation per leased character. Reads never force saves.
    public sealed class MMORealmMail
    {
        [Serializable] private sealed class Query
        {
            public string lease, kind, name, id;
            public int page;
        }

        public const int MaxStacks = 12;
        public static int Postage(int stacks) => 30 * Math.Max(1, stacks);
        public MMOMailTransfer Pending { get; private set; }
        private static int queries;
        private string busy, lastUnread;
        private float nextSearch, nextAction;
        private long sendSequence;

        private static bool Available(MMORealmActor actor)
        {
            var world = MMOPatrolWorld.Instance;
            return actor && MMORealmServer.TryGetActor(actor.ClientId, out var owner) && owner == actor &&
                world && world.NearMailbox(actor.transform.position) &&
                actor.GetComponent<MMOCharacterIdentity>().Health.CurrentValue > 0 &&
                !actor.IsInteracting && !actor.GetComponent<Combat.MMOCombatant>().IsInCombat &&
                !actor.GetComponent<Crafting.MMOCrafting>().Busy &&
                PlayerInteraction.MMOPlayerInteractionState.FindCurrentTrade(actor.CharacterId) == null;
        }

        public async Task Execute(MMORealmActor actor, MMORealmCommand command)
        {
            var kind = command.kind.Substring(5);
            string request = command.requestId;
            bool search = kind == "names";
            if (kind is not ("names" or "list" or "send" or "read" or "take" or "delete" or "return")) return;
            if (!Available(actor))
            {
                MMORealmMessages.MailReply(actor, request, "Stand by the mailbox outside combat, crafting and trades.");
                return;
            }
            float now = Time.unscaledTime;
            if (queries >= 4 || (search ? now < nextSearch : busy != null || now < nextAction))
            {
                MMORealmMessages.MailReply(actor, request, "The post is busy. Try again.");
                return;
            }
            if (search) nextSearch = now + .12f;
            else
            {
                busy = request;
                nextAction = now + .08f;
            }
            queries++;
            try
            {
                if (command.target?.Length > 20 || command.id?.Length > 32)
                    throw new InvalidOperationException("No such player exists.");
                if (kind == "send")
                {
                    if (command.mailSequence <= sendSequence) throw new InvalidOperationException("Duplicate send.");
                    sendSequence = command.mailSequence;
                }
                var response = await MMORealmApi.SendAsync<MMOMailResult>("/internal/mail",
                    new Query { lease = actor.Admission.lease, kind = kind, name = command.target ?? "",
                        id = command.id, page = command.index });
                if (!Available(actor)) throw new InvalidOperationException("Return to the mailbox.");
                if (kind == "send" || kind == "take")
                {
                    var inventory = actor.GetComponent<MMOInventoryContainer>();
                    var wallet = actor.GetComponent<MMOCurrencyWallet>();
                    Pending = kind == "send" ? Send(inventory, wallet, response.destination, command)
                        : Take(inventory, wallet, response.parcel, command, MMORealmContent.Current);
                    MMORealmServer.RequestMailCheckpoint();
                    actor.PublishCharacter();
                    return;
                }
                if (kind == "list" || search) MMORealmMessages.MailReply(actor, request, null, response);
                else MMORealmMessages.MailReply(actor, request, null);
            }
            catch (Exception ex)
            {
                if (Pending == null && actor && MMORealmServer.TryGetActor(actor.ClientId, out var owner) && owner == actor)
                    MMORealmMessages.MailReply(actor, request, ex.Message);
            }
            finally
            {
                if (!search && Pending == null) busy = null;
                queries--;
            }
        }

        public void Saved(MMORealmActor actor, MMOMailTransfer captured, string unread)
        {
            if (captured != null && Pending == captured)
            {
                Pending = null;
                var request = busy;
                busy = null;
                if (actor) MMORealmMessages.MailReply(actor, request, null);
            }
            if (!actor || unread == null || unread == lastUnread) return;
            lastUnread = unread;
            MMORealmMessages.MailReply(actor, null, null, null, !string.IsNullOrEmpty(unread));
        }

        public static MMOMailTransfer Send(MMOInventoryContainer pack, MMOCurrencyWallet wallet,
            string destination, MMORealmCommand command)
        {
            var parcel = command.letter;
            if (string.IsNullOrEmpty(destination)) throw new InvalidOperationException("No such player exists.");
            if (parcel == null || parcel.body?.Length > 500 || parcel.subject?.Length > 64 ||
                parcel.subject?.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0 || parcel.body?.Contains("\0") == true ||
                parcel.stacks?.Length > MaxStacks || parcel.cod < 0 || parcel.copper < 0 ||
                (parcel.cod > 0 && (parcel.copper > 0 || !(parcel.stacks?.Length > 0))))
                throw new InvalidOperationException("Invalid mail contents.");
            var slots = new HashSet<int>();
            var items = new List<MMOMailStack>();
            string subject = parcel.subject?.Trim();
            foreach (var entry in parcel.stacks ?? Array.Empty<MMOMailStack>())
            {
                var stack = entry == null ? null : pack.GetSlot(entry.slot);
                if (stack == null || stack.IsEmpty || !slots.Add(entry.slot) || stack.Item.ItemId != entry.item ||
                    stack.Quantity != entry.quantity) throw new InvalidOperationException("Your bags changed. Reattach the items.");
                if (stack.Item.ItemType == MMOItemType.Quest) throw new InvalidOperationException("Quest items cannot be mailed.");
                if (string.IsNullOrEmpty(subject)) subject = stack.Item.DisplayName;
                items.Add(new MMOMailStack { item = stack.Item.ItemId, quantity = stack.Quantity });
            }
            if (string.IsNullOrEmpty(subject)) throw new InvalidOperationException("Enter a subject.");
            long cost = (long)parcel.copper + Postage(items.Count);
            if (cost > wallet.Copper || !wallet.TrySpendCopper((int)cost))
                throw new InvalidOperationException("Not enough money for the amount and postage.");
            using (pack.BeginUpdate()) foreach (int slot in slots) pack.SetSlot(slot, null, 0);
            return new MMOMailTransfer { kind = "send", destination = destination,
                parcel = new MMOLetter { sender = command.target, subject = subject, body = parcel.body ?? "",
                    copper = parcel.copper, cod = parcel.cod, stacks = items.ToArray() } };
        }

        public static MMOMailTransfer Take(MMOInventoryContainer pack, MMOCurrencyWallet wallet,
            MMOLetter parcel, MMORealmCommand command, MMORealmContent catalog)
        {
            int index = command.index; // -1 collects everything, -2 takes coins only.
            if (parcel == null || parcel.id != command.id || !parcel.HasContents || index < -2 ||
                index >= parcel.stacks.Length || (index == -2 && parcel.copper == 0))
                throw new InvalidOperationException("Nothing left to collect.");
            if (parcel.cod > 0 && Array.Exists(parcel.stacks, entry => entry.Retired))
                throw new InvalidOperationException("Return this parcel. It contains a retired test item.");
            if (parcel.cod > 0 && (!command.flag || command.quantity != parcel.cod || wallet.Copper < parcel.cod))
                throw new InvalidOperationException("Confirm the C.O.D. price and check your funds.");
            int coins = index < 0 ? parcel.copper : 0;
            if ((long)wallet.Copper + coins > int.MaxValue) throw new InvalidOperationException("Your wallet is full.");
            var stacks = new List<MMOItemStack>();
            for (int i = 0; i < parcel.stacks.Length; i++)
            {
                if (index != -1 && i != index) continue;
                var entry = parcel.stacks[i];
                if (entry.Retired) continue; // Consume the attachment in the same committed take.
                var item = catalog.FindItem(entry.item);
                if (!item || entry.quantity < 1 || entry.quantity > item.MaxStackSize || item.ItemType == MMOItemType.Quest)
                    throw new InvalidOperationException("Cannot resolve this parcel.");
                stacks.Add(new MMOItemStack(item, entry.quantity));
            }
            if (!pack.CanAddStacks(stacks)) throw new InvalidOperationException("Not enough room in your bags.");
            if (!wallet.TrySpendCopper(parcel.cod)) throw new InvalidOperationException("Not enough money.");
            wallet.AddCopper(coins);
            using (pack.BeginUpdate()) foreach (var stack in stacks) pack.TryAddStack(stack, out _);
            return new MMOMailTransfer { kind = "take", id = parcel.id, index = index };
        }
    }
}
