namespace RPGClone.Quests
{
    public enum MMOQuestState
    {
        Unavailable,
        Available,
        Accepted,
        ReadyToTurnIn,
        Completed
    }

    public enum MMOQuestObjectiveType
    {
        CollectQuestItem,
        CollectItem,
        KillCreature,
        UseItemOnWorldObject,
        SpeakToNpc,
        Interact,
        Discover
    }

    public enum MMOQuestTargetRule
    {
        Any,
        Different,
        AllNamed
    }

    public enum MMOQuestPartyCreditBehavior
    {
        ActorOnly,
        EligibleParty
    }
}
